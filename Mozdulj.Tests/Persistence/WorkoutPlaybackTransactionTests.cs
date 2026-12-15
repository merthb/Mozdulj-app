using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class WorkoutPlaybackTransactionTests
{
    [Theory]
    [InlineData(WorkoutPlaybackPhases.Preparation)]
    [InlineData(WorkoutPlaybackPhases.Transition)]
    public async Task FailedPhaseSaveRestoresCursorAndCanRetry(string phase)
    {
        var item = new WorkoutItem
        {
            Measure = "time", TargetSeconds = 55,
            TimeTargets = [new() { Code = "left", Seconds = 30 }, new() { Code = "right", Seconds = 25 }],
            CurrentTimeTargetIndex = 1
        };
        var workout = new Workout
        {
            Status = WorkoutStatuses.InProgress, PlaybackPhase = phase,
            Items = phase == WorkoutPlaybackPhases.Transition ? [new(), item] : [item]
        };
        await Assert.ThrowsAsync<IOException>(() => WorkoutPlayback.AdvanceCountdownAsync(workout, () =>
        {
            Assert.Equal(WorkoutPlaybackPhases.Exercise, workout.PlaybackPhase);
            Assert.Equal(30, workout.RemainingSeconds);
            Assert.Equal(0, item.CurrentTimeTargetIndex);
            throw new IOException("injected");
        }));
        Assert.Equal(phase, workout.PlaybackPhase);
        Assert.Equal(0, workout.CurrentIndex);
        Assert.Equal(0, workout.RemainingSeconds);
        Assert.Equal(1, item.CurrentTimeTargetIndex);
        Assert.True(await WorkoutPlayback.AdvanceCountdownAsync(workout, () => Task.CompletedTask));
        Assert.Same(item, workout.Items[workout.CurrentIndex]);
        Assert.Equal(30, workout.RemainingSeconds);
    }

    [Fact]
    public async Task FailedDirectionalSaveRetainsPreviousInterval()
    {
        var item = new WorkoutItem
        {
            Measure = "time", TargetSeconds = 55,
            TimeTargets = [new() { Code = "left", Seconds = 30 }, new() { Code = "right", Seconds = 25 }],
            CurrentTimeTargetIndex = 0
        };
        var workout = new Workout { Status = WorkoutStatuses.InProgress, Items = [item] };
        await Assert.ThrowsAsync<IOException>(() => WorkoutPlayback.AdvanceCountdownAsync(workout, () =>
        {
            Assert.Equal(25, workout.RemainingSeconds);
            Assert.Equal(1, item.CurrentTimeTargetIndex);
            throw new IOException("injected");
        }));
        Assert.Equal(0, workout.RemainingSeconds);
        Assert.Equal(0, item.CurrentTimeTargetIndex);
        Assert.True(await WorkoutPlayback.AdvanceCountdownAsync(workout, () => Task.CompletedTask));
        Assert.Equal(25, workout.RemainingSeconds);
        Assert.Equal(1, item.CurrentTimeTargetIndex);
    }

    [Fact]
    public async Task FinalIntervalDoesNotPersistOrGrantCredit()
    {
        var workout = new Workout { Status = WorkoutStatuses.InProgress, Items = [new() { Measure = "time" }] };
        Assert.False(await WorkoutPlayback.AdvanceCountdownAsync(workout, () => throw new InvalidOperationException()));
        Assert.Equal(WorkoutItemStatuses.Pending, workout.Items[0].Status);
    }

    [Fact]
    public async Task FailedPassSaveRestoresSharedRewardAndPlaybackState()
    {
        var data = new LocalData();
        var item = new WorkoutItem { TransitionAfterSeconds = 7 };
        var workout = new Workout { Status = WorkoutStatuses.InProgress, RemainingSeconds = 12, Items = [item, new()] };
        await Assert.ThrowsAsync<IOException>(() => PassRewards.SpendAndSaveAsync(data,workout,item,_ =>
        {
            Assert.Equal(2L, PassRewards.Balance(data));
            data.RewardProgress.LifetimeXp = 100;
            data.Completions.Add(new CompletionRecord { ItemId = "unexpected" });
            workout.CurrentIndex = 1;
            throw new IOException("injected");
        }));
        Assert.Equal(3L, PassRewards.Balance(data));
        Assert.Equal(0L, (long)data.RewardProgress.LifetimeXp);
        Assert.Empty(data.Completions);
        Assert.Equal(0, workout.CurrentIndex);
        Assert.Equal(12, workout.RemainingSeconds);
        Assert.Equal(WorkoutPlaybackPhases.Exercise, workout.PlaybackPhase);
        Assert.Equal(WorkoutItemStatuses.Pending,item.Status);
        Assert.Same(item, workout.Items[0]);
    }

    [Fact]
    public async Task RejectedPassDoesNotInvokePersistence()
    {
        var data = new LocalData();
        var workout = new Workout { Items = [new()] };
        Assert.False(await PassRewards.SpendAndSaveAsync(data,workout,workout.Items[0],_ => throw new InvalidOperationException()));
        Assert.Equal(3L, PassRewards.Balance(data));
    }
}
