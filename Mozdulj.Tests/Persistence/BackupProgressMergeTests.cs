using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class BackupProgressMergeTests
{
    [Fact]
    public void MissingHistoryIsDetachedFromLiveProfile()
    {
        var current=new LocalData
        {
            Completions=[new(){ItemId="done",Regions=["váll"]}],
            WeeklyGoalAwards=[new(){WeekMonday="2026-12-07",TargetDays=3}],
            MonthlyGoalAwards=[new(){GoalId="goal",EarnedMonth="2026-12",HighestTier=2}],
            MonthlyChallenges=[new(){Year=2026,Month=12}],
            Plans=[new(){Date="2026-12-14",Workouts=[new(){Items=[new()]}]}]
        };
        var restored=new LocalData{Preferences=current.Preferences};
        BackupProgressMerge.Apply(restored,current,false);
        Assert.NotSame(current.Completions[0],restored.Completions[0]);
        Assert.NotSame(current.WeeklyGoalAwards[0],restored.WeeklyGoalAwards[0]);
        Assert.NotSame(current.MonthlyGoalAwards[0],restored.MonthlyGoalAwards[0]);
        Assert.NotSame(current.MonthlyChallenges[0],restored.MonthlyChallenges[0]);
        Assert.NotSame(current.Plans[0],restored.Plans[0]);
        Assert.NotSame(current.Plans[0].Workouts[0].Items[0],restored.Plans[0].Workouts[0].Items[0]);
        restored.Completions[0].Regions.Clear();
        restored.Plans[0].Workouts[0].Items[0].Status=WorkoutItemStatuses.Completed;
        Assert.Single(current.Completions[0].Regions);
        Assert.Equal(WorkoutItemStatuses.Pending,current.Plans[0].Workouts[0].Items[0].Status);
    }

    [Fact]
    public void RepeatedMergeDoesNotDuplicateHistoryOrRefundPasses()
    {
        var current=new LocalData
        {
            Completions=[new(){ItemId="done"}],
            RewardProgress=new(){LifetimeXp=1750,PassSpentItemIds=["paid"],ProcessedFreezeMilestones=3,AvailableFreezes=1},
            WeeklyGoalAwards=[new(){WeekMonday="2026-12-07",TargetDays=3}]
        };
        var restored=new LocalData{Preferences=current.Preferences,
            RewardProgress=new(){LifetimeXp=750,AvailableFreezes=2}};
        BackupProgressMerge.Apply(restored,current,false);
        var balance=PassRewards.Balance(restored);
        BackupProgressMerge.Apply(restored,current,false);
        Assert.Equal(1750L,restored.RewardProgress.LifetimeXp);
        Assert.Equal(3,restored.RewardProgress.ProcessedFreezeMilestones);
        Assert.Equal(1,restored.RewardProgress.AvailableFreezes);
        Assert.Single(restored.RewardProgress.PassSpentItemIds!);
        Assert.Single(restored.Completions);
        Assert.Single(restored.WeeklyGoalAwards);
        Assert.Equal(balance,PassRewards.Balance(restored));
    }

    [Fact]
    public void SameDayCompletedSlotCannotBecomePlayableAgain()
    {
        var current=new LocalData{Plans=[new(){Date="2026-12-14",Workouts=[
            new(){Slot=1,Status=WorkoutStatuses.Completed,Items=[new(){Status=WorkoutItemStatuses.Completed}]}]}]};
        var restored=new LocalData{Preferences=current.Preferences,Plans=[new(){Date="2026-12-14",
            Workouts=[new(){Slot=1,Status=WorkoutStatuses.Planned}]}]};
        BackupProgressMerge.Apply(restored,current,false);
        var workout=Assert.Single(Assert.Single(restored.Plans).Workouts);
        Assert.Equal(WorkoutStatuses.Completed,workout.Status);
        Assert.NotSame(current.Plans[0].Workouts[0],workout);
    }

    [Fact]
    public void MonthlyAwardsRetainHighestTierWithoutDuplicateCredits()
    {
        var current=new LocalData{MonthlyGoalAwards=[new(){GoalId="goal:region:neck",EarnedMonth="2026-12",HighestTier=3}]};
        var restored=new LocalData{Preferences=current.Preferences,MonthlyGoalAwards=[
            new(){GoalId="goal:region:neck",EarnedMonth="2026-12",HighestTier=1}]};
        BackupProgressMerge.Apply(restored,current,false);
        var balance=PassRewards.Balance(restored);
        BackupProgressMerge.Apply(restored,current,false);
        Assert.Equal(3,Assert.Single(restored.MonthlyGoalAwards).HighestTier);
        Assert.Equal(balance,PassRewards.Balance(restored));
    }

    [Fact]
    public void NormalRestoreRejectsOtherProfileBeforeMerging()
    {
        var current=new LocalData();
        current.Preferences.UserId="current";
        current.Completions.Add(new(){ItemId="done"});
        var restored=new LocalData();
        restored.Preferences.UserId="other";
        Assert.Throws<InvalidDataException>(()=>BackupProgressMerge.Apply(restored,current,false));
        Assert.Empty(restored.Completions);
    }
}
