using Mozdulj.Core;
using Mozdulj.Maui.Services;
namespace Mozdulj.Maui.Pages;

public sealed class TodayPage : ContentPage
{
    private readonly AppState _state;
    private readonly VerticalStackLayout _content = UI.Stack();
    private string? _shownDate;
    private int _selectedSlot;
    private int _lastPreference;
    private readonly VerticalStackLayout _dailyCard = new() { Spacing=8 };
    public TodayPage(AppState state)
    {
        _state = state;
        UI.Setup(this, AppLocalization.Text("Today"));
        Content = new ScrollView { Content = _content };
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try { await _state.GetTodayAsync(); Draw(); }
        catch (WorkoutUnavailableException ex)
        {
            _content.Children.Clear();
            _content.Children.Add(UI.Label(ProfileNickname.Greeting(_state.Preferences.Nickname),25,true));
            _content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("TodayError"),20,true),
                UI.Label(ex.Message),UI.Label(AppLocalization.Text("TodayErrorHelp"),13,color:UI.Muted)));
            var existing=_state.Data.Plans.FirstOrDefault(p=>p.Date==WorkoutDay.Today.ToString("yyyy-MM-dd"));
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
            _content.Children.Clear();
            _content.Children.Add(UI.Label(AppLocalization.Text("TodayError"), 20, true));
            _content.Children.Add(UI.Label(ex.Message));
            _content.Children.Add(UI.Label(AppLocalization.Text("TodayErrorHelp")));
        }
    }
    private void Draw()
    {
        _content.Children.Clear();
        var today = WorkoutDay.Today;
        var plan = _state.Data.Plans.First(x => x.Date == today.ToString("yyyy-MM-dd"));
        _content.Children.Add(UI.Label(ProfileNickname.Greeting(_state.Preferences.Nickname), 25, true));
        _content.Children.Add(UI.Label(AppLocalization.Text("ActiveDayInfo"), 14, color:UI.Muted));
        var totalXp = Rewards.TotalXp(_state.Data);
        _content.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("Streak", Rewards.CurrentStreak(_state.Data, today)), 25, true, UI.Purple),
            UI.Label(AppLocalization.Format("FreezeInventory", Rewards.FreezeInventory(_state.Data), Rewards.MaximumFreezeInventory), 15, true),
            UI.Label(AppLocalization.Format("XpLevel", totalXp, Rewards.Level(_state.Data), Rewards.NextFreezeXp(_state.Data)), 14),
            new ProgressBar { Progress = Rewards.LevelFraction(_state.Data), ProgressColor = UI.Purple },
            UI.Label(AppLocalization.Format("NextLevel", Rewards.NextLevelXp(_state.Data)),12,color:UI.Muted),
            UI.Label(AppLocalization.Format("MonthlyActive", Rewards.ActiveDays(_state.Data,today.Year,today.Month)), 13, color:UI.Muted)
        ));
        var weekly=WeeklyGoalTracker.Evaluate(_state.Data,today);
        if(weekly.Enabled)_content.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("WeeklyProgress", weekly.ActiveDays, weekly.TargetDays),17,true),
            new ProgressBar{Progress=Math.Clamp(weekly.ActiveDays/(double)weekly.TargetDays,0,1),ProgressColor=UI.Teal},
            UI.Label(weekly.Message,13,color:UI.Muted)));
        _content.Children.Add(UI.Label(AppLocalization.Text("ThreeWorkouts"), 20, true));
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
        var recover = UI.SubtleAction(recovery?.Status == "completed"
            ? AppLocalization.Text("ViewRecovery")
            : recovery?.Status == "in_progress"
                ? AppLocalization.Text("RestartRelaxation")
                : AppLocalization.Text("OpenRelaxation"));
        recover.Clicked += async (_,_) =>
        {
            if(!recover.IsEnabled)return;
            recover.IsEnabled=false;
            try
            {
                var workout = await _state.GetRecoveryWorkoutAsync();
                await Navigation.PushAsync(new WorkoutPreviewPage(_state, workout));
            }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
            finally {recover.IsEnabled=true;}
        };
        _content.Children.Add(UI.Card(
            UI.Label(RecoveryRoutine.DisplayTitle(recovery,_state.Preferences,_state.Data.ApplicationLanguage),19,true),
            UI.Label(RecoveryRoutine.DisplayDuration(recovery?.Status=="completed" ? recovery.EstimatedSeconds :
                RecoveryRoutine.DurationFor(_state.Preferences,_state.Data.ApplicationLanguage)),25,true,UI.Purple),
            UI.Label(AppLocalization.Text("RecoveryInfo"),13,color:UI.Muted),
            // Folyamatban: a folytatás már a gombon szerepel, külön címke nem kell.
            // Befejezve: az eredmény visszajelzése maradjon látható.
            new Label { Text=recovery?.Status=="completed" ? recoveryStatus : "",
                        FontSize=13, FontAttributes=FontAttributes.Bold, TextColor=UI.Purple,
                        IsVisible=recovery?.Status=="completed" },
            recover));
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
        var previous=UI.Button("‹",false);previous.MinimumWidthRequest=48;previous.IsEnabled=_selectedSlot>0;
        var next=UI.Button("›",false);next.MinimumWidthRequest=48;next.IsEnabled=_selectedSlot<workouts.Length-1;
        SemanticProperties.SetDescription(previous,AppLocalization.Text("PreviousWorkout"));
        SemanticProperties.SetDescription(next,AppLocalization.Text("NextWorkout"));
        previous.Clicked+=(_,_)=>Move(-1);next.Clicked+=(_,_)=>Move(1);
        var index=UI.Label(string.Join("   ",workouts.Select((_,i)=>i==_selectedSlot?"●":"○")),16,true);
        index.HorizontalTextAlignment=TextAlignment.Center;index.VerticalOptions=LayoutOptions.Center;
        SemanticProperties.SetDescription(index,AppLocalization.Format("WorkoutPosition",_selectedSlot+1,workouts.Length));
        var nav=new Grid {ColumnSpacing=8,ColumnDefinitions={new ColumnDefinition{Width=GridLength.Auto},
            new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Auto}}};
        nav.Add(previous,0,0);nav.Add(index,1,0);nav.Add(next,2,0);
        var colors=UI.HighContrast ? new[]{"#F1E8FF","#6B3FA0","#281445"}
            : UI.IsDark ? new[]{"#453261","#58357B","#30184D"}
            : new[]{"#EEE5FA","#D5BDEB","#67409B"};
        var paletteIndex=Math.Clamp(w.Slot-1,0,2);
        var foreground=UI.HighContrast ? (paletteIndex==0?Color.FromArgb("#1B102A"):Colors.White)
            : UI.IsDark || paletteIndex==2 ? Colors.White : Color.FromArgb("#281843");
        var status=w.Status switch
        {
            "completed"=>AppLocalization.Text("Completed"),"in_progress"=>AppLocalization.Text("Resume"),
            "partial"=>AppLocalization.Text("Partial"),_=>AppLocalization.Text("Available")
        };
        var focus=WorkoutFocus.Display(w);
        var action=UI.Button(w.Status=="completed"?AppLocalization.Text("View"):AppLocalization.Text("TaskList"),false);
        action.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutPreviewPage(_state,w));
        var card=UI.Card(UI.Label(AppLocalization.Format("WorkoutTargetMinutes",w.TargetMinutes),14,true,foreground),
            UI.Label(AppLocalization.Format("EstimatedMinutes",Math.Ceiling(w.EstimatedSeconds/60.0)),30,true,foreground),
            UI.Label(string.IsNullOrEmpty(focus)?PresentationText.Known(w.Title):focus,20,true,foreground),
            UI.Label(AppLocalization.Format("WorkoutCountOnly",w.Items.Count)+" · "+status,13,color:foreground),
            action);
        if(w.Status=="planned" && w.Items.All(i=>i.Status=="pending"))
        {
            var change=UI.Button(AppLocalization.Text("ChangeWorkoutFocus"),false);
            change.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutFocusPage(_state,w));
            if(card.Content is VerticalStackLayout stack)stack.Children.Add(change);
        }
        card.BackgroundColor=Color.FromArgb(colors[paletteIndex]);
        var left=new SwipeGestureRecognizer{Direction=SwipeDirection.Left};
        var right=new SwipeGestureRecognizer{Direction=SwipeDirection.Right};
        left.Swiped+=(_,_)=>Move(1);right.Swiped+=(_,_)=>Move(-1);
        card.GestureRecognizers.Add(left);card.GestureRecognizers.Add(right);
        _dailyCard.Children.Add(card);_dailyCard.Children.Add(nav);
    }
}
