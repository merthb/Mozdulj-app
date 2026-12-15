using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Microsoft.Maui.Dispatching;
namespace Mozdulj.Maui.Pages;

public sealed class TodayPage : ContentPage
{
    private readonly AppState _state;
    private readonly VerticalStackLayout _content = UI.Stack();
    private string? _shownDate;
    private int _selectedSlot;
    private int _lastPreference;
    private readonly IDispatcherTimer _dayTimer;
    private DateOnly? _displayDay;
    private bool _visible,_refreshing;
    private readonly VerticalStackLayout _dailyCard = new() { Spacing=8 };
    public TodayPage(AppState state)
    {
        _state = state;
        UI.Setup(this, AppLocalization.Text("Today"));
        Content = new ScrollView { Content = _content };
        _dayTimer=Dispatcher.CreateTimer();
        _dayTimer.Interval=TimeSpan.FromSeconds(5);
        _dayTimer.Tick+=async (_,_)=>{
            // Never open a new reward day while a previous day's player is in a modal.
            if(_visible && !_refreshing && Navigation.ModalStack.Count==0 && _displayDay!=_state.Today)
                await RefreshTodayAsync();
        };
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _visible=true;
        _dayTimer.Start();
        await RefreshTodayAsync();
    }
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _visible=false;
        _dayTimer.Stop();
    }
    private async Task RefreshTodayAsync()
    {
        if(_refreshing || !_visible)return;
        _refreshing=true;
        _displayDay=_state.Today;
        try
        {
            var plan=await _state.GetTodayAsync();
            if(!_visible)return;
            if(plan.Date!=_state.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))return;
            Draw(plan);
        }
        catch (WorkoutUnavailableException ex)
        {
            if(!_visible || _displayDay!=_state.Today)return;
            _content.Children.Clear();
            _content.Children.Add(UI.Label(ProfileNickname.Greeting(_state.Preferences.Nickname),25,true));
            _content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("TodayError"),20,true),
                UI.Label(ex.Message),UI.Label(AppLocalization.Text("TodayErrorHelp"),13,color:UI.Muted)));
            var retry=UI.Button(AppLocalization.Text("RetryDailyWorkout"),false);
            retry.Clicked+=async (_,_)=>await RefreshTodayAsync();
            _content.Children.Add(retry);
            var preferences=UI.Button(AppLocalization.Text("ProfileWorkoutSettings"),false);
            preferences.Clicked+=async (_,_)=>await Navigation.PushModalAsync(new NavigationPage(new ProfileEditPage(_state,true))
                {BarBackgroundColor=UI.Background,BarTextColor=UI.Ink});
            _content.Children.Add(preferences);
            var library=UI.Button(AppLocalization.Text("CatalogTab"),false);
            library.Clicked+=(_,_)=>{
                if(Parent is NavigationPage navigation && navigation.Parent is RootTabs tabs)tabs.CurrentPage=tabs.Children[1];
            };
            _content.Children.Add(library);
            var existing=_state.Data.Plans.FirstOrDefault(p=>p.Date==_state.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            // An unavailable new offer must not hide sessions that are already started or completed.
            var retained=existing?.Workouts.Where(w=>w.Status!="planned" ||
                WorkoutCoherence.IsReadyToStart(_state.Catalog,w)).ToList() ?? [];
            if(retained.Count>0)
            {
                _content.Children.Add(_dailyCard);
                ShowWorkout(new DailyPlan{Date=existing!.Date,Workouts=retained});
            }
            DrawRecovery(existing?.RecoveryWorkout);
        }
        catch (Exception ex)
        {
            if(!_visible || _displayDay!=_state.Today)return;
            _content.Children.Clear();
            _content.Children.Add(UI.Label(AppLocalization.Text("TodayError"), 20, true));
            _content.Children.Add(UI.Label(ex.Message));
            _content.Children.Add(UI.Label(AppLocalization.Text("TodayErrorHelp")));
            var retry=UI.Button(AppLocalization.Text("RetryDailyWorkout"),false);
            retry.Clicked+=async (_,_)=>await RefreshTodayAsync();
            _content.Children.Add(retry);
        }
        finally { _refreshing=false; }
    }
    private void Draw(DailyPlan plan)
    {
        _content.Children.Clear();
        var today = DateOnly.ParseExact(plan.Date,"yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
        _content.Children.Add(UI.Label(ProfileNickname.Greeting(_state.Preferences.Nickname),25,true));
        DrawRewardHeader(today);
        if(!FirstUseGuide.Dismissed)
        {
            var tip=new Grid{ColumnSpacing=6,ColumnDefinitions={
                new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Auto}}};
            var open=UI.SubtleAction("ⓘ "+AppLocalization.Text("GuideTitle"));
            open.HorizontalOptions=LayoutOptions.Start;
            open.Clicked+=async (_,_)=>await Navigation.PushAsync(FirstUseGuide.CreatePage());
            var dismiss=UI.Button("×",false);
            dismiss.MinimumWidthRequest=44;
            SemanticProperties.SetDescription(dismiss,AppLocalization.Text("GuideDismiss"));
            dismiss.Clicked+=(_,_)=>{FirstUseGuide.Dismiss();_content.Children.Remove(tip);};
            tip.Add(open,0,0);tip.Add(dismiss,1,0);_content.Children.Add(tip);
        }
        _content.Children.Add(UI.Label(AppLocalization.Text(ActiveDayRules.IsActive(_state.Data,today)?
            "HomeAlreadyActive":"HomeWorkoutPrompt"),18,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("HomeChoiceHint"),13,color:UI.Muted));
        var preferred=WorkoutFocus.PreferredMinutes(_state.Preferences.WorkoutMinutes);
        if(_shownDate!=plan.Date || _lastPreference!=preferred)
        {
            _shownDate=plan.Date;
            _lastPreference=preferred;
            _selectedSlot=Array.IndexOf(WorkoutFocus.Durations,preferred);
        }
        _content.Children.Add(_dailyCard);
        ShowWorkout(plan);

        DrawRecovery(plan.RecoveryWorkout);
        DrawMotivation(today);
    }

    private void DrawRewardHeader(DateOnly today)
    {
        var data=_state.Data;
        var summary=new Grid{ColumnSpacing=5};
        void AddMetric(int col,string value,string title,string hint)
        {
            summary.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Star});
            var action=UI.Button(value+"\n"+title,false);
            action.FontSize=13;action.Padding=new Thickness(3,6);
            action.MinimumHeightRequest=48;
            SemanticProperties.SetDescription(action,title+" · "+value);
            action.Clicked+=async (_,_)=>await DisplayAlertAsync(title,value+"\n\n"+hint,AppLocalization.Text("OK"));
            summary.Add(action,col,0);
        }
        AddMetric(0,"🔥 "+Rewards.CurrentStreak(data,today),AppLocalization.Text("RewardStreak"),AppLocalization.Text("RewardStreakHelp"));
        AddMetric(1,"🧊 "+Rewards.FreezeInventory(data),AppLocalization.Text("RewardFreeze"),AppLocalization.Text("RewardFreezeHelp"));
        AddMetric(2,"🎟 "+PassRewards.Balance(data),AppLocalization.Text("RewardPass"),AppLocalization.Text("PassRewardInfo"));
        _content.Children.Add(summary);
        var start=Rewards.CurrentLevelStartXp(data);
        var next=Rewards.NextLevelXp(data);
        var xp=Rewards.TotalXp(data);
        var progress=UI.Label(AppLocalization.Format("HomeLevelProgress",Rewards.Level(data),Math.Max(0,xp-start),Math.Max(0,next-start)),13,true,UI.Purple);
        var tap=new TapGestureRecognizer();
        tap.Tapped+=async (_,_)=>await DisplayAlertAsync(AppLocalization.Text("RewardXp"),
            AppLocalization.Format("HomeLevel",Rewards.Level(data),xp)+"\n\n"+AppLocalization.Text("RewardXpHelp"),AppLocalization.Text("OK"));
        progress.GestureRecognizers.Add(tap);
        SemanticProperties.SetHint(progress,AppLocalization.Text("RewardXpHelp"));
        _content.Children.Add(new VerticalStackLayout{Spacing=3,Children={progress,
            new ProgressBar{Progress=Rewards.LevelFraction(data),ProgressColor=UI.Purple}}});
    }

    private void DrawMotivation(DateOnly today)
    {
        var xp=Rewards.TotalXp(_state.Data);
        var weekly=WeeklyGoalTracker.Evaluate(_state.Data,today);
        var details=new VerticalStackLayout{Spacing=8,IsVisible=false,Children={
            UI.Label(AppLocalization.Format("FreezeInventory",Rewards.FreezeInventory(_state.Data),Rewards.MaximumFreezeInventory),14),
            UI.Label(AppLocalization.Format("NextLevel",Rewards.NextLevelXp(_state.Data)),13,color:UI.Muted),
            UI.Label(AppLocalization.Format("MonthlyActive",Rewards.ActiveDays(_state.Data,today.Year,today.Month)),13,color:UI.Muted),
            UI.Label(AppLocalization.Text("ActiveDayInfo"),13,color:UI.Muted)
        }};
        var toggle=UI.SubtleAction(AppLocalization.Text("ShowProgressDetails"));
        toggle.Clicked+=(_,_)=>{details.IsVisible=!details.IsVisible;toggle.Text=AppLocalization.Text(details.IsVisible?"HideProgressDetails":"ShowProgressDetails");};
        var card=UI.Card(toggle,details);
        if(weekly.Enabled && card.Content is VerticalStackLayout stack)
        {
            stack.Children.Insert(0,UI.Label(AppLocalization.Format("WeeklyProgress",weekly.ActiveDays,weekly.TargetDays),14,true));
            stack.Children.Insert(1,new ProgressBar{Progress=Math.Clamp(weekly.ActiveDays/(double)weekly.TargetDays,0,1),ProgressColor=UI.Teal});
            details.Children.Add(UI.Label(weekly.Message,13,color:UI.Muted));
        }
        _content.Children.Add(card);
    }

    private async Task<string?> ChooseRecoverySourceAsync()
    {
        var choices=RelaxationAudioReferences.SessionSources(_state.Preferences,_state.Data.ApplicationLanguage);
        if(choices.Count==1)return choices[0];
        string Label(string source)=>source switch
        {
            RelaxationAudioReferences.BuiltIn=>AppLocalization.Text("GuidedRelaxationTitle")+" – "+RecoveryRoutine.GuidedAuthor+" (10:29)",
            RelaxationAudioReferences.Custom=>AppLocalization.Text("SettingsUi010")+" (10:00)",
            _=>AppLocalization.IsEnglish?"Silence (10:00)":"Csend (10:00)"
        };
        var labels=choices.Select(Label).ToArray();
        var selected=await DisplayActionSheetAsync(AppLocalization.IsEnglish?"Relaxation audio":"Relaxáció hanganyaga",
            AppLocalization.Text("Cancel"),null,labels);
        var index=Array.IndexOf(labels,selected);
        return index<0?null:choices[index];
    }

    private void DrawRecovery(Workout? recovery)
    {
        _content.Children.Add(UI.Label(AppLocalization.Text("RelaxSeparateTitle"),20,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("RelaxSeparatePrompt"),14,color:UI.Muted));
        var recoveryStatus = recovery?.Status switch
        {
            "completed" => AppLocalization.Text("RecoveryDone"),
            "in_progress" => AppLocalization.Text("RecoveryInterrupted"),
            _ => AppLocalization.Text("NotStarted")
        };
        var recover = UI.Button(recovery?.Status == "completed"
            ? AppLocalization.Text("ViewRecovery")
            : recovery?.Status == "in_progress"
                ? AppLocalization.Text("RestartRelaxation")
                : AppLocalization.Text("OpenRelaxation"),false);
        recover.Clicked += async (_,_) =>
        {
            if(!recover.IsEnabled)return;
            recover.IsEnabled=false;
            try
            {
                var source=recovery?.Status=="completed"?null:await ChooseRecoverySourceAsync();
                if(recovery?.Status!="completed" && source is null)return;
                var workout = await _state.GetRecoveryWorkoutAsync(source);
                await Navigation.PushAsync(new WorkoutPreviewPage(_state,workout,source));
            }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
            finally {recover.IsEnabled=true;}
        };
        var recoveryCard=UI.Card(
            UI.Label(recovery?.Status=="completed"?RecoveryRoutine.DisplayTitle(recovery,_state.Preferences,_state.Data.ApplicationLanguage):
                AppLocalization.Text("RelaxationTitle"),19,true),
            UI.Label(recovery?.Status=="completed"?RecoveryRoutine.DisplayDuration(recovery.EstimatedSeconds):
                AppLocalization.IsEnglish?"Choose audio and duration":"Hanganyag és időtartam választása",20,true,UI.Purple),
            UI.Label(AppLocalization.Text("HomeRecoveryHint"),13,color:UI.Muted),
            // Folyamatban: a folytatás már a gombon szerepel, külön címke nem kell.
            // Befejezve: az eredmény visszajelzése maradjon látható.
            new Label { Text=recovery?.Status=="completed" ? recoveryStatus : "",
                        FontSize=13, FontAttributes=FontAttributes.Bold, TextColor=UI.Purple,
                        IsVisible=recovery?.Status=="completed" },
            recover);
        if(recovery?.Status=="completed" && recoveryCard.Content is VerticalStackLayout body)
        {
            var replay=UI.Button(AppLocalization.Text("ReplayRelaxation"));
            replay.Clicked+=async (_,_)=>{
                if(!replay.IsEnabled)return;
                replay.IsEnabled=false;
                try
                {
                    var source=await ChooseRecoverySourceAsync();
                    if(source is null)return;
                    var fresh=RecoveryRoutine.CreateReplay(recovery,_state.Today,source==RelaxationAudioReferences.BuiltIn);
                    await WorkoutStartFlow.OpenPlayerAsync(this,_state,fresh,replay:true,recoverySource:source);
                }
                catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
                finally{replay.IsEnabled=true;}
            };
            body.Children.Add(UI.Label(AppLocalization.Text("ReplayRelaxationHint"),13,color:UI.Muted));
            body.Children.Add(replay);
        }
        _content.Children.Add(recoveryCard);
    }

    private void ShowWorkout(DailyPlan plan)
    {
        var workouts=plan.Workouts.OrderBy(w=>w.Slot).ToArray();
        _dailyCard.Children.Clear();
        if(workouts.Length==0)return;
        _selectedSlot=Math.Clamp(_selectedSlot,0,workouts.Length-1);
        var w=workouts[_selectedSlot];
        void Move(int step)
        {
            _selectedSlot=Math.Clamp(_selectedSlot+step,0,workouts.Length-1);
            ShowWorkout(plan);
        }
        var nav=new Grid{ColumnSpacing=6};
        for(var i=0;i<workouts.Length;i++)
        {
            int index=i;
            nav.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Star});
            var label=AppLocalization.Format("Minutes",workouts[i].TargetMinutes);
            var offer=workouts[i];
            var mark=offer.Status switch{"completed"=>" ✓","in_progress"=>" ▷","partial"=>" ◐","cancelled"=>" ·",_=>""};
            var button=UI.Button(label+mark,i==_selectedSlot);
            button.Padding=new Thickness(4,8);button.FontSize=13;
            SemanticProperties.SetDescription(button,label+" · "+AppLocalization.Format("WorkoutPosition",i+1,workouts.Length)+" · "+
                AppLocalization.Text(offer.Status switch{"completed"=>"Completed","in_progress"=>"Resume","partial"=>"Partial","cancelled"=>"HomeCancelled",_=>"Available"}));
            button.Clicked+=(_,_)=>{_selectedSlot=index;ShowWorkout(plan);};
            nav.Add(button,i,0);
        }
        var colors=UI.HighContrast ? new[]{"#F1E8FF","#6B3FA0","#281445"}
            : UI.IsDark ? new[]{"#453261","#58357B","#30184D"}
            : new[]{"#EEE5FA","#D5BDEB","#67409B"};
        var paletteIndex=Math.Clamp(w.Slot-1,0,2);
        var foreground=UI.HighContrast ? (paletteIndex==0?Color.FromArgb("#1B102A"):Colors.White)
            : UI.IsDark || paletteIndex==2 ? Colors.White : Color.FromArgb("#281843");
        var status=w.Status switch
        {
            "completed"=>AppLocalization.Text("Completed"),"in_progress"=>AppLocalization.Text("Resume"),
            "partial"=>AppLocalization.Text("Partial"),"cancelled"=>AppLocalization.Text("HomeCancelled"),_=>AppLocalization.Text("Available")
        };
        var focus=WorkoutFocus.Display(w);
        bool canStart=w.Status is "planned" or "in_progress";
        var action=UI.Button(AppLocalization.Text(canStart?(w.Status=="in_progress"?"Resume":"WorkoutUi151"):"View"));
        action.Clicked+=async (_,_)=>{
            if(!action.IsEnabled)return;action.IsEnabled=false;
            try
            {
                if(canStart)await WorkoutStartFlow.StartAsync(this,_state,w);
                else await Navigation.PushAsync(new WorkoutPreviewPage(_state,w));
            }
            finally{action.IsEnabled=true;}
        };
        var equipment=w.Items.SelectMany(i=>_state.FindWorkoutExercise(i.ExerciseId)?.Equipment??[])
            .Distinct().Select(PresentationText.Known).ToArray();
        var card=UI.Card(
            UI.Label(AppLocalization.Format("EstimatedMinutes",Math.Ceiling(w.EstimatedSeconds/60.0)),30,true,foreground),
            UI.Label(string.IsNullOrEmpty(focus)?PresentationText.Known(w.Title):focus,20,true,foreground),
            UI.Label(AppLocalization.Format("WorkoutCountOnly",w.Items.Count)+" · "+status,13,color:foreground),
            UI.Label(equipment.Length==0?AppLocalization.Text("HomeNoEquipment"):string.Join(", ",equipment),13,color:foreground),
            action);
        if(canStart && card.Content is VerticalStackLayout body)
        {
            var preview=UI.Button(AppLocalization.Text("HomeViewExercises"),false);
            preview.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutPreviewPage(_state,w));
            body.Children.Add(preview);
        }
        if(w.Status=="planned" && w.Items.All(i=>i.Status=="pending"))
        {
            var change=UI.Button(AppLocalization.Text("HomeOtherFocus"),false);
            change.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutFocusPage(_state,w));
            if(card.Content is VerticalStackLayout stack)stack.Children.Add(change);
        }
        card.BackgroundColor=Color.FromArgb(colors[paletteIndex]);
        var left=new SwipeGestureRecognizer{Direction=SwipeDirection.Left};
        var right=new SwipeGestureRecognizer{Direction=SwipeDirection.Right};
        left.Swiped+=(_,_)=>Move(1);right.Swiped+=(_,_)=>Move(-1);
        card.GestureRecognizers.Add(left);card.GestureRecognizers.Add(right);
        _dailyCard.Children.Add(nav);_dailyCard.Children.Add(card);
    }
}
