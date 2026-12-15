using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Mozdulj.Maui.Platforms.Android;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using System.Diagnostics;

namespace Mozdulj.Maui.Pages;

public sealed class WorkoutPlayerPage : ContentPage, IDisposable
{
    private readonly AppState _state;
    private readonly Workout _workout;
    private readonly SessionRewardSnapshot _rewardStart;
    private readonly bool _replay;
    private readonly string _recoverySource;
    private readonly DateOnly _sessionDay;
    private bool _expired;
    private readonly WorkoutPlaybackLifecycle _lifecycle=new();
    private bool DayExpired=>!_lifecycle.CanContinue(_sessionDay,_state.Today);
    private readonly INavigation _originNavigation;
    private Task SaveSessionAsync()=>_replay?Task.CompletedTask:_state.SavePlaybackCheckpointAsync();
    private Task RestartRecoveryAsync()=>_replay
        ? RecoveryRoutine.RestartAndSaveAsync(_workout,()=>Task.CompletedTask)
        : _state.RestartRecoveryAsync(_workout);

    private async Task SaveInterruptedRecoveryAsync()
    {
        try { await RestartRecoveryAsync(); }
        catch(Exception ex) { Trace.TraceError("Recovery interruption checkpoint failed: {0}",ex); }
    }

    private void KeepCutoffTimer()
    {
        if(_pageActive && !_finished && !_lifecycle.StandardBackgrounded)_timer.Start();
    }

    // Platform lifecycle callbacks cannot be awaited. Observe persistence failures
    // without opening dialogs while the app is hidden. Foreground entry retries the save.
    private async Task SaveLifecycleCheckpointAsync()
    {
        try { await SaveSessionAsync(); }
        catch(Exception ex) { Trace.TraceError("Workout lifecycle checkpoint failed: {0}",ex); }
    }
    private readonly IDispatcherTimer _timer;
    private readonly Label _headline=UI.Label("",26,true);
    private readonly Label _value=UI.Label("",48,true,UI.Purple);
    private readonly Label _meta=UI.Label("",14,color:UI.Muted);
    private readonly Label _phaseSummary=UI.Label("",14,true,UI.Purple);
    private readonly ProgressBar _progress=new(){ProgressColor=UI.Purple,BackgroundColor=UI.Lavender};
    private readonly RelaxationRing _ring=new();
    private readonly GraphicsView _ringView=new(){HeightRequest=218,WidthRequest=218,HorizontalOptions=LayoutOptions.Center};
    private readonly Label _guidance=UI.Label("",15,color:UI.Muted);
    private readonly WorkoutAudio _audio=new();
    private readonly Border _nextGuideBlock = new() { IsVisible=false, BackgroundColor=UI.Lavender,
        StrokeThickness=0, Padding=new Thickness(12), StrokeShape=new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius=new CornerRadius(12) } };
    private readonly Label _nextGuideTitle=UI.Label("",14,true,UI.Purple);
    private readonly Label _ownExerciseNotice=UI.Label(AppLocalization.Text("OwnExerciseUnreviewed"),13,true,color:UI.Muted);
    private readonly Label _equipmentCue=UI.Label("",17,true,UI.Purple);
    private readonly Label _nextGuideText=UI.Label("",13,color:UI.Ink);
    private readonly Label _shortInstruction=UI.Label("",14,color:UI.Ink);
    private readonly Label _safetyInstruction=UI.Label("",13,true,color:UI.Ink);
    private readonly Button _action=UI.Button(AppLocalization.Text("WorkoutUi155"));
    private readonly Button _pause=UI.Button(AppLocalization.Text("WorkoutUi156"),false);
    private Button? _skip;
    private readonly Label _passBalance=UI.Label("",13,true,UI.Purple);
    private int _index;
    private bool _paused;
    private bool _finished;
    private bool _busy;
    private bool _tickRunning;
    private bool _leaving;
    private Window? _lifecycleWindow;
    private const int CheckpointIntervalSeconds=10;
    private long _recoveryStartTicks;
    private readonly Button _guideToggle=UI.Button(AppLocalization.IsEnglish?"Show 3D guide":"3D útmutató megjelenítése",false);
    private readonly VerticalStackLayout _guideHost=new(){IsVisible=false,Spacing=4};
    private WebView? _guideWeb;
    private bool _guideOpen=Preferences.Default.Get("workout_guide_visible",true),_guideReady,_guideUpdating,_guidePending;
    private bool _instructionsOpen;
    private readonly Button _instructionsToggle=UI.SubtleAction("");
    private readonly ScrollView _instructionsScroll=new(){HeightRequest=128,IsVisible=false};
    private bool _pageActive, _disposed, _wasParented;
    private EventHandler<WebNavigatedEventArgs>? _guideNavigated;
    private readonly StateMutationGate _guideGate=new();
    private readonly WorkoutInstructionCache _instructionCache=new();
    private string? _guideLoadedItem;
    private long _guideNavigationVersion;
    private bool IsCurrentGuide(WebView web,long version)=>ReferenceEquals(_guideWeb,web)&&_guideNavigationVersion==version;
    private readonly RepetitionGuideSelection _repGuide=new();
    private bool _syncingRepGuide;
    private readonly Picker _repGuidePicker=new(){IsVisible=false,Title=AppLocalization.IsEnglish?"Demonstration direction":"Bemutatás iránya"};
    private readonly Label _repGuideNote=UI.Label("",12,color:UI.Muted);

    // Stop local audio on exit, interruption or completion.
    private void StopSessionAudio()
    {
        _audio.Stop();
    }

    public WorkoutPlayerPage(AppState state,Workout workout,bool replay=false,INavigation? originNavigation=null,string? recoverySource=null)
    {
        _state=state;_workout=workout;
        _recoverySource=workout.Kind==WorkoutKinds.Recovery
            ? RelaxationAudioReferences.SessionSource(state.Preferences,state.Data.ApplicationLanguage,recoverySource)
            : RelaxationAudioReferences.None;
        if(workout.Kind==WorkoutKinds.Recovery && RecoveryRoutine.IsGuided(workout)!=(_recoverySource==RelaxationAudioReferences.BuiltIn))
            throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        _sessionDay=state.Today;
        if(replay && (workout.Kind!=WorkoutKinds.Recovery || !RecoveryRoutine.IsValid(workout) ||
            workout.Status!=WorkoutStatuses.Planned || state.Data.Plans.Any(x=>x.RecoveryWorkout?.Id==workout.Id)))
            throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        _replay=replay;
        if(!replay && !WorkoutDay.CanPlay(state.Data,workout,_sessionDay))
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        _originNavigation=originNavigation??Navigation;
        _rewardStart=SessionRewardSnapshot.Capture(state.Data);
        UI.Setup(this,AppLocalization.Text("WorkoutUi157"));
        // The modal covers all five main tabs; all exit paths use the
        // visible finish button or the same hardware-back confirmation.
        NavigationPage.SetHasNavigationBar(this,false);
        _timer=Dispatcher.CreateTimer();
        _timer.Interval=TimeSpan.FromSeconds(1);
        _timer.Tick+=OnTimerTick;
        if (workout.Kind == WorkoutKinds.Recovery && workout.Status == WorkoutStatuses.InProgress)
            RecoveryRoutine.Restart(workout);
        _index=Math.Clamp(workout.CurrentIndex,0,Math.Max(0,workout.Items.Count-1));
        WorkoutPlayback.TryStart(workout,_sessionDay);
        var content=UI.Stack();
        content.VerticalOptions=LayoutOptions.Center;
        _headline.HorizontalTextAlignment=TextAlignment.Center;
        _value.HorizontalTextAlignment=TextAlignment.Center;
        _meta.HorizontalTextAlignment=TextAlignment.Center;
        _guidance.HorizontalTextAlignment=TextAlignment.Center;
        content.Children.Add(UI.Label(workout.Kind==WorkoutKinds.Recovery
            ? RecoveryRoutine.DisplayTitle(workout,_state.Preferences,_state.Data.ApplicationLanguage)
            : PresentationText.Known(workout.Title),15,true,color:UI.Muted));
        if(workout.Kind!=WorkoutKinds.Recovery)
        {
            content.Children.Add(_phaseSummary);
            content.Children.Add(_progress);
            content.Children.Add(_passBalance);
        }
        if(workout.Kind!=WorkoutKinds.Recovery)content.Children.Add(_meta);
        content.Children.Add(_headline);
        if(workout.Kind==WorkoutKinds.Recovery)
        {
            _ringView.Drawable=_ring;
            _ringView.InputTransparent=true;
            var clock=new Grid{HeightRequest=220,HorizontalOptions=LayoutOptions.Fill};
            clock.Children.Add(_ringView);
            var center=new VerticalStackLayout{Spacing=2,HorizontalOptions=LayoutOptions.Center,
                VerticalOptions=LayoutOptions.Center,Children={_value}};
            var remaining=UI.Label(AppLocalization.Text("RemainingRelaxationTime"),13,color:UI.Muted);
            remaining.HorizontalTextAlignment=TextAlignment.Center;
            center.Children.Add(remaining);clock.Children.Add(center);
            content.Children.Add(clock);
        }
        else content.Children.Add(_value);
        content.Children.Add(_guidance);
        if(workout.Kind!=WorkoutKinds.Recovery)content.Children.Add(_equipmentCue);
        _guideToggle.Clicked+=(_,_)=>ToggleGuide();
        if(workout.Kind!=WorkoutKinds.Recovery)content.Children.Add(_guideToggle);
        _repGuidePicker.SelectedIndexChanged+=(_,_)=>{
            if(_syncingRepGuide||_workout.PlaybackPhase!=WorkoutPlaybackPhases.Exercise||
                _index<0||_index>=_workout.Items.Count)return;
            if(_repGuide.TrySelect(_workout.Items[_index],_repGuidePicker.SelectedIndex))RefreshGuide();
        };
        _guideHost.Children.Add(_repGuidePicker);
        _guideHost.Children.Add(_repGuideNote);
        _repGuideNote.IsVisible=false;
        if(workout.Kind!=WorkoutKinds.Recovery)content.Children.Add(_guideHost);
        // One compact scrollable instruction panel follows the displayed guide item.
        _instructionsScroll.Content=_nextGuideText;
        _instructionsToggle.Text=AppLocalization.Text("ShowWorkoutInstructions");
        _instructionsToggle.Clicked+=(_,_)=>{
            _instructionsOpen=!_instructionsOpen;
            _instructionsScroll.IsVisible=_instructionsOpen;
            _instructionsToggle.Text=AppLocalization.Text(_instructionsOpen?"HideWorkoutInstructions":"ShowWorkoutInstructions");
        };
        _nextGuideBlock.Content=new VerticalStackLayout{Spacing=5,Children={
            _nextGuideTitle,_ownExerciseNotice,_shortInstruction,_safetyInstruction,_instructionsToggle,_instructionsScroll
        }};
        if(workout.Kind!=WorkoutKinds.Recovery)content.Children.Add(_nextGuideBlock);
        var controls=new VerticalStackLayout{Spacing=6,Padding=new Thickness(16,6,16,12)};
        _action.Clicked+=async (_,_)=>await FinishCurrentAsync(false);
        _pause.Clicked+=async (_,_)=>await TogglePauseAsync();
        var skip=UI.Button(AppLocalization.Text("PassSkipAction"),false);
        skip.Clicked+=async (_,_)=>await FinishCurrentAsync(true);
        var stop=UI.SubtleAction(workout.Kind==WorkoutKinds.Recovery ? AppLocalization.Text("WorkoutUi160") : AppLocalization.Text("EndWorkoutAction"));
        stop.HorizontalOptions=LayoutOptions.Center;
        stop.MinimumHeightRequest=44;
        stop.Clicked+=async (_,_)=>await LeaveAsync();
        controls.Children.Add(_action);
        // No recovery pause control in the visual or accessibility tree.
        _pause.IsVisible=RecoveryRoutine.CanPause(workout);
        _pause.IsEnabled=RecoveryRoutine.CanPause(workout);
        _skip=skip;
        skip.IsVisible = workout.Kind != WorkoutKinds.Recovery;
        if(RecoveryRoutine.CanPause(workout))
        {
            var actions=new Grid{ColumnSpacing=8,ColumnDefinitions={
                new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}}};
            actions.Add(_pause,0,0);actions.Add(skip,1,0);
            controls.Children.Add(actions);
        }
        controls.Children.Add(stop);
        var layout=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Star},
            new RowDefinition{Height=GridLength.Auto}}};
        layout.Add(new ScrollView{Content=content},0,0);
        layout.Add(controls,0,1);
        Content=layout;
        if(workout.Items.Count>0 && workout.RemainingSeconds<=0 && workout.PlaybackPhase==WorkoutPlaybackPhases.Exercise && workout.Items[_index].Measure=="time")
            workout.RemainingSeconds=TimedTargets.Seconds(workout.Items[_index]);
        Refresh();
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if(_disposed)return;
        _pageActive=true;
        if (_lifecycleWindow != Window)
        {
            if (_lifecycleWindow is not null)
            {
                _lifecycleWindow.Stopped -= OnWindowStopped;
                _lifecycleWindow.Resumed -= OnWindowResumed;
            }
            _lifecycleWindow = Window;
            if (_lifecycleWindow is not null)
            {
                _lifecycleWindow.Stopped += OnWindowStopped;
                _lifecycleWindow.Resumed += OnWindowResumed;
            }
        }
        if (!_finished)
        {
            if(DayExpired)
            {
                if(_busy || _leaving)_timer.Start();
                else await ExpireAsync();
                return;
            }
            if(_lifecycle.RecoveryInterrupted){OnWindowResumed(this,EventArgs.Empty);return;}
            _lifecycle.Appear(RecoveryRoutine.CanPause(_workout));
            if (string.IsNullOrWhiteSpace(_workout.StartedLocalDate))
                _workout.StartedLocalDate = _sessionDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            try { await SaveSessionAsync(); }
            catch (Exception ex)
            {
                _paused=true;
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
                return;
            }
            if(!_pageActive || _lifecycle.StandardBackgrounded || _lifecycle.RecoveryInterrupted || _finished)return;
            _paused=true;
            _pause.Text=AppLocalization.Text("WorkoutUi156");
            DeviceDisplay.Current.KeepScreenOn=true;
            if (_workout.Kind == WorkoutKinds.Recovery && _recoverySource!=RelaxationAudioReferences.None)
            {
                var preferences = _state.Preferences;
                var source = _recoverySource;
                if (source == RelaxationAudioReferences.BuiltIn)
                {
                    var started=await _audio.StartRelaxationAsync(useBuiltIn:true);
                    if(!_pageActive || _lifecycle.RecoveryInterrupted || _leaving || _workout.Status!=WorkoutStatuses.InProgress)
                    { StopSessionAudio(); return; }
                    if(!started)
                    {
                        DeviceDisplay.Current.KeepScreenOn=false;
                        await RestartRecoveryAsync();
                        await DisplayAlertAsync(AppLocalization.Text("GuidedAudioError"),
                            AppLocalization.Text("GuidedAudioErrorHelp"),AppLocalization.Text("OK"));
                        await PopPlayerAsync();
                        return;
                    }
                }
                else if (source == RelaxationAudioReferences.Custom)
                {
                    if ((preferences.RelaxationPlaylist?.Any(track =>
                        RelaxationAudioReferences.IsAvailable(FileSystem.Current.AppDataDirectory, track.FileName)) ?? false) ||
                        RelaxationAudioReferences.IsAvailable(FileSystem.Current.AppDataDirectory,
                            preferences.RelaxationAudioFileName))
                        await _audio.StartRelaxationAsync(preferences.RelaxationPlaylist,
                            preferences.RelaxationAudioFileName);
                    else
                        await DisplayAlertAsync(AppLocalization.Text("WorkoutUi162"),
                            AppLocalization.Text("WorkoutUi163"),
                            AppLocalization.Text("OK"));
                }
            }
            if(!_pageActive || _lifecycle.RecoveryInterrupted || _leaving || _workout.Status!=WorkoutStatuses.InProgress)
            { StopSessionAudio(); return; }
            if(_workout.Kind==WorkoutKinds.Recovery)
                _recoveryStartTicks=Stopwatch.GetTimestamp();
            _paused=_lifecycle.RequiresExplicitResume && RecoveryRoutine.CanPause(_workout);
            _pause.Text=AppLocalization.Text(_paused?"WorkoutUi159":"WorkoutUi156");
            // Keep checking the cutoff even while a background-induced pause is visible.
            _timer.Start();
            Refresh();
            RefreshGuide();
        }
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        SuspendPage();
    }

    private void SuspendPage()
    {
        if(!_pageActive)return;
        if (_lifecycleWindow is not null)
        {
            _lifecycleWindow.Stopped -= OnWindowStopped;
            _lifecycleWindow.Resumed -= OnWindowResumed;
            _lifecycleWindow = null;
        }
        _pageActive=false;
        // A visibility change is not proof of process death or explicit exit.
        _lifecycle.Disappear(RecoveryRoutine.CanPause(_workout));
        _paused=true;
        _timer.Stop();
        RefreshGuide();
        StopSessionAudio();
        _recoveryStartTicks = 0;
        DeviceDisplay.Current.KeepScreenOn=false;
        // Android back navigation or an unexpected page disappearance must not
        // leave an interrupted 10-minute recovery available for continuation.
        if(!_finished && _workout.Kind==WorkoutKinds.Recovery)
        {
            _lifecycle.InterruptRecovery();
            _=SaveInterruptedRecoveryAsync();
        }
        else if(!_finished) _= SaveLifecycleCheckpointAsync();
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        if(_disposed||!_pageActive)return;
        // Leaving the app during recovery also interrupts the continuous block.
        // The next entry must start from 10:00, even when Android kept this page alive.
        if(_finished)return;
        if(_workout.Kind!=WorkoutKinds.Recovery)
        {
            if(_workout.Status!=WorkoutStatuses.InProgress)return;
            _lifecycle.BackgroundStandard();
            _paused=true;
            _pause.Text=AppLocalization.Text("WorkoutUi159");
            _timer.Stop();RefreshGuide();StopSessionAudio();
            DeviceDisplay.Current.KeepScreenOn=false;
            _ = SaveLifecycleCheckpointAsync();
            return;
        }
        _lifecycle.InterruptRecovery();
        _paused = true;
        _timer.Stop();
        StopSessionAudio();
        _recoveryStartTicks = 0;
        DeviceDisplay.Current.KeepScreenOn = false;
        _ = SaveInterruptedRecoveryAsync();
    }

    private async void OnWindowResumed(object? sender, EventArgs e)
    {
        if(_disposed||!_pageActive)return;
        if(DayExpired && !_finished)
        {
            // If persistence is still running, retry expiry on the next timer tick.
            if(_busy || _leaving)_timer.Start();
            else await ExpireAsync();
            return;
        }
        if(_lifecycle.StandardBackgrounded)
        {
            _lifecycle.ForegroundStandard();
            if(_pageActive && !_finished)
            {
                _paused=true;
                _pause.Text=AppLocalization.Text("WorkoutUi159");
                DeviceDisplay.Current.KeepScreenOn=true;
                _timer.Start();Refresh();RefreshGuide();
            }
            return;
        }
        if (!_lifecycle.RecoveryInterrupted || _leaving || _finished) return;
        if(_busy){KeepCutoffTimer();return;}
        _leaving = true;
        try
        {
            // Wait behind any completion transaction, then retry an interrupted write.
            await RestartRecoveryAsync();
            if(_finished || _workout.Status==WorkoutStatuses.Completed)
            {
                _lifecycle.AcknowledgeRecoveryInterruption();
                _leaving=false;
                return;
            }
            if(!_pageActive){_leaving=false;return;}
            _lifecycle.AcknowledgeRecoveryInterruption();
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi166"),
                AppLocalization.Text("WorkoutUi167"),
                AppLocalization.Text("OK"));
            await PopPlayerAsync();
        }
        catch(Exception ex)
        {
            _leaving=false;
            _lifecycle.InterruptRecovery();
            if(_pageActive)
            {
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
                KeepCutoffTimer();
            }
        }
    }

    // Pause before a write, and resume only after the checkpoint succeeds.
    // The busy flag blocks duplicate clicks, completion, exit and timer mutations.
    private async Task TogglePauseAsync()
    {
        if(DayExpired){await ExpireAsync();return;}
        if(!RecoveryRoutine.CanPause(_workout) || _busy || _leaving || _finished ||
            !_pageActive || _lifecycle.StandardBackgrounded || _workout.Status!=WorkoutStatuses.InProgress)return;
        var resume=_paused;
        var interruptionVersion=_lifecycle.InterruptionVersion;
        _busy=true;
        _paused=true;
        _audio.SetPaused(true);
        _pause.Text=AppLocalization.Text("WorkoutUi159");
        RefreshGuide();
        try
        {
            await SaveSessionAsync();
            if(resume && _pageActive && !_finished && !DayExpired &&
                _lifecycle.TryResumeExplicitly(interruptionVersion))
            {
                _paused=false;
                _pause.Text=AppLocalization.Text("WorkoutUi156");
                _audio.SetPaused(false);
            }
            // Keep checking the exercise-day cutoff even while paused.
            if(_pageActive && !_finished && !_lifecycle.StandardBackgrounded)_timer.Start();
        }
        catch(Exception ex)
        {
            _paused=true;
            _audio.SetPaused(true);
            if(_pageActive && !_lifecycle.StandardBackgrounded && !_finished)
            {
                _timer.Start();
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
            }
        }
        finally { _busy=false; RefreshGuide(); }
    }

    protected override bool OnBackButtonPressed()
    {
        _ = LeaveAsync();
        return true;
    }

    private async Task LeaveAsync()
    {
        if(_leaving || _finished || _busy)return;
        if(DayExpired){await ExpireAsync();return;}
        var recovery=_workout.Kind==WorkoutKinds.Recovery;
        var wasPaused=_paused;
        _leaving=true;
        try
        {
            if(recovery)
            {
                // Recovery cannot be paused by opening a dialog.
                var confirmed=await DisplayAlertAsync(AppLocalization.Text("WorkoutUi168"),
                    AppLocalization.Text("WorkoutUi170"),AppLocalization.Text("WorkoutUi172"),
                    AppLocalization.Text("WorkoutUi173"));
                if(!confirmed || _finished || !_pageActive || _lifecycle.RecoveryInterrupted)return;
                _paused=true;_timer.Stop();StopSessionAudio();
                _lifecycle.InterruptRecovery();
                await RestartRecoveryAsync();
                await PopPlayerAsync();
                return;
            }
            // Standard playback must not count the time spent deciding.
            _paused=true;
            _audio.SetPaused(true);
            RefreshGuide();
            var later=AppLocalization.Text("ContinueWorkoutLater");
            var close=AppLocalization.Text("FinalizeWorkoutNow");
            var choice=await DisplayActionSheetAsync(AppLocalization.Text("EndWorkoutQuestion"),
                AppLocalization.Text("Cancel"),null,later,close);
            if(!_pageActive || _finished)return;
            if(choice==later)
            {
                _timer.Stop();StopSessionAudio();
                await SaveSessionAsync();
                _lifecycle.Leave();
                try { await PopPlayerAsync(); }
                catch { _lifecycle.CancelLeave(); throw; }
            }
            else if(choice==close && !DayExpired)
            {
                // Pending items remain pending; no Pass and no invented exercise credit.
                await CompleteSessionAsync();
            }
            else
            {
                _paused=wasPaused || _lifecycle.StandardBackgrounded || _lifecycle.RequiresExplicitResume;
                _audio.SetPaused(_paused);
                RefreshGuide();
            }
        }
        catch(Exception ex)
        {
            _paused=true;
            _pause.Text=AppLocalization.Text("WorkoutUi159");
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi174"),ex.Message,AppLocalization.Text("OK"));
        }
        finally{_leaving=false;}
    }

    private async Task CompleteSessionAsync(bool alreadyFinalized=false)
    {
        _timer.Stop();StopSessionAudio();
        if(_replay)
        {
            if(_workout.RemainingSeconds!=0 || _workout.Items[0].Status!=WorkoutItemStatuses.Completed)
                throw new InvalidOperationException(AppLocalization.Text("Validation014"));
            _workout.Status=WorkoutStatuses.Completed;
            _workout.FinishedLocalDate=_sessionDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }
        else if(!alreadyFinalized)await _state.FinishWorkoutAsync(_workout,_sessionDay);
        _finished=true;
        if(_disposed)return;
        RefreshGuide();
        DeviceDisplay.Current.KeepScreenOn=false;
        var result=new WorkoutResultPage(_state,_workout,async ()=>{
            await _originNavigation.PopModalAsync();
            await PopPlayerAsync();
            await _originNavigation.PopToRootAsync();
        },_rewardStart,_replay);
        await _originNavigation.PushModalAsync(result,animated:true);
    }

    private async Task ExpireAsync()
    {
        if(_expired || _finished || _busy || _leaving || !_pageActive)return;
        _expired=true;_paused=true;_timer.Stop();StopSessionAudio();RefreshGuide();
        DeviceDisplay.Current.KeepScreenOn=false;
        try
        {
            if(_workout.Kind==WorkoutKinds.Recovery)await RestartRecoveryAsync();
            else await SaveSessionAsync();
            await DisplayAlertAsync(AppLocalization.Text("WorkoutDayEnded"),AppLocalization.Text("WorkoutDayEndedHint"),AppLocalization.Text("OK"));
            await PopPlayerAsync();
        }
        catch(Exception ex)
        {
            await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
            _expired=false;
            KeepCutoffTimer();
        }
    }

    private async void OnTimerTick(object? sender,EventArgs e)=>await SafeTickAsync();

    private async Task SafeTickAsync()
    {
        if(_disposed||_tickRunning)return;
        _tickRunning=true;
        try { await OnTickAsync(); }
        catch(Exception ex)
        {
            _paused=true;_timer.Stop();StopSessionAudio();
            _pause.Text=AppLocalization.Text("WorkoutUi159");
            if(!_finished && _workout.Kind==WorkoutKinds.Recovery)
            {
                _lifecycle.InterruptRecovery();
                await SaveInterruptedRecoveryAsync();
            }
            KeepCutoffTimer();
            RefreshGuide();
            if(_pageActive && !_lifecycle.StandardBackgrounded)
            {
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
                if(_lifecycle.RecoveryInterrupted)OnWindowResumed(this,EventArgs.Empty);
            }
        }
        finally { _tickRunning=false; }
    }

    private async Task OnTickAsync()
    {
        if(DayExpired && !_finished){await ExpireAsync();return;}
        if(_lifecycle.RecoveryInterrupted && !_busy && !_leaving && _pageActive && !_finished)
        {OnWindowResumed(this,EventArgs.Empty);return;}
        if(_busy||_paused||_finished||!_pageActive||_lifecycle.StandardBackgrounded||_workout.Items.Count==0) return;
        var preparing=_workout.PlaybackPhase==WorkoutPlaybackPhases.Preparation;
        // The uninterrupted recovery uses monotonic elapsed time even if a UI callback is late.
        int? recoveryElapsed=_workout.Kind==WorkoutKinds.Recovery && _recoveryStartTicks!=0
            ? (int)Stopwatch.GetElapsedTime(_recoveryStartTicks).TotalSeconds
            : null;
        var tick=WorkoutPlayback.Tick(_workout,_index,recoveryElapsed);
        if(tick==PlaybackTickKind.Ignored)return;
        if(tick==PlaybackTickKind.Countdown)
        {
            if(_state.Preferences.CountdownSoundsEnabled && _workout.Kind!=WorkoutKinds.Recovery)
                _audio.Countdown(_workout.RemainingSeconds);
            if(_workout.RemainingSeconds==0)
            {
                // The cursor and timer must not advance if the checkpoint cannot be saved.
                bool advanced;
                _busy=true;
                try
                {
                    advanced=_replay
                        ? await WorkoutPlayback.AdvanceCountdownAsync(_workout,()=>Task.CompletedTask)
                        : await _state.AdvancePlaybackCountdownAsync(_workout);
                    _index=_workout.CurrentIndex;
                }
                finally { _busy=false; }
                if(!advanced)await FinishCurrentAsync(false);
            }
            Refresh();
        }
        else if(_guideOpen) RefreshGuide();

        // The OS may terminate a process without delivering Stopped/Disappearing.
        // Keep a recent standard-session checkpoint as well as lifecycle saves.
        if(!preparing && RecoveryRoutine.CanPause(_workout) && !_finished && !_busy &&
            !_paused && _pageActive && !_lifecycle.StandardBackgrounded && _workout.ActiveSeconds>0 &&
            _workout.ActiveSeconds%CheckpointIntervalSeconds==0)
        {
            _busy=true;
            try { await SaveSessionAsync(); }
            catch(Exception ex)
            {
                _paused=true;_audio.SetPaused(true);KeepCutoffTimer();
                _pause.Text=AppLocalization.Text("WorkoutUi159");RefreshGuide();
                if(_pageActive && !_lifecycle.StandardBackgrounded)
                    await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
            }
            finally { _busy=false; }
        }
    }
    private async Task FinishCurrentAsync(bool skip)
    {
        if(DayExpired && !_finished){await ExpireAsync();return;}
        if(_busy||_finished||!_pageActive||_lifecycle.StandardBackgrounded||
            _workout.Status!=WorkoutStatuses.InProgress || _index<0 || _index>=_workout.Items.Count ||
            (_leaving && _workout.Kind!=WorkoutKinds.Recovery)||_workout.PlaybackPhase is WorkoutPlaybackPhases.Transition or WorkoutPlaybackPhases.Preparation) return;
        // A regeneráló alkalom egyetlen 600 mp-es blokk. Sem kézi teljesítés,
        // sem feladatkihagyás nem írhatja jóvá a megmaradt időt.
        if (_workout.Kind == WorkoutKinds.Recovery && (skip || _workout.RemainingSeconds != 0)) return;
        _busy=true;
        var wasPaused=_paused;
        var failed=false;
        if(skip){_paused=true;_audio.SetPaused(true);}
        try
        {
            if(skip)RefreshGuide();
            var item=_workout.Items[_index];
            if(!skip && !TimedTargets.CanComplete(_workout,item)) return;
            if(skip)
            {
                if(PassRewards.Balance(_state.Data)<=0)
                {
                    await DisplayAlertAsync(AppLocalization.Text("PassSkipAction"),AppLocalization.Text("PassEmpty"),AppLocalization.Text("OK"));
                    return;
                }
                var confirmed=await DisplayAlertAsync(AppLocalization.Text("PassSkipAction"),
                    AppLocalization.Format("PassConfirm",PassRewards.Balance(_state.Data)-1),
                    AppLocalization.Text("PassSpend"),AppLocalization.Text("Cancel"));
                if(!confirmed || DayExpired || !_pageActive || _lifecycle.StandardBackgrounded ||
                    !await _state.SkipWorkoutItemAsync(_workout,item,_sessionDay))return;
                if(_index+1>=_workout.Items.Count)await CompleteSessionAsync(alreadyFinalized:true);
                else Refresh();
                return;
            }
            else if(_replay)item.Status=WorkoutItemStatuses.Completed;
            else
            {
                var version=_lifecycle.InterruptionVersion;
                await _state.CompleteItemAsync(_workout,item,finalize:_index+1>=_workout.Items.Count,sessionDay:_sessionDay,
                    canCommit:_workout.Kind==WorkoutKinds.Recovery
                        ? () => !_lifecycle.RecoveryInterrupted && _lifecycle.InterruptionVersion==version && _pageActive
                        : null);
            }
            if(_index+1 >= _workout.Items.Count)
            {
                await CompleteSessionAsync(alreadyFinalized:!_replay);
                return;
            }
            // CompleteItemAsync already persisted the transition together with the XP.
            Refresh();
        }
        catch(Exception ex)
        {
            failed=true;_paused=true;
            _audio.SetPaused(true);
            _pause.Text=AppLocalization.Text("WorkoutUi159");
            // Recovery cannot be resumed manually after a failed final write.
            if(!_finished && _workout.Kind==WorkoutKinds.Recovery)
            {
                _lifecycle.InterruptRecovery();
                _timer.Stop();StopSessionAudio();_recoveryStartTicks=0;
                await SaveInterruptedRecoveryAsync();
            }
            KeepCutoffTimer();
            if(_pageActive && !_lifecycle.StandardBackgrounded)
            {
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
            }
        }
        finally
        {
            _busy=false;
            if(skip && !failed && !_finished && _pageActive && !_lifecycle.StandardBackgrounded && !_lifecycle.RequiresExplicitResume && !DayExpired)
            { _paused=wasPaused;_audio.SetPaused(_paused); }
            RefreshGuide();
        }
    }
    private void ToggleGuide()
    {
        if(_disposed)return;
        _guideOpen=!_guideOpen;
        Preferences.Default.Set("workout_guide_visible",_guideOpen);
        RefreshGuide();
    }
    private void EnsureGuide()
    {
        if(_disposed)return;
        if(_guideWeb is null)
        {
            var web=new WebView{HeightRequest=260,HorizontalOptions=LayoutOptions.Fill};
            _guideWeb=web;
            _guideHost.Children.Add(web);
            _guideNavigated=async (_,e)=>
            {
                if(!ReferenceEquals(_guideWeb,web))return;
                var version=++_guideNavigationVersion;
                _guideReady=false;_guideLoadedItem=null;
                if(e.Result!=WebNavigationResult.Success){GuideFailed();return;}
                try
                {
                    await _guideGate.RunAsync(async ()=>
                    {
                    if(!IsCurrentGuide(web,version))return;
                    await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Theme(UI.IsDark,UI.HighContrast));
                    if(!IsCurrentGuide(web,version))return;
                    await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Language(AppLocalization.Language));
                    if(!IsCurrentGuide(web,version))return;
                    var result=await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.EnterMode);
                    if(!IsCurrentGuide(web,version))return;
                    if(!WorkoutGuideBridge.IsSuccess(result)){GuideFailed();return;}
                    _guideReady=true;RefreshGuide();
                    });
                }
                catch{if(IsCurrentGuide(web,version))GuideFailed();}
            };
            web.Navigated+=_guideNavigated;
            web.Source="rig3d/index.html";
        }
    }
    private void GuideFailed()
    {
        ReleaseGuide();
        _guideOpen=false;
        _guideToggle.Text=AppLocalization.IsEnglish?"Retry 3D guide":"3D útmutató újrapróbálása";
    }
    private void ReleaseGuide()
    {
        _guideNavigationVersion++;
        _guideReady=false;_guidePending=false;_guideLoadedItem=null;
        var web=_guideWeb;
        _guideWeb=null;_guideHost.IsVisible=false;
        if(web is null)return;
        if(_guideNavigated is not null)web.Navigated-=_guideNavigated;
        _guideNavigated=null;
        web.IsVisible=false;
        _=_guideGate.RunAsync(async ()=>
        {
            await RigWebViewCleanup.ReleaseAsync(web);
            _guideHost.Children.Remove(web);
        });
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();
        if(Parent is not null){_wasParented=true;return;}
        if(_wasParented)Dispose();
    }

    /// <summary>Final removal only. Temporary invisibility retains resumable playback.</summary>
    public void Dispose()
    {
        if(_disposed)return;
        SuspendPage();
        _disposed=true;
        _timer.Stop();_timer.Tick-=OnTimerTick;
        _audio.Dispose();
        ReleaseGuide();
        _guideGate.Dispose();
    }

    private async Task PopPlayerAsync()
    {
        await _originNavigation.PopModalAsync();
        Dispose();
    }

    private WorkoutGuideTiming? GuideTiming(WorkoutItem? item)
    {
        if(item is null)return null;
        if(_workout.PlaybackPhase is WorkoutPlaybackPhases.Preparation or WorkoutPlaybackPhases.Transition)
            return Rig3DMovement.ForWorkoutPreview(_workout,_index,_paused);
        if(item.Measure!="reps")return Rig3DMovement.ForTimedWorkout(_workout,item,_paused);
        if(_repGuide.Synchronize(item))
        {
            _syncingRepGuide=true;
            try
            {
                _repGuidePicker.ItemsSource=_repGuide.Targets.Select(t=>$"{t.Count} {TimedTargets.Direction(t.Direction)}").ToList();
                _repGuidePicker.SelectedIndex=_repGuide.SelectedIndex;
            }
            finally{_syncingRepGuide=false;}
        }
        return _repGuide.Timing(_workout,item,_paused);
    }
    private WorkoutItem? DisplayGuideItem()
    {
        var index=Rig3DMovement.GuideItemIndex(_workout,_index);
        return index<0?null:_workout.Items[index];
    }
    private void RefreshGuide()
    {
        if(_disposed)return;
        var item=DisplayGuideItem();
        var timing=GuideTiming(item);
        var hasRig=item is not null&&_state.FindWorkoutExercise(item.ExerciseId)?.Pose.Rig3D is not null;
        var available=!_finished&&timing is not null&&hasRig;
        _guideToggle.IsVisible=available;
        _guideToggle.Text=_guideOpen
            ? (AppLocalization.IsEnglish?"Hide 3D guide":"3D útmutató elrejtése")
            : (AppLocalization.IsEnglish?"Show 3D guide":"3D útmutató megjelenítése");
        _guideHost.IsVisible=available&&_guideOpen;
        var repetition=_workout.PlaybackPhase==WorkoutPlaybackPhases.Exercise&&timing?.Repetitions==true;
        _repGuidePicker.IsVisible=repetition;
        _repGuideNote.IsVisible=repetition;
        _repGuideNote.Text=repetition?(AppLocalization.IsEnglish?"Choose the direction manually. The animation does not count completed repetitions.":"Az irányt kézzel válaszd ki. Az animáció nem számolja az elvégzett ismétléseket."):"";
        if(_pageActive&&available&&_guideOpen)EnsureGuide();
        if(!_guideReady||_guideWeb is null)return;
        _guidePending=true;
        if(!_guideUpdating)_=UpdateGuideAsync();
    }
    private async Task UpdateGuideAsync()
    {
        _guideUpdating=true;
        WebView? activeWeb=null;
        long version=0;
        try
        {
            await _guideGate.RunAsync(async ()=>
            {
            while(_guidePending&&_guideReady&&_guideWeb is { } web)
            {
                activeWeb=web;version=_guideNavigationVersion;
                _guidePending=false;
                var item=DisplayGuideItem();
                var timing=GuideTiming(item);
                var rig=item is null?null:_state.FindWorkoutExercise(item.ExerciseId)?.Pose.Rig3D;
                if(!_pageActive||!_guideOpen||_finished||timing is null||rig is null)
                {
                    await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Clear);
                    continue;
                }
                if(_guideLoadedItem!=item!.Id)
                {
                    await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Clear);
                    if(!IsCurrentGuide(web,version)||!_guideReady)continue;
                    // Finish loading even when a newer timing update arrived during clear.
                    // Otherwise slow WebViews can indefinitely defer the first rig load.
                    var loaded=await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.LoadRig(rig));
                    if(!IsCurrentGuide(web,version)||!_guideReady)continue;
                    if(!WorkoutGuideBridge.IsSuccess(loaded)){GuideFailed();return;}
                    _guideLoadedItem=item.Id;
                    // A timer tick or a navigation change during loading supersedes this snapshot.
                    if(_guidePending)continue;
                }
                var applied=await web.EvaluateJavaScriptAsync(WorkoutGuideBridge.SetTiming(timing));
                if(!IsCurrentGuide(web,version)||!_guideReady)continue;
                if(!WorkoutGuideBridge.IsSuccess(applied)){GuideFailed();return;}
            }
            });
        }
        catch{if(activeWeb is not null&&IsCurrentGuide(activeWeb,version))GuideFailed();}
        finally{_guideUpdating=false;if(!_disposed&&_guidePending&&_guideReady)_=UpdateGuideAsync();}
    }
    private void Refresh()
    {
        if(_disposed)return;
        var presentation=WorkoutPlaybackPresentation.Create(_workout,_index);
        if(presentation is null)
        {
            _action.IsVisible=false;
            if(_skip is not null)_skip.IsVisible=false;
            return;
        }
        var item=_workout.Items[presentation.CurrentIndex];
        var upcoming=_workout.Items[presentation.DisplayIndex];
        var transition=presentation.IsTransition;
        var preparing=presentation.IsPreparation;
        var definition=_workout.Kind==WorkoutKinds.Recovery?null:_state.FindWorkoutExercise(upcoming.ExerciseId);
        var labels=WorkoutPlaybackText.Create(_workout,presentation,definition);
        _meta.Text=labels.Meta;
        _headline.Text=labels.Headline;
        _value.Text=preparing ? _workout.RemainingSeconds.ToString() :
            presentation.ShowsCountdown ? UI.FormatSeconds(_workout.RemainingSeconds) : item.TargetLabel;
        _value.FontSize=presentation.ShowsCountdown?48:28;
        _guidance.IsVisible=presentation.ShowsRecoveryGuidance;
        _guidance.Text=labels.Guidance;
        if(_workout.Kind==WorkoutKinds.Recovery)
        {
            _ring.Fraction=presentation.RecoveryFraction;
            _ringView.Invalidate();
        }
        if(_workout.Kind!=WorkoutKinds.Recovery)
        {
            _progress.Progress=presentation.Progress;
            _phaseSummary.Text=labels.PhaseSummary;
            SemanticProperties.SetDescription(_progress,labels.ProgressDescription);
        }
        _equipmentCue.Text=labels.EquipmentCue;
        _equipmentCue.IsVisible=!string.IsNullOrWhiteSpace(_equipmentCue.Text) && (transition||preparing||!_paused);
        var displayed=DisplayGuideItem();
        _nextGuideBlock.IsVisible=displayed is not null&&!_finished;
        _ownExerciseNotice.IsVisible=displayed is not null&&_state.CustomExercises.Any(x=>x.Exercise.Id==displayed.ExerciseId);
        if(displayed is not null)
        {
            var cueDefinition=displayed.ExerciseId==upcoming.ExerciseId?definition:_state.FindWorkoutExercise(displayed.ExerciseId);
            if(_instructionCache.TryRefresh(displayed,cueDefinition,transition||preparing,out var instructions))
            {
                _nextGuideTitle.Text=instructions.Title;
                _shortInstruction.Text=instructions.ShortInstruction;
                _shortInstruction.IsVisible=!string.IsNullOrWhiteSpace(instructions.ShortInstruction);
                _safetyInstruction.Text=instructions.SafetyInstruction;
                _safetyInstruction.IsVisible=!string.IsNullOrWhiteSpace(instructions.SafetyInstruction);
                _nextGuideText.Text=instructions.Description;
            }
        }
        _action.IsVisible=presentation.ShowsCompletion;
        if(_skip is not null)
        {
            _passBalance.Text=AppLocalization.Format("PassBalance",PassRewards.Balance(_state.Data));
            _skip.IsVisible=presentation.ShowsSkip;
        }
        _action.Text=AppLocalization.Text("WorkoutDoneAction");
        RefreshGuide();
    }
}
