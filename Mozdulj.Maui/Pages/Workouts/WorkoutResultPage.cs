using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

/// <summary>
/// A valódi, teljes képernyős lezárás: modális képernyőként lefedi a TabbedPage-et,
/// nincsen DisplayAlert, és az egyetlen továbblépés visszavisz a Ma oldalra.
/// </summary>
public sealed class WorkoutResultPage : ContentPage
{
    private readonly Func<Task> _returnHome;
    private bool _navigating;

    public WorkoutResultPage(AppState state, Workout workout, Func<Task> returnHome, SessionRewardSnapshot? rewardStart=null,bool replay=false)
    {
        _returnHome = returnHome;
        UI.Setup(this, AppLocalization.Text("WorkoutUi184"));
        NavigationPage.SetHasNavigationBar(this, false);
        var today = state.Today;
        var date = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var finished = workout.CompletedCount;
        var skipped = workout.Items.Count(x => x.Status == "skipped");
        var total = workout.Items.Count;
        var earned = state.Data.Completions.Where(x => x.WorkoutId == workout.Id).Sum(x => x.Xp);
        var completedWorkoutsToday = state.Data.Plans
            .Where(x => x.Date == date)
            .SelectMany(x => x.Workouts)
            .Count(x => x.Status == "completed");
        var badge = Rewards.Monthly(state.Data, today.Year, today.Month);
        string reachedTier = badge.ReachedTier switch
        {
            3 => AppLocalization.Text("Advanced"), 2 => AppLocalization.Text("Intermediate"), 1 => AppLocalization.Text("Beginner"), _ => AppLocalization.Text("WorkoutUi185")
        };
        var isRecovery = workout.Kind == "recovery";
        var resultText = isRecovery
            ? finished == total ? AppLocalization.Text("WorkoutUi186") : AppLocalization.Text("WorkoutUi187")
            : workout.Status=="completed" ? AppLocalization.Text("WorkoutUi188") : AppLocalization.Text("WorkoutUi189");
        var content = UI.Stack();
        content.VerticalOptions = LayoutOptions.Center;
        content.Spacing = 14;
        var icon = UI.Label(isRecovery ? "🌿" : workout.Status=="completed" ? "🏆" : "🌿", 52);
        icon.HorizontalTextAlignment = TextAlignment.Center;
        content.Children.Add(icon);
        var title = UI.Label(resultText, 26, true);
        title.HorizontalTextAlignment = TextAlignment.Center;
        content.Children.Add(title);
        var subtitle = UI.Label((isRecovery ? RecoveryRoutine.DisplayTitle(workout,state.Preferences,state.Data.ApplicationLanguage)
            : string.IsNullOrEmpty(WorkoutFocus.Display(workout))?PresentationText.Known(workout.Title):WorkoutFocus.Display(workout)) + AppLocalization.Text("WorkoutUi190"), 14, color:UI.Muted);
        subtitle.HorizontalTextAlignment = TextAlignment.Center;
        content.Children.Add(subtitle);
        if(replay)
            content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("ReplayRelaxationDone"),19,true),
                UI.Label(AppLocalization.Text("ReplayRelaxationHint"),14)));
        else if (isRecovery)
            content.Children.Add(UI.Card(
                UI.Label(finished == total ? AppLocalization.Text("WorkoutUi191") : AppLocalization.Text("WorkoutUi192"), 19, true),
                UI.Label(finished == total ? AppLocalization.Text("WorkoutUi193")
                    : AppLocalization.Text("WorkoutUi194"), 14)));
        else content.Children.Add(UI.Card(
            UI.Label($"+{earned} XP", 30, true, UI.Purple),
            UI.Label(AppLocalization.Format("WorkoutUi255", finished, total) + (skipped > 0 ? AppLocalization.Format("WorkoutUi256", skipped) : ""), 17, true),
            new ProgressBar { Progress = total > 0 ? (double)finished / total : 0,
                ProgressColor = UI.Purple, BackgroundColor = UI.Lavender },
            UI.Label(AppLocalization.Format("WorkoutUi257", completedWorkoutsToday), 14, color:UI.Muted),
            UI.Label(AppLocalization.Format("PassBalance",PassRewards.Balance(state.Data)),14,true,UI.Purple)));
        var delta=rewardStart?.Since(state.Data);
        if(delta is not null && (delta.EarnedPasses>0 || delta.SpentPasses>0 || delta.Badges.Count>0 || delta.LevelsGained>0))
        {
            var rewards=new VerticalStackLayout{Spacing=8};
            rewards.Children.Add(UI.Label(AppLocalization.Text("SessionRewards"),19,true));
            if(delta.EarnedPasses>0)rewards.Children.Add(UI.Label(AppLocalization.Format("SessionPassEarned",delta.EarnedPasses),18,true,UI.Purple));
            if(delta.LevelsGained>0)rewards.Children.Add(UI.Label(AppLocalization.Format("SessionLevelReached",delta.Level),16,true));
            foreach(var award in delta.Badges)
                rewards.Children.Add(UI.Label(award.Icon+" "+ChallengePresentation.BadgeTitle(award)+" · "+
                    AppLocalization.Format("PassReward",PassRewards.BadgeReward(award.Id)),15));
            if(delta.SpentPasses>0)rewards.Children.Add(UI.Label(AppLocalization.Format("SessionPassSpent",delta.SpentPasses),13,color:UI.Muted));
            rewards.Children.Add(UI.Label(AppLocalization.Format("PassBalance",PassRewards.Balance(state.Data)),14,true));
            content.Children.Add(UI.Card(rewards));
        }
        var details=UI.Card(
            UI.Label(AppLocalization.Text("WorkoutUi196"), 19, true),
            UI.Label(AppLocalization.Format("WorkoutUi258", Rewards.CurrentStreak(state.Data, today)), 15),
            UI.Label(AppLocalization.Format("WorkoutUi259", Rewards.TotalXp(state.Data), Rewards.Level(state.Data)), 15),
            UI.Label(AppLocalization.Format("WorkoutUi260", Rewards.FreezeInventory(state.Data), Rewards.MaximumFreezeInventory, Rewards.NextFreezeXp(state.Data)), 14),
            UI.Label(AppLocalization.Format("WorkoutUi261", reachedTier, badge.ActiveDays), 15));
        details.IsVisible=false;
        var more=UI.SubtleAction(AppLocalization.Text("ShowProgressDetails"));
        more.Clicked+=(_,_)=>{details.IsVisible=!details.IsVisible;more.Text=AppLocalization.Text(details.IsVisible?"HideProgressDetails":"ShowProgressDetails");};
        if(!replay){content.Children.Add(more);content.Children.Add(details);}
        var button = UI.Button(AppLocalization.Text("WorkoutUi197"));
        button.Clicked += async (_, _) => await GoHomeAsync();
        var layout=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Star},
            new RowDefinition{Height=GridLength.Auto}}};
        layout.Add(new ScrollView{Content=content},0,0);
        var footer=new VerticalStackLayout{Padding=new Thickness(16,6,16,12),Children={button}};
        layout.Add(footer,0,1);
        Content=layout;
    }

    private async Task GoHomeAsync()
    {
        if (_navigating) return;
        _navigating = true;
        try { await _returnHome(); }
        catch { _navigating = false; throw; }
    }

    // Fizikai vissza gombbal se kerüljünk vissza a már lezárt lejátszóba.
    protected override bool OnBackButtonPressed()
    {
        _ = GoHomeAsync();
        return true;
    }
}
