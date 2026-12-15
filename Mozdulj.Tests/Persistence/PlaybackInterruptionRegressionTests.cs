using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class PlaybackInterruptionRegressionTests
{
    [Theory]
    [InlineData(WorkoutPlaybackPhases.Exercise)]
    [InlineData(WorkoutPlaybackPhases.Transition)]
    public async Task ExpiredCountdownRetryDoesNotAddActiveTime(string phase)
    {
        var workout=new Workout{Status=WorkoutStatuses.InProgress,PlaybackPhase=phase,
            RemainingSeconds=0,ActiveSeconds=18,Items=[new(){Measure="time",ActiveSeconds=10},new(){Measure="time",TargetSeconds=30}]};
        for(var i=0;i<3;i++)
        {
            Assert.Equal(PlaybackTickKind.Countdown,WorkoutPlayback.Tick(workout,0));
            Assert.Equal(18,workout.ActiveSeconds);
            Assert.Equal(10,workout.Items[0].ActiveSeconds);
        }
        await Task.CompletedTask;
    }

    [Fact]
    public void RepetitionsStillCountAtZero()
    {
        var workout=new Workout{Status=WorkoutStatuses.InProgress,Items=[new(){Measure="reps"}]};
        Assert.Equal(PlaybackTickKind.Repetitions,WorkoutPlayback.Tick(workout,0));
        Assert.Equal(1,workout.ActiveSeconds);
        Assert.Equal(1,workout.Items[0].ActiveSeconds);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RestartWaitsForCompletionAndPreservesOnlyCommittedResult(bool success)
    {
        var workout=RecoveryRoutine.Create(new DateOnly(2026,12,15));
        WorkoutPlayback.TryStart(workout,new DateOnly(2026,12,15));
        workout.RemainingSeconds=0;
        var gate=new StateMutationGate();
        var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var data=new LocalData();
        var completion=gate.RunAsync(()=>WorkoutProgressTransaction.RunAsync(data,workout,workout.Items[0],async ()=>{
            workout.Status=WorkoutStatuses.Completed;
            workout.Items[0].Status=WorkoutItemStatuses.Completed;
            entered.SetResult();
            await release.Task;
            if(!success)throw new IOException("injected");
        }));
        await entered.Task;
        var writes=0;
        var restart=gate.RunAsync(()=>RecoveryRoutine.RestartAndSaveAsync(workout,()=>{writes++;return Task.CompletedTask;}));
        Assert.False(restart.IsCompleted);
        release.SetResult();
        if(success)await completion;
        else await Assert.ThrowsAsync<IOException>(()=>completion);
        await restart;
        Assert.Equal(success?WorkoutStatuses.Completed:WorkoutStatuses.Planned,workout.Status);
        Assert.Equal(success?0:RecoveryRoutine.TotalSeconds,workout.RemainingSeconds);
        Assert.Equal(success?0:1,writes);
    }

    [Fact]
    public async Task FailedRestartWriteDoesNotRestoreInterruptedProgress()
    {
        var day=new DateOnly(2026,12,15);
        var workout=RecoveryRoutine.Create(day,true);
        WorkoutPlayback.TryStart(workout,day);
        workout.RemainingSeconds=20;
        await Assert.ThrowsAsync<IOException>(()=>RecoveryRoutine.RestartAndSaveAsync(workout,()=>throw new IOException()));
        Assert.Equal(WorkoutStatuses.Planned,workout.Status);
        Assert.Equal(RecoveryRoutine.GuidedSeconds,workout.RemainingSeconds);
        await RecoveryRoutine.RestartAndSaveAsync(workout,()=>Task.CompletedTask);
    }
}
