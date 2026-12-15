using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Mozdulj.Maui.Platforms.Android;
using Microsoft.Maui.Dispatching;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Storage;
using System.Diagnostics;
using System.Text.Json;

namespace Mozdulj.Maui.Pages;

public sealed class WorkoutPlayerPage : ContentPage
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
    private bool _pageActive;
    private string? _descriptionItem;
    private string? _guideLoadedItem;
    private string? _repGuideItem;
    private List<RepGuideTarget> _repGuideTargets=[];
    private int _repGuideIndex,_repGuideStartedAt;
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
        _timer.Tick+=async (_,_)=>await SafeTickAsync();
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
            if(_syncingRepGuide||_repGuidePicker.SelectedIndex<0||_repGuidePicker.SelectedIndex>=_repGuideTargets.Count)return;
            if(_index<0||_index>=_workout.Items.Count||_repGuideItem!=_workout.Items[_index].Id)return;
            _repGuideIndex=_repGuidePicker.SelectedIndex;
            _repGuideStartedAt=_workout.Items[_index].ActiveSeconds;
            RefreshGuide();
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
                _workout.StartedLocalDate = _sessionDay.ToString("yyyy-MM-dd");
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
                        RecoveryRoutine.Restart(_workout);
                        DeviceDisplay.Current.KeepScreenOn=false;
                        await SaveSessionAsync();
                        await DisplayAlertAsync(AppLocalization.Text("GuidedAudioError"),
                            AppLocalization.Text("GuidedAudioErrorHelp"),AppLocalization.Text("OK"));
                        await _originNavigation.PopModalAsync();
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
        if(!_finished && _workout.Kind==WorkoutKinds.Recovery && _workout.Status==WorkoutStatuses.InProgress)
        {
            _lifecycle.InterruptRecovery();
            RecoveryRoutine.Restart(_workout);
        }
        if(!_finished) _= SaveLifecycleCheckpointAsync();
    }

    private void OnWindowStopped(object? sender, EventArgs e)
    {
        // Leaving the app during recovery also interrupts the continuous block.
        // The next entry must start from 10:00, even when Android kept this page alive.
        if(_finished || _workout.Status!=WorkoutStatuses.InProgress)return;
        if(_workout.Kind!=WorkoutKinds.Recovery)
        {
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
        RecoveryRoutine.Restart(_workout);
        _ = SaveLifecycleCheckpointAsync();
    }

    private async void OnWindowResumed(object? sender, EventArgs e)
    {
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
        if (!_lifecycle.RecoveryInterrupted || _leaving) return;
        _lifecycle.AcknowledgeRecoveryInterruption();
        _leaving = true;
        try
        {
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi166"),
                AppLocalization.Text("WorkoutUi167"),
                AppLocalization.Text("OK"));
            await _originNavigation.PopModalAsync();
        }
        catch { _leaving = false; }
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
                RecoveryRoutine.Restart(_workout);
                await SaveSessionAsync();
                await _originNavigation.PopModalAsync();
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
                try { await _originNavigation.PopModalAsync(); }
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
            _workout.FinishedLocalDate=_sessionDay.ToString("yyyy-MM-dd");
        }
        else if(!alreadyFinalized)await _state.FinishWorkoutAsync(_workout,_sessionDay);
        _finished=true;
        RefreshGuide();
        DeviceDisplay.Current.KeepScreenOn=false;
        var result=new WorkoutResultPage(_state,_workout,async ()=>{
            await _originNavigation.PopModalAsync();
            await _originNavigation.PopModalAsync();
            await _originNavigation.PopToRootAsync();
        },_rewardStart,_replay);
        await _originNavigation.PushModalAsync(result,animated:true);
    }

    private async Task ExpireAsync()
    {
        if(_expired || _finished || _busy || _leaving || !_pageActive)return;
        _expired=true;_paused=true;_timer.Stop();StopSessionAudio();RefreshGuide();
        DeviceDisplay.Current.KeepScreenOn=false;
        if(_workout.Kind==WorkoutKinds.Recovery)RecoveryRoutine.Restart(_workout);
        try
        {
            await SaveSessionAsync();
            await DisplayAlertAsync(AppLocalization.Text("WorkoutDayEnded"),AppLocalization.Text("WorkoutDayEndedHint"),AppLocalization.Text("OK"));
            await _originNavigation.PopModalAsync();
        }
        catch(Exception ex)
        {
            _expired=false;
            await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
        }
    }

    private async Task SafeTickAsync()
    {
        if(_tickRunning)return;
        _tickRunning=true;
        try { await OnTickAsync(); }
        catch(Exception ex)
        {
            _paused=true;_timer.Stop();StopSessionAudio();
            _pause.Text=AppLocalization.Text("WorkoutUi159");
            if(!_finished && _workout.Kind==WorkoutKinds.Recovery)
            {
                _lifecycle.InterruptRecovery();
                RecoveryRoutine.Restart(_workout);
            }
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
                _paused=true;_timer.Stop();_audio.SetPaused(true);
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
            else await _state.CompleteItemAsync(_workout,item,finalize:_index+1>=_workout.Items.Count,sessionDay:_sessionDay);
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
                RecoveryRoutine.Restart(_workout);
                _timer.Stop();StopSessionAudio();_recoveryStartTicks=0;
                await SaveLifecycleCheckpointAsync();
            }
            if(_pageActive && !_lifecycle.StandardBackgrounded)
            {
                await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
                if(_lifecycle.RecoveryInterrupted)OnWindowResumed(this,EventArgs.Empty);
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
        _guideOpen=!_guideOpen;
        Preferences.Default.Set("workout_guide_visible",_guideOpen);
        RefreshGuide();
    }
    private void EnsureGuide()
    {
        if(_guideWeb is null)
        {
            var web=new WebView{HeightRequest=260,HorizontalOptions=LayoutOptions.Fill};
            _guideWeb=web;
            _guideHost.Children.Add(web);
            web.Navigated+=async (_,e)=>
            {
                if(e.Result!=WebNavigationResult.Success){GuideFailed();return;}
                try
                {
                    await web.EvaluateJavaScriptAsync("document.documentElement.classList.toggle('dark',"+(UI.IsDark?"true":"false")+");document.documentElement.classList.toggle('high-contrast',"+(UI.HighContrast?"true":"false")+")");
                    await web.EvaluateJavaScriptAsync("window.setRigLanguage('"+AppLocalization.Language+"')");
                    var result=await web.EvaluateJavaScriptAsync("window.setWorkoutGuideMode()");
                    if(!JsTrue(result)){GuideFailed();return;}
                    _guideReady=true;_guideLoadedItem=null;RefreshGuide();
                }
                catch{GuideFailed();}
            };
            web.Source="rig3d/index.html";
        }
    }
    private static bool JsTrue(string? value)=>value?.Trim().Trim('"')=="true";
    private void GuideFailed()
    {
        _guideReady=false;_guideOpen=false;_guideLoadedItem=null;
        if(_guideWeb is not null)_guideHost.Children.Remove(_guideWeb);
        _guideWeb=null;_guideHost.IsVisible=false;
        _guideToggle.Text=AppLocalization.IsEnglish?"Retry 3D guide":"3D útmutató újrapróbálása";
    }
    private WorkoutGuideTiming? GuideTiming(WorkoutItem? item)
    {
        if(item is null)return null;
        if(_workout.PlaybackPhase is WorkoutPlaybackPhases.Preparation or WorkoutPlaybackPhases.Transition)
            return Rig3DMovement.ForWorkoutPreview(_workout,_index,_paused);
        if(item.Measure!="reps")return Rig3DMovement.ForTimedWorkout(_workout,item,_paused);
        if(_repGuideItem!=item.Id)
        {
            _repGuideItem=item.Id;
            _repGuideTargets=Rig3DMovement.RepetitionGuideTargets(item);
            _repGuideIndex=0;_repGuideStartedAt=item.ActiveSeconds;
            _syncingRepGuide=true;
            try
            {
                _repGuidePicker.ItemsSource=_repGuideTargets.Select(t=>$"{t.Count} {TimedTargets.Direction(t.Direction)}").ToList();
                _repGuidePicker.SelectedIndex=_repGuideTargets.Count>0?0:-1;
            }
            finally{_syncingRepGuide=false;}
        }
        var target=_repGuideTargets.Count>0?_repGuideTargets[_repGuideIndex]:null;
        return Rig3DMovement.ForRepetitionWorkout(_workout,item,target,_repGuideStartedAt,_paused);
    }
    private WorkoutItem? DisplayGuideItem()
    {
        var index=Rig3DMovement.GuideItemIndex(_workout,_index);
        return index<0?null:_workout.Items[index];
    }
    private void RefreshGuide()
    {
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
        try
        {
            while(_guidePending&&_guideReady&&_guideWeb is { } web)
            {
                _guidePending=false;
                var item=DisplayGuideItem();
                var timing=GuideTiming(item);
                var rig=item is null?null:_state.FindWorkoutExercise(item.ExerciseId)?.Pose.Rig3D;
                if(!_pageActive||!_guideOpen||_finished||timing is null||rig is null)
                {
                    await web.EvaluateJavaScriptAsync("window.clearWorkoutGuide()");
                    continue;
                }
                if(_guideLoadedItem!=item!.Id)
                {
                    await web.EvaluateJavaScriptAsync("window.clearWorkoutGuide()");
                    var encoded=Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(Rig3DMovement.ForDisplay(rig),CatalogCodec.JsonOptions));
                    if(!JsTrue(await web.EvaluateJavaScriptAsync("window.loadRigBase64('"+encoded+"')")))
                    {GuideFailed();return;}
                    _guideLoadedItem=item.Id;
                    // A timer tick or a navigation change during loading supersedes this snapshot.
                    if(_guidePending)continue;
                }
                var payload=Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(timing,CatalogCodec.JsonOptions));
                if(!JsTrue(await web.EvaluateJavaScriptAsync("window.setWorkoutGuideBase64('"+payload+"')")))
                {GuideFailed();return;}
            }
        }
        catch{GuideFailed();}
        finally{_guideUpdating=false;if(_guidePending&&_guideReady)_=UpdateGuideAsync();}
    }
    private void Refresh()
    {
        if(_workout.Items.Count==0) return;
        var item=_workout.Items[_index];
        var transition=_workout.PlaybackPhase==WorkoutPlaybackPhases.Transition;
        var preparing=_workout.PlaybackPhase==WorkoutPlaybackPhases.Preparation;
        _meta.Text = _workout.Kind == WorkoutKinds.Recovery ? AppLocalization.Text("WorkoutUi175")
            : preparing ? AppLocalization.Text("WorkoutUi176")
            : transition ? AppLocalization.Format("WorkoutUi254", _index+2, _workout.Items.Count)
            : $"{_index+1}/{_workout.Items.Count} · {PresentationText.Known(item.Category)}";
        _headline.Text = _workout.Kind == WorkoutKinds.Recovery ? AppLocalization.Text("WorkoutUi177")
            : preparing ? AppLocalization.Text("WorkoutUi178")+(_state.FindWorkoutExercise(item.ExerciseId)?.DisplayName ?? item.Name)
            : transition ? AppLocalization.Text("WorkoutUi179")+(_state.FindWorkoutExercise(_workout.Items[_index+1].ExerciseId)?.DisplayName ?? _workout.Items[_index+1].Name) : (_state.FindWorkoutExercise(item.ExerciseId)?.DisplayName ?? item.Name);
        if(!transition && !preparing && item.Measure=="time" && item.TimeTargets is {Count:>0} segments)
        {
            int index=TimedTargets.Index(item);
            var current=segments[index];
            _meta.Text += " · "+AppLocalization.Format("TimeSegment",index+1,segments.Count);
            if(current.Code!="all")_headline.Text+="\n"+TimedTargets.Direction(current.Code);
            if(index+1<segments.Count)
                _meta.Text+="\n"+AppLocalization.Format("TimeNext",TimedTargets.Direction(segments[index+1].Code),segments[index+1].Seconds);
        }
        _value.Text=preparing ? _workout.RemainingSeconds.ToString() :
            transition || item.Measure=="time" ? UI.FormatSeconds(_workout.RemainingSeconds) : item.TargetLabel;
        _value.FontSize=preparing||transition||item.Measure=="time"?48:28;
        _guidance.IsVisible=_workout.Kind==WorkoutKinds.Recovery && !transition && !preparing;
        _guidance.Text=_workout.Kind==WorkoutKinds.Recovery ? AppLocalization.Text("RelaxationCalmPrompt") : item.Instruction;
        if(_workout.Kind==WorkoutKinds.Recovery)
        {
            _ring.Fraction=Math.Clamp(1-_workout.RemainingSeconds/(double)Math.Max(1,_workout.EstimatedSeconds),0,1);
            _ringView.Invalidate();
        }
        var upcoming = transition && _index+1<_workout.Items.Count ? _workout.Items[_index+1] : item;
        if(_workout.Kind!=WorkoutKinds.Recovery)
        {
            var phaseName=upcoming.Phase switch
            {
                "warmup"=>AppLocalization.Text("WorkoutUi140"),
                "main"=>AppLocalization.Text("WorkoutUi141"),
                "cooldown"=>AppLocalization.Text("WorkoutUi142"),
                _=>""
            };
            var resolved=_workout.Items.Count(i=>i.Status is WorkoutItemStatuses.Completed or WorkoutItemStatuses.Skipped);
            _progress.Progress=resolved/(double)_workout.Items.Count;
            _phaseSummary.Text=phaseName+" · "+AppLocalization.Format("WorkoutProgressCount",resolved,_workout.Items.Count);
            SemanticProperties.SetDescription(_progress,AppLocalization.Format("WorkoutProgressCount",resolved,_workout.Items.Count));
        }
        var requiredEquipment=_workout.Kind==WorkoutKinds.Recovery ? null : _state.FindWorkoutExercise(upcoming.ExerciseId);
        if(ExerciseDemand.IsDemanding(requiredEquipment))
            _meta.Text+="\n◆ "+ExerciseDemand.Label(requiredEquipment);
        _equipmentCue.Text=requiredEquipment?.Equipment.Count>0
            ? AppLocalization.Text("WorkoutUi180") + requiredEquipment.EquipmentLabel : "";
        _equipmentCue.IsVisible=!string.IsNullOrWhiteSpace(_equipmentCue.Text) && (transition||preparing||!_paused);
        var displayed=DisplayGuideItem();
        _nextGuideBlock.IsVisible=displayed is not null&&!_finished;
        _ownExerciseNotice.IsVisible=displayed is not null&&_state.CustomExercises.Any(x=>x.Exercise.Id==displayed.ExerciseId);
        if(displayed is not null)
        {
            _nextGuideTitle.Text=transition||preparing
                ? AppLocalization.Text("WorkoutUi181")
                : (AppLocalization.IsEnglish?"Exercise instructions":"Gyakorlat leírása");
            var cueDefinition=_state.FindWorkoutExercise(displayed.ExerciseId);
            _shortInstruction.Text=cueDefinition is null?displayed.Instruction:
                (transition||preparing?cueDefinition.DisplayText.StartingPosition:cueDefinition.DisplayText.Summary);
            _shortInstruction.IsVisible=!string.IsNullOrWhiteSpace(_shortInstruction.Text);
            var safety=cueDefinition?.DisplayText.SafetyNote;
            _safetyInstruction.IsVisible=!string.IsNullOrWhiteSpace(safety);
            _safetyInstruction.Text=_safetyInstruction.IsVisible?AppLocalization.Text("PlayerSafetyCue")+safety:"";
            if(_descriptionItem!=displayed.Id)
            {
                _descriptionItem=displayed.Id;
                var definition=_state.FindWorkoutExercise(displayed.ExerciseId);
                if(definition is null) _nextGuideText.Text=displayed.Instruction;
                else
                {
                    var steps=ExerciseText.DeduplicateStartingPosition(definition.DisplayText.StartingPosition,definition.DisplayText.Steps);
                    var description=(string.IsNullOrWhiteSpace(definition.DisplayText.StartingPosition)?"":
                        AppLocalization.Text("WorkoutUi182")+definition.DisplayText.StartingPosition+"\n\n") +
                        string.Join("\n",steps.Select((step,i)=>$"{i+1}. {step}"));
                    _nextGuideText.Text=string.IsNullOrWhiteSpace(description)?displayed.Instruction:description;
                }
            }
        }
        _action.IsVisible=!transition && !preparing && item.Measure=="reps";
        if(_skip is not null)
        {
            _passBalance.Text=AppLocalization.Format("PassBalance",PassRewards.Balance(_state.Data));
            _skip.IsVisible=_workout.Kind!=WorkoutKinds.Recovery && !preparing && !transition;
        }
        _action.Text=AppLocalization.Text("WorkoutDoneAction");
        RefreshGuide();
    }
}
