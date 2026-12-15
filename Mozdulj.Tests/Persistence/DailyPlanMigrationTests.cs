using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class DailyPlanMigrationTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Fact]
    public async Task FailedRepairPreservesOriginalListAndStartedSession()
    {
        var old=new Workout{Slot=1,TargetMinutes=10};
        var started=new Workout{Slot=2,Status=WorkoutStatuses.InProgress,Items=[new()]};
        var recovery=RecoveryRoutine.Create(Day);
        var plan=new DailyPlan{Date="2026-12-15",Workouts=[old,started],RecoveryWorkout=recovery};
        var data=new LocalData{Plans=[plan]};
        var original=plan.Workouts;
        var catalog=Catalog();
        await Assert.ThrowsAsync<IOException>(()=>DailyPlanProvider.GetAsync(data,catalog,Day,new PlanGenerator(),
            ()=>throw new IOException("injected")));
        Assert.Same(original,plan.Workouts);
        Assert.Same(old,original[0]);
        Assert.Same(started,original[1]);
        Assert.Same(recovery,plan.RecoveryWorkout);
        var repaired=await DailyPlanProvider.GetAsync(data,catalog,Day,new PlanGenerator(),()=>Task.CompletedTask);
        Assert.Same(plan,repaired);
        Assert.NotSame(old,plan.Workouts[0]);
        Assert.Same(started,plan.Workouts[1]);
        Assert.Same(recovery,plan.RecoveryWorkout);
    }

    [Fact]
    public async Task InvalidLegacySlotCannotPartiallyRepairEarlierOffer()
    {
        var first=new Workout{Slot=1};
        var invalid=new Workout{Slot=99};
        var plan=new DailyPlan{Date="2026-12-15",Workouts=[first,invalid]};
        var data=new LocalData{Plans=[plan]};
        var original=plan.Workouts;
        await Assert.ThrowsAsync<InvalidDataException>(()=>DailyPlanProvider.GetAsync(data,Catalog(),Day,new PlanGenerator(),
            ()=>throw new InvalidOperationException("Unexpected save")));
        Assert.Same(original,plan.Workouts);
        Assert.Same(first,plan.Workouts[0]);
        Assert.Same(invalid,plan.Workouts[1]);
    }

    [Fact]
    public async Task FailedOfferCreationKeepsRecoveryOnlyPlan()
    {
        var recovery=RecoveryRoutine.Create(Day);
        var plan=new DailyPlan{Date="2026-12-15",RecoveryWorkout=recovery};
        var data=new LocalData{Plans=[plan]};
        var original=plan.Workouts;
        await Assert.ThrowsAsync<IOException>(()=>DailyPlanProvider.GetAsync(data,Catalog(),Day,new PlanGenerator(),
            ()=>throw new IOException("injected")));
        Assert.Same(original,plan.Workouts);
        Assert.Empty(original);
        Assert.Same(recovery,plan.RecoveryWorkout);
    }

    private static ExerciseCatalog Catalog()
    {
        var catalog=new ExerciseCatalog();
        void Add(string phase,int count,int seconds)
        {
            for(var i=0;i<count;i++)catalog.Exercises.Add(new Exercise
            {
                Id="comb-"+phase+"-"+i,Name="comb",Phase=phase,Regions=["comb"],
                Category="mobilizálás",Measure="time",TargetSeconds=seconds,EstimatedSeconds=seconds,
                ReviewStatus="reviewed"
            });
        }
        Add("warmup",4,60);Add("main",10,70);Add("cooldown",4,60);
        return catalog;
    }
}
