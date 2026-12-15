using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

public sealed class StatisticsPage : ContentPage
{
    private readonly AppState _state;
    private readonly VerticalStackLayout _content = UI.Stack();
    private DateOnly _month;
    private DateOnly _selected;

    public StatisticsPage(AppState state)
    {
        _state = state;
        _selected=state.Today;
        _month=new DateOnly(_selected.Year,_selected.Month,1);
        UI.Setup(this, AppLocalization.Text("SettingsUi059"));
        Content = new ScrollView { Content = _content };
    }

    protected override void OnAppearing() { base.OnAppearing(); Draw(); }

    private void Draw()
    {
        _content.Children.Clear();
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi060"), 25, true));
        var first = _month;
        var last = new DateOnly(first.Year, first.Month,
            DateTime.DaysInMonth(first.Year,first.Month));
        var values = ActivityStatistics.ForPeriod(_state.Data,first,last);
        var header = new Grid { ColumnDefinitions = {
            new ColumnDefinition { Width=GridLength.Auto },
            new ColumnDefinition { Width=GridLength.Star },
            new ColumnDefinition { Width=GridLength.Auto } }, ColumnSpacing = 8 };
        var back = UI.Button("‹",false);
        back.IsEnabled=first.Year>1 || first.Month>1;
        SemanticProperties.SetDescription(back,AppLocalization.Text("PreviousMonth"));
        back.Clicked += (_,_) => { _month = _month.AddMonths(-1); _selected=_month; Draw(); };
        Grid.SetColumn(back,0); header.Children.Add(back);
        var monthName = UI.Label(first.ToDateTime(TimeOnly.MinValue).ToString(AppLocalization.IsEnglish ? "MMMM yyyy" : "yyyy. MMMM",
            AppLocalization.Culture),19,true);
        monthName.HorizontalTextAlignment = TextAlignment.Center;
        monthName.VerticalTextAlignment = TextAlignment.Center;
        Grid.SetColumn(monthName,1); header.Children.Add(monthName);
        var next = UI.Button("›",false);
        next.IsEnabled = first.AddMonths(1) <= new DateOnly(_state.Today.Year, _state.Today.Month, 1);
        SemanticProperties.SetDescription(next,AppLocalization.Text("NextMonth"));
        next.Clicked += (_,_) => { _month = _month.AddMonths(1); _selected=_month; Draw(); };
        Grid.SetColumn(next,2); header.Children.Add(next);
        _content.Children.Add(header);
        var tracked = values.Where(x => x.Date <= _state.Today).ToArray();
        var activeDates=ActiveDayRules.Dates(_state.Data);
        var protectedDates=(_state.Data.RewardProgress?.ProtectedDates??[]).ToHashSet();
        var activeDays=tracked.Count(x=>activeDates.Contains(x.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)));
        int xp = tracked.Sum(x=>x.Xp);
        int tasks = tracked.Sum(x=>x.CompletedExercises);
        int workouts = tracked.Sum(x=>x.CompletedWorkouts);
        int seconds = tracked.Sum(x=>x.ActiveSeconds);
        var unknownTime = tracked.Any(x=>!x.TimeKnown);
        var weeklyAwards=WeeklyGoalTracker.AwardsInMonth(_state.Data,first.Year,first.Month);
        _content.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("SettingsUi111", activeDays,workouts),19,true),
            UI.Label(AppLocalization.Format("SettingsUi112", tasks,xp),15),
            UI.Label(AppLocalization.Format("SettingsUi113", Duration(seconds), unknownTime ? AppLocalization.Text("SettingsUi102") : ""),14,color:UI.Muted),
            UI.Label(AppLocalization.Format("SettingsUi114", tracked.Count(x=>x.RecoveryCompleted)),13,color:UI.Teal),
            new Label{Text=AppLocalization.Format("SettingsUi115",weeklyAwards),FontSize=14,
                FontAttributes=FontAttributes.Bold,TextColor=UI.Purple,
                IsVisible=_state.Preferences.WeeklyTargetDays>0 || weeklyAwards>0}));
        var calendar=new Grid{ColumnSpacing=3,RowSpacing=5};
        for(int i=0;i<7;i++)calendar.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Star});
        for(int i=0;i<7;i++)calendar.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
        for(int i=0;i<7;i++)
        {
            var day=(DayOfWeek)((i+1)%7);
            var name=UI.Label(AppLocalization.Culture.DateTimeFormat.GetShortestDayName(day),12,true,UI.Muted);
            name.HorizontalTextAlignment=TextAlignment.Center;
            calendar.Add(name,i,0);
        }
        var offset=((int)first.DayOfWeek+6)%7;
        foreach(var day in values)
        {
            var index=offset+day.Date.Day-1;
            var active=activeDates.Contains(day.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            var recovery=day.RecoveryCompleted;
            var protection=protectedDates.Contains(day.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
            var future=day.Date>_state.Today;
            var selected=day.Date==_selected;
            var button=UI.Button(day.Date.Day.ToString(),active);
            button.FontSize=13;button.Padding=new Thickness(0,5);
            button.MinimumHeightRequest=44;
            button.CornerRadius=10;
            button.BorderWidth=selected?2:0;button.BorderColor=UI.Purple;
            if(!active && recovery){button.BackgroundColor=UI.SuccessBackground;button.TextColor=UI.Teal;}
            else if(!active){button.BackgroundColor=UI.CardColor;button.TextColor=UI.Ink;}
            if(active)button.Text+=" ✓";
            if(recovery)button.Text+=" ·";
            if(protection)button.Text+=" ◇";
            if(future){button.IsEnabled=false;button.Opacity=.45;}
            SemanticProperties.SetDescription(button,day.Date.ToString("D",AppLocalization.Culture)+" · "+
                (active?AppLocalization.Text("JournalActive"):"")+(recovery?" "+AppLocalization.Text("JournalRecovery"):"")+
                (protection?" "+AppLocalization.Text("JournalProtected"):""));
            button.Clicked+=(_,_)=>{_selected=day.Date;Draw();};
            calendar.Add(button,index%7,1+index/7);
        }
        _content.Children.Insert(2,UI.Card(calendar,
            UI.Label("✓ "+AppLocalization.Text("JournalActive")+"    · "+AppLocalization.Text("JournalRecovery")+
                "    ◇ "+AppLocalization.Text("JournalProtected"),12,color:UI.Muted)));
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi061"),19,true));
        foreach (var item in tracked.Where(x=>x.Date==_selected))
        {
            var dateLabel = item.Date.ToDateTime(TimeOnly.MinValue)
                .ToString(AppLocalization.IsEnglish ? "dddd, d MMMM" : "MMMM d., dddd",AppLocalization.Culture);
            var time = item.TimeKnown ? Duration(item.ActiveSeconds) :
                item.ActiveSeconds > 0 ? Duration(item.ActiveSeconds)+AppLocalization.Text("SettingsUi062") : AppLocalization.Text("SettingsUi063");
            var sub = item.CompletedExercises == 0 && !item.RecoveryCompleted && item.CompletedWorkouts == 0 && item.ActiveSeconds == 0
                ? AppLocalization.Text("SettingsUi064")
                : AppLocalization.Format("SettingsUi116", item.CompletedExercises,item.CompletedWorkouts,item.Xp);
            _content.Children.Add(UI.Card(
                UI.Label(dateLabel,16,true),
                UI.Label(sub,14),
                UI.Label(AppLocalization.Format("SettingsUi117", time) + (item.PartialWorkouts>0 ? AppLocalization.Format("SettingsUi118", item.PartialWorkouts) : ""),13,color:UI.Muted),
                item.RecoveryCompleted ? UI.Label(AppLocalization.Text("SettingsUi065"),13,color:UI.Teal)
                    : UI.Label("",1),
                new Label{Text="◇ "+AppLocalization.Text("JournalProtected"),TextColor=UI.Purple,FontSize=13,
                    IsVisible=protectedDates.Contains(item.Date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))}));
            DrawSessions(item.Date);
        }
    }
    private void DrawSessions(DateOnly day)
    {
        var key=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var data=_state.Data;
        var sessions=data.Plans.SelectMany(p=>p.Workouts.Concat(p.RecoveryWorkout is null?
            Enumerable.Empty<Workout>():new[]{p.RecoveryWorkout}).Select(w=>(Plan:p.Date,Workout:w)))
            .Where(x=>(string.IsNullOrWhiteSpace(x.Workout.FinishedLocalDate)?
                string.IsNullOrWhiteSpace(x.Workout.StartedLocalDate)?x.Plan:x.Workout.StartedLocalDate:
                x.Workout.FinishedLocalDate)==key && x.Workout.Status!="planned")
            .DistinctBy(x=>x.Workout.Id).ToArray();
        if(sessions.Length==0)return;
        _content.Children.Add(UI.Label(AppLocalization.Text("JournalSessions"),19,true));
        foreach(var entry in sessions)
        {
            var workout=entry.Workout;
            var recovery=workout.Kind=="recovery";
            var title=recovery?RecoveryRoutine.DisplayTitle(workout,_state.Preferences,data.ApplicationLanguage):
                WorkoutFocus.Display(workout);
            if(string.IsNullOrWhiteSpace(title))title=PresentationText.Known(workout.Title);
            var status=AppLocalization.Text(workout.Status switch{"completed"=>"Completed","partial"=>"Partial",
                "cancelled"=>"HomeCancelled","in_progress" when day==_state.Today=>"Resume",_=>"JournalUnfinished"});
            var xp=data.Completions.Where(c=>c.WorkoutId==workout.Id).Sum(c=>c.Xp);
            var passes=workout.Items.Count(i=>PassRewards.IsPaidSkip(data,i));
            var summary=recovery?RecoveryRoutine.DisplayDuration(workout.EstimatedSeconds):
                AppLocalization.Format("Minutes",workout.TargetMinutes);
            var details=new VerticalStackLayout{Spacing=5,IsVisible=false};
            foreach(var exercise in workout.Items)
            {
                var marker=exercise.Status switch{"completed"=>"✓ ","skipped"=>"− ",_=>"○ "};
                var name=_state.FindWorkoutExercise(exercise.ExerciseId)?.DisplayName??PresentationText.Known(exercise.Name);
                details.Children.Add(UI.Label(marker+name,13,color:UI.Muted));
            }
            var toggle=UI.Button(AppLocalization.Text("HomeViewExercises")+" ▾",false);
            toggle.Clicked+=(_,_)=>{details.IsVisible=!details.IsVisible;toggle.Text=AppLocalization.Text("HomeViewExercises")+(details.IsVisible?" ▴":" ▾");};
            var card=UI.Card(UI.Label(title,16,true),UI.Label(summary+" · "+status,13,color:UI.Muted),
                UI.Label(AppLocalization.Format("JournalSessionRewards",xp,passes),13),toggle,details);
            _content.Children.Add(card);
        }
    }

    private static string Duration(int seconds) =>
        seconds <= 0 ? AppLocalization.Text("SettingsUi066") : AppLocalization.Format("SettingsUi119", seconds/60,seconds%60);
}
