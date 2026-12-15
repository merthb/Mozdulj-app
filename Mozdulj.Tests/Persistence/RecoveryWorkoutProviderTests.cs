using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class RecoveryWorkoutProviderTests
{
    private static readonly DateOnly Day=new(2026,12,15);
    private static Task<Workout> Get(LocalData data,string source,Func<Task> save)=>
        RecoveryWorkoutProvider.GetAsync(data,new ExerciseCatalog(),Day,source,save);
    private static Task Fail()=>throw new IOException("injected write failure");

    [Fact]
    public async Task FailedNewPlanWriteLeavesNoUncommittedRecovery()
    {
        var data=new LocalData{ApplicationLanguage="hu"};
        await Assert.ThrowsAsync<IOException>(()=>Get(data,"built_in",Fail));
        Assert.Empty(data.Plans);
        var recovered=await Get(data,"built_in",()=>Task.CompletedTask);
        Assert.Same(recovered,Assert.Single(data.Plans).RecoveryWorkout);
        Assert.True(RecoveryRoutine.IsValid(recovered));
        Assert.Empty(data.Plans[0].Workouts);
    }

    [Fact]
    public async Task FailedLegacyMigrationPreservesOriginalSession()
    {
        var old=new Workout{Kind=WorkoutKinds.Recovery,Status=WorkoutStatuses.Completed,
            Items=Enumerable.Range(0,6).Select(i=>new WorkoutItem{ExerciseId="recovery:"+i}).ToList()};
        var data=WithRecovery(old);
        await Assert.ThrowsAsync<IOException>(()=>Get(data,"built_in",Fail));
        Assert.Same(old,data.Plans[0].RecoveryWorkout);
        var migrated=await Get(data,"built_in",()=>Task.CompletedTask);
        Assert.Equal(old.Id,migrated.Id);
        Assert.Equal(WorkoutStatuses.Completed,migrated.Status);
        Assert.True(RecoveryRoutine.IsValid(migrated));
    }

    [Fact]
    public async Task FailedAudioSwitchRestoresOriginalOfferAndAllowsRetry()
    {
        var old=RecoveryRoutine.Create(Day,false);
        var data=WithRecovery(old);
        await Assert.ThrowsAsync<IOException>(()=>Get(data,"built_in",Fail));
        Assert.Same(old,data.Plans[0].RecoveryWorkout);
        var guided=await Get(data,"built_in",()=>Task.CompletedTask);
        Assert.Equal(old.Id,guided.Id);
        Assert.True(RecoveryRoutine.IsGuided(guided));
        Assert.Equal(RecoveryRoutine.GuidedSeconds,guided.Items[0].TargetSeconds);
    }

    [Fact]
    public async Task FailedInterruptionSaveCannotResumeOldProgress()
    {
        var old=RecoveryRoutine.Create(Day,true);
        old.Status=WorkoutStatuses.InProgress;
        old.RemainingSeconds=100;
        old.ActiveSeconds=529;
        old.Items[0].ActiveSeconds=529;
        var data=WithRecovery(old);
        await Assert.ThrowsAsync<IOException>(()=>Get(data,"built_in",Fail));
        Assert.Same(old,data.Plans[0].RecoveryWorkout);
        Assert.Equal(WorkoutStatuses.Planned,old.Status);
        Assert.Equal(RecoveryRoutine.GuidedSeconds,old.RemainingSeconds);
        Assert.Equal(0,old.ActiveSeconds);
        Assert.Equal(0,old.Items[0].ActiveSeconds);
    }

    [Fact]
    public async Task CompletedRecoveryIsNotReplacedByAudioSelection()
    {
        var old=RecoveryRoutine.Create(Day,false);
        old.Status=WorkoutStatuses.Completed;
        old.Items[0].Status=WorkoutItemStatuses.Completed;
        var data=WithRecovery(old);
        Assert.Same(old,await Get(data,"built_in",Fail));
        Assert.False(RecoveryRoutine.IsGuided(old));
    }

    private static LocalData WithRecovery(Workout workout)=>new()
    {
        ApplicationLanguage="hu",Plans=[new(){Date="2026-12-15",RecoveryWorkout=workout}]
    };
}
