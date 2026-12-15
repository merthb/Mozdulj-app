using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class ProfileChangeTransactionTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailureRestoresProfileAndWorkoutReferences(bool failDuringChange)
    {
        var started=new Workout{Status=WorkoutStatuses.InProgress,Items=[new()]};
        var planned=new Workout{Slot=1};
        var plan=new DailyPlan{Date="2026-12-15",Workouts=[started,planned]};
        var award=new MonthlyGoalAward{GoalId="goal",HighestTier=1};
        var challenge=new MonthlyChallengeSet{Year=2026,Month=12};
        var data=new LocalData{Plans=[plan],MonthlyGoalAwards=[award],MonthlyChallenges=[challenge],
            DeferredTodayDate="2026-12-15",DeferredTodayPreferences=new()};
        var prefs=data.Preferences;
        var deferred=data.DeferredTodayPreferences;
        var workouts=plan.Workouts;
        await Assert.ThrowsAsync<IOException>(()=>ProfileChangeTransaction.RunAsync(data,Day,()=>{
            data.Preferences=new();
            data.DeferredTodayDate="";
            data.DeferredTodayPreferences=null;
            plan.Workouts[1]=new();
            data.MonthlyChallenges.Clear();
            data.MonthlyChallenges.Add(new());
            award.HighestTier=3;
            data.MonthlyGoalAwards.Add(new());
            if(failDuringChange)throw new IOException("change");
            return 1;
        },_=>throw new IOException("write")));
        Assert.Same(prefs,data.Preferences);
        Assert.Same(deferred,data.DeferredTodayPreferences);
        Assert.Equal("2026-12-15",data.DeferredTodayDate);
        Assert.Same(plan,Assert.Single(data.Plans));
        Assert.Same(workouts,plan.Workouts);
        Assert.Same(started,workouts[0]);
        Assert.Same(planned,workouts[1]);
        Assert.Same(challenge,Assert.Single(data.MonthlyChallenges));
        Assert.Same(award,Assert.Single(data.MonthlyGoalAwards));
        Assert.Equal(1,award.HighestTier);
    }

    [Fact]
    public async Task SuccessKeepsChangesAndReturnsResult()
    {
        var data=new LocalData();
        var chosen=new UserPreferences{WorkoutMinutes=20};
        int writes=0;
        var result=await ProfileChangeTransaction.RunAsync(data,Day,()=>{
            data.Preferences=chosen;
            return 3;
        },count=>{Assert.Equal(3,count);writes++;return Task.CompletedTask;});
        Assert.Equal(3,result);
        Assert.Equal(1,writes);
        Assert.Same(chosen,data.Preferences);
    }

    [Fact]
    public void ProfileUpdateDoesNotMutateCallerOrChangeUserIdentity()
    {
        var data=new LocalData();
        data.Preferences.UserId="original";
        var chosen=new UserPreferences{UserId="external",WorkoutMinutes=20};
        ProfileUpdate.Apply(data,new ExerciseCatalog(),chosen,false,false,Day,new PlanGenerator());
        Assert.Equal("external",chosen.UserId);
        Assert.Equal("original",data.Preferences.UserId);
        Assert.Equal(20,data.Preferences.WorkoutMinutes);
        Assert.Equal(10,data.DeferredTodayPreferences!.WorkoutMinutes);
        Assert.NotSame(chosen,data.Preferences);
        chosen.FocusRegions.Clear();
        Assert.NotEmpty(data.Preferences.FocusRegions);
    }
}
