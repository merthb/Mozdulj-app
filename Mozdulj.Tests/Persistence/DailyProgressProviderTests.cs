using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class DailyProgressProviderTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Fact]
    public async Task FailedNewMonthWriteCanBeRetried()
    {
        var data=new LocalData();
        var catalog=new ExerciseCatalog();
        await Assert.ThrowsAsync<IOException>(()=>DailyProgressProvider.GetMonthAsync(data,catalog,Day,
            ()=>throw new IOException("write")));
        Assert.Empty(data.MonthlyChallenges);
        int writes=0;
        var set=await DailyProgressProvider.GetMonthAsync(data,catalog,Day,()=>{writes++;return Task.CompletedTask;});
        Assert.Same(set,Assert.Single(data.MonthlyChallenges));
        Assert.Same(set,await DailyProgressProvider.GetMonthAsync(data,catalog,Day,()=>{writes++;return Task.CompletedTask;}));
        Assert.Equal(1,writes);
    }

    [Fact]
    public async Task FailedAwardWriteRestoresExistingAwardTier()
    {
        var goal=new MonthlyGoal{Id="goal",Kind=MonthlyChallengeKinds.ActiveDays,TierThresholds=[1,2,3]};
        var award=new MonthlyGoalAward{GoalId="goal",EarnedMonth="2026-12",HighestTier=1};
        var data=new LocalData{MonthlyChallenges=[new(){Year=2026,Month=12,Goals=[goal]}],
            MonthlyGoalAwards=[award],Plans=[Completed("2026-12-12"),Completed("2026-12-13"),Completed("2026-12-14")]};
        await Assert.ThrowsAsync<IOException>(()=>DailyProgressProvider.GetMonthAsync(data,new ExerciseCatalog(),Day,
            ()=>throw new IOException("write")));
        Assert.Same(award,Assert.Single(data.MonthlyGoalAwards));
        Assert.Equal(1,award.HighestTier);
        await DailyProgressProvider.GetMonthAsync(data,new ExerciseCatalog(),Day,()=>Task.CompletedTask);
        Assert.Equal(3,award.HighestTier);
    }

    [Fact]
    public async Task FailedProtectionWriteRestoresTokensAndAllowsRetry()
    {
        var data=new LocalData{Plans=[Completed("2026-12-13")],RewardProgress=new(){AvailableFreezes=2,LifetimeXp=1100}};
        var progress=data.RewardProgress;
        var dates=progress.ProtectedDates;
        await Assert.ThrowsAsync<IOException>(()=>DailyProgressProvider.ProtectMissedDaysAsync(data,Day,
            ()=>throw new IOException("write")));
        Assert.Same(progress,data.RewardProgress);
        Assert.Same(dates,progress.ProtectedDates);
        Assert.Empty(dates);
        Assert.Equal(2,progress.AvailableFreezes);
        int writes=0;
        Task Save(){writes++;return Task.CompletedTask;}
        Assert.Equal(1,await DailyProgressProvider.ProtectMissedDaysAsync(data,Day,Save));
        Assert.Equal("2026-12-14",Assert.Single(dates));
        Assert.Equal(1,progress.AvailableFreezes);
        Assert.Equal(0,await DailyProgressProvider.ProtectMissedDaysAsync(data,Day,Save));
        Assert.Equal(1,writes);
        Assert.Equal(1100L,progress.LifetimeXp);
    }

    private static DailyPlan Completed(string day)=>new(){Date=day,Workouts=[
        new(){Status=WorkoutStatuses.Completed,Items=[new(){Status=WorkoutItemStatuses.Completed}]}]};
}
