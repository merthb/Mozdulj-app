using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

public sealed class ChallengesPage : ContentPage
{
    private readonly AppState _state;
    private readonly VerticalStackLayout _content = UI.Stack();
    public ChallengesPage(AppState state)
    {
        _state = state;
        UI.Setup(this,AppLocalization.Text("SettingsUi045"));
        Content = new ScrollView { Content=_content };
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            var month=await _state.GetMonthlyChallengesAsync();
            Draw(month);
        }
        catch(Exception e)
        {
            _content.Children.Clear();
            _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi046"),18,true));
            _content.Children.Add(UI.Label(e.Message));
        }
    }
    private void Draw(MonthlyChallengeSet current)
    {
        _content.Children.Clear();
        var today=WorkoutDay.Today;
        var data=_state.Data;
        var xp=Rewards.TotalXp(data);
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi047"),25,true));
        var passDetails=UI.Button(AppLocalization.Text("PassDetailsAction"),false);
        passDetails.Clicked+=async (_,_)=>{
            var counts=PassRewards.GetBreakdown(data);
            var page=new ContentPage();
            UI.Setup(page,AppLocalization.Text("PassDetailsAction"));
            var body=UI.Stack();
            body.Children.Add(UI.Label(AppLocalization.Format("PassBalance",counts.Balance),25,true,UI.Purple));
            body.Children.Add(UI.Label(AppLocalization.Text("PassLifetimeHint"),13,color:UI.Muted));
            foreach(var entry in new[]{("PassSourceStarter",counts.Starter),("PassSourceLevels",counts.Levels),
                ("PassSourceBadges",counts.Badges),("PassSourceWeekly",counts.Weekly),("PassSourceMonthly",counts.Monthly)})
                body.Children.Add(UI.Card(UI.Label(AppLocalization.Text(entry.Item1),15,true),
                    UI.Label("+"+entry.Item2.ToString("N0"),18,true,UI.Purple)));
            body.Children.Add(UI.Card(UI.Label(AppLocalization.Text("PassSourceSpent"),15,true),
                UI.Label("−"+counts.Spent.ToString("N0"),18,true)));
            var paid=(data.RewardProgress?.PassSpentItemIds??[]).ToHashSet();
            var known=data.Plans.SelectMany(plan=>plan.Workouts.SelectMany(w=>w.Items
                .Where(i=>paid.Contains(i.Id)).Select(i=>(plan.Date,Item:i))))
                .DistinctBy(x=>x.Item.Id).OrderByDescending(x=>x.Date).Take(20).ToArray();
            if(known.Length>0)
            {
                body.Children.Add(UI.Label(AppLocalization.Text("PassKnownSkips"),18,true));
                foreach(var entry in known)
                    body.Children.Add(UI.Card(UI.Label(PresentationText.Known(entry.Item.Name),15,true),
                        UI.Label(entry.Date+" · −1 Pass",13,color:UI.Muted)));
            }
            page.Content=new ScrollView{Content=body};
            await Navigation.PushAsync(page);
        };
        _content.Children.Add(UI.Card(UI.Label(AppLocalization.Format("PassBalance",PassRewards.Balance(data)),20,true,UI.Purple),
            UI.Label(AppLocalization.Text("PassRewardInfo"),13,color:UI.Muted),passDetails));
        var weekly=WeeklyGoalTracker.Evaluate(data,today);
        if(weekly.Enabled)_content.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("SettingsUi109", weekly.ActiveDays, weekly.TargetDays),18,true),
            new ProgressBar{Progress=Math.Clamp(weekly.ActiveDays/(double)weekly.TargetDays,0,1),ProgressColor=UI.Teal},
            UI.Label(weekly.Message+" · "+AppLocalization.Format("PassReward",PassRewards.PerWeeklyGoal),13,color:UI.Muted)));
        _content.Children.Add(UI.Label($"{ChallengePresentation.Month(current.Month)} · {current.Year}",20,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi050"),13,color:UI.Muted));
        string[] tierLabels = [AppLocalization.Text("SettingsUi051"), AppLocalization.Text("SettingsUi052"), AppLocalization.Text("SettingsUi053")];
        foreach(var progress in MonthlyChallengePlanner.Evaluate(data,_state.Catalog,current))
        {
            var goal=progress.Goal;
            var card=new VerticalStackLayout {Spacing=8};
            card.Children.Add(UI.Label($"{goal.Icon} {ChallengePresentation.GoalTitle(goal)}",18,true));
            card.Children.Add(UI.Label($"{progress.Current} / {goal.Target} {ChallengePresentation.GoalUnit(goal)}",14,color:UI.Muted));
            var meter=new GraphicsView{HeightRequest=24,Drawable=new ChallengeMilestoneBar(
                goal.Target,progress.Current,goal.TierThresholds,progress.EarnedTier)};
            SemanticProperties.SetDescription(meter,$"{progress.Current} / {goal.Target}");
            card.Children.Add(meter);
            for(int i=0;i<goal.TierThresholds.Count;i++)
            {
                var hit=progress.EarnedTier>=i+1;
                card.Children.Add(UI.Label($"{(hit?"✓ ":"")}{tierLabels[i]} · {goal.TierThresholds[i]} {ChallengePresentation.GoalUnit(goal)} · {AppLocalization.Format("PassReward",PassRewards.MonthlyTierReward(i+1))}",13,hit,hit?UI.Teal:UI.Muted));
            }
            var nextIndex=progress.EarnedTier;
            if(nextIndex<goal.TierThresholds.Count)
            {
                var remaining=Math.Max(0,goal.TierThresholds[nextIndex]-progress.Current);
                card.Children.Add(UI.Label(AppLocalization.Format("NextChallengeReward",remaining,ChallengePresentation.GoalUnit(goal),
                    PassRewards.MonthlyTierReward(nextIndex+1)),13,true,UI.Purple));
            }
            else card.Children.Add(UI.Label(AppLocalization.Text("ChallengeAllTiers"),13,true,UI.Teal));
            _content.Children.Add(UI.Card(card));
        }
        var closeBadges=Rewards.AchievementProgresses(data,today).Where(x=>!x.Earned&&x.Current>0)
            .OrderByDescending(x=>x.Current/(double)x.Target).Take(2).ToArray();
        if(closeBadges.Length>0)
        {
            _content.Children.Add(UI.Label(AppLocalization.Text("NearlyThereBadges"),18,true));
            foreach(var entry in closeBadges)
                _content.Children.Add(UI.Card(UI.Label(entry.Badge.Icon+" "+ChallengePresentation.BadgeTitle(entry.Badge),15,true),
                    UI.Label(AppLocalization.Format("BadgeProgress",entry.Current,entry.Target)+" · "+
                        AppLocalization.Format("PassReward",PassRewards.BadgeReward(entry.Badge.Id)),13,color:UI.Muted),
                    new ProgressBar{Progress=entry.Current/(double)entry.Target,ProgressColor=UI.Purple}));
        }
        var badges=UI.Button(AppLocalization.Format("OpenBadgeCollection",
            Rewards.Achievements.Count(a=>data.UnlockedBadgeIds.Contains(a.Id)),Rewards.Achievements.Count()),false);
        badges.Clicked+=async (_,_)=>{
            var page=new ContentPage();
            UI.Setup(page,AppLocalization.Text("SettingsUi054"));
            var body=UI.Stack();
            var progress=Rewards.AchievementProgresses(data,today);
            body.Children.Add(UI.Label(AppLocalization.Format("OpenBadgeCollection",
                progress.Count(x=>x.Earned),progress.Count),22,true));
            body.Children.Add(UI.Label(AppLocalization.Text("BadgeCollectionHint"),13,color:UI.Muted));
            foreach(var group in new[]{"Movement","Consistency","Variety","Recovery"})
            {
                var entries=progress.Where(x=>x.Group==group).OrderByDescending(x=>x.Earned).ToArray();
                body.Children.Add(UI.Label(AppLocalization.Text("BadgeGroup"+group),18,true));
                var grid=new Grid{ColumnSpacing=8,RowSpacing=8,ColumnDefinitions={
                    new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}}};
                for(int i=0;i<entries.Length;i++)
                {
                    if(i%2==0)grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
                    var entry=entries[i];
                    var badge=entry.Badge;
                    var status=entry.Earned?AppLocalization.Text("SettingsUi055"):
                        AppLocalization.Format("BadgeProgress",entry.Current,entry.Target);
                    var button=UI.Button((entry.Earned?badge.Icon:"🔒")+"\n"+ChallengePresentation.BadgeTitle(badge),false);
                    button.FontSize=14;button.MinimumHeightRequest=76;button.Padding=new Thickness(5,8);
                    SemanticProperties.SetDescription(button,ChallengePresentation.BadgeTitle(badge)+" · "+status);
                    button.Clicked+=async (_,_)=>await page.DisplayAlertAsync(badge.Icon+" "+ChallengePresentation.BadgeTitle(badge),
                        ChallengePresentation.BadgeDescription(badge)+"\n\n"+status+"\n"+
                        AppLocalization.Format("PassReward",PassRewards.BadgeReward(badge.Id)),AppLocalization.Text("OK"));
                    var bodyCard=UI.Card(button,UI.Label(status,12,true,entry.Earned?UI.Teal:UI.Muted));
                    bodyCard.Padding=new Thickness(6);
                    if(!entry.Earned && bodyCard.Content is VerticalStackLayout stack)
                        stack.Children.Add(new ProgressBar{Progress=entry.Current/(double)entry.Target,ProgressColor=UI.Purple});
                    grid.Add(bodyCard,i%2,i/2);
                }
                body.Children.Add(grid);
            }
            page.Content=new ScrollView{Content=body};
            await Navigation.PushAsync(page);
        };
        _content.Children.Add(badges);
        var details=new VerticalStackLayout{Spacing=8,IsVisible=false};
        details.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("SettingsUi104", Rewards.CurrentStreak(data,today)),25,true,UI.Purple),
            UI.Label(AppLocalization.Format("SettingsUi105", Rewards.FreezeInventory(data), Rewards.MaximumFreezeInventory),17,true),
            UI.Label(AppLocalization.Text("SettingsUi048"),12,color:UI.Muted)));
        details.Children.Add(UI.Card(
            UI.Label(AppLocalization.Format("SettingsUi106", xp, Rewards.Level(data)),21,true),
            new ProgressBar { Progress=Rewards.LevelFraction(data), ProgressColor=UI.Purple },
            UI.Label(AppLocalization.Format("SettingsUi107", Rewards.NextLevelXp(data), Rewards.NextLevelXp(data)-xp)+" · "+AppLocalization.Format("PassReward",PassRewards.PerLevel),13,color:UI.Muted),
            new ProgressBar { Progress=Rewards.FreezeFraction(data), ProgressColor=UI.Teal },
            UI.Label(AppLocalization.Format("SettingsUi108", Rewards.NextFreezeXp(data)),13,color:UI.Muted),
            UI.Label(AppLocalization.Text("SettingsUi049"),12,color:UI.Muted)));

        var toggle=UI.Button(AppLocalization.Text("ShowProgressDetails"),false);
        toggle.Clicked+=(_,_)=>{details.IsVisible=!details.IsVisible;toggle.Text=AppLocalization.Text(details.IsVisible?"HideProgressDetails":"ShowProgressDetails");};
        _content.Children.Add(toggle);_content.Children.Add(details);
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi057"),18,true));
        foreach(var previous in data.MonthlyChallenges.Where(x=>x.Year<current.Year ||
            (x.Year==current.Year && x.Month<current.Month)).OrderByDescending(x=>x.Year).ThenByDescending(x=>x.Month).Take(6))
        {
            var results=MonthlyChallengePlanner.Evaluate(data,_state.Catalog,previous);
            var label=string.Join(" · ",results.Select(x=>$"{x.Goal.Icon} {x.EarnedTier}/3"));
            _content.Children.Add(UI.Label($"{previous.Year}.{previous.Month:D2}: {label}",14));
        }
        // Older v0.9 months had the original 4/8/15 active-day badges, not new
        // saved challenge sets. Continue showing their historical outcomes.
        for(int i=1;i<=6;i++)
        {
            var date=today.AddMonths(-i);
            if(data.MonthlyChallenges.Any(x=>x.Year==date.Year && x.Month==date.Month)) continue;
            var legacy=Rewards.Monthly(data,date.Year,date.Month);
            if(legacy.ActiveDays==0) continue;
            _content.Children.Add(UI.Label(AppLocalization.Format("SettingsUi110", date.Year,date.Month,legacy.ActiveDays,legacy.ReachedTier),13,color:UI.Muted));
        }
        _content.Children.Add(UI.Label(AppLocalization.Text("SettingsUi058"),12,color:UI.Muted));
    }
}
