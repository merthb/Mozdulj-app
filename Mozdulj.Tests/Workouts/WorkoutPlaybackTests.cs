using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutPlaybackTests
{
    private static readonly DateOnly Day = new(2026, 12, 15);

    [Fact]
    public void StartStandardUsesPreparationAndPreservesExistingProgress()
    {
        var workout = new Workout { Items = [TimedItem()] };
        Assert.True(WorkoutPlayback.TryStart(workout, Day));
        Assert.Equal(WorkoutStatuses.InProgress, workout.Status);
        Assert.Equal("2026-12-15", workout.StartedLocalDate);
        Assert.Equal(WorkoutPlaybackPhases.Preparation, workout.PlaybackPhase);
        Assert.Equal(5, workout.RemainingSeconds);
        workout.RemainingSeconds = 2;
        Assert.False(WorkoutPlayback.TryStart(workout, Day.AddDays(1)));
        Assert.Equal("2026-12-15", workout.StartedLocalDate);
        Assert.Equal(2, workout.RemainingSeconds);
    }

    [Theory]
    [InlineData(false, RecoveryRoutine.TotalSeconds)]
    [InlineData(true, RecoveryRoutine.GuidedSeconds)]
    public void RecoveryStartsImmediatelyWithFullTimer(bool guided, int seconds)
    {
        var workout = RecoveryRoutine.Create(Day, guided);
        Assert.True(WorkoutPlayback.TryStart(workout, Day));
        Assert.Equal(WorkoutPlaybackPhases.Exercise, workout.PlaybackPhase);
        Assert.Equal(seconds, workout.RemainingSeconds);
        Assert.False(RecoveryRoutine.CanPause(workout));
    }

    [Fact]
    public void EmptyWorkoutCannotStart()
    {
        var workout = new Workout();
        Assert.False(WorkoutPlayback.TryStart(workout, Day));
        Assert.Equal(WorkoutStatuses.Planned, workout.Status);
        Assert.Empty(workout.StartedLocalDate);
    }

    [Theory]
    [InlineData(WorkoutStatuses.InProgress)]
    [InlineData(WorkoutStatuses.Completed)]
    [InlineData(WorkoutStatuses.Partial)]
    [InlineData(WorkoutStatuses.Cancelled)]
    public void NonPlannedWorkoutCannotRestart(string status)
    {
        var workout = new Workout { Status = status, Items = [TimedItem()], RemainingSeconds = 19 };
        Assert.False(WorkoutPlayback.TryStart(workout, Day));
        Assert.Equal(status, workout.Status);
        Assert.Equal(19, workout.RemainingSeconds);
    }

    [Fact]
    public void PreparationStartsFirstDirectionalIntervalOnlyWhenExpired()
    {
        var item = new WorkoutItem
        {
            Measure = "time", TargetSeconds = 55,
            TimeTargets = [new() { Code = "left", Seconds = 30 }, new() { Code = "right", Seconds = 25 }],
            CurrentTimeTargetIndex = 1
        };
        var workout = new Workout { Items = [item] };
        Assert.True(WorkoutPlayback.TryStart(workout, Day));
        Assert.False(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(1, item.CurrentTimeTargetIndex);
        workout.RemainingSeconds = 0;
        Assert.True(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(0, workout.CurrentIndex);
        Assert.Equal(WorkoutPlaybackPhases.Exercise, workout.PlaybackPhase);
        Assert.Equal(30, workout.RemainingSeconds);
        Assert.Equal(0, item.CurrentTimeTargetIndex);
        Assert.False(WorkoutPlayback.TryEnterExercise(workout));
    }

    [Fact]
    public void TransitionAdvancesExactlyOnceToRepetitionExercise()
    {
        var workout = new Workout
        {
            Status = WorkoutStatuses.InProgress,
            PlaybackPhase = WorkoutPlaybackPhases.Transition,
            Items = [TimedItem(), new() { Measure = "reps" }]
        };
        Assert.True(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(1, workout.CurrentIndex);
        Assert.Equal(WorkoutPlaybackPhases.Exercise, workout.PlaybackPhase);
        Assert.Equal(0, workout.RemainingSeconds);
        Assert.False(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(1, workout.CurrentIndex);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void InvalidOrFinalTransitionDoesNotMutateState(int index)
    {
        var workout = new Workout
        {
            Status = WorkoutStatuses.InProgress,
            PlaybackPhase = WorkoutPlaybackPhases.Transition,
            CurrentIndex = index,
            Items = [TimedItem()]
        };
        Assert.False(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(index, workout.CurrentIndex);
        Assert.Equal(WorkoutPlaybackPhases.Transition, workout.PlaybackPhase);
        Assert.Equal(0, workout.RemainingSeconds);
    }

    [Theory]
    [InlineData(WorkoutStatuses.Planned, WorkoutPlaybackPhases.Preparation)]
    [InlineData(WorkoutStatuses.Completed, WorkoutPlaybackPhases.Transition)]
    [InlineData(WorkoutStatuses.InProgress, WorkoutPlaybackPhases.Exercise)]
    [InlineData(WorkoutStatuses.InProgress, "unknown")]
    public void OtherStatesCannotEnterExercise(string status, string phase)
    {
        var workout = new Workout
        {
            Status = status, PlaybackPhase = phase, Items = [TimedItem(), TimedItem()]
        };
        Assert.False(WorkoutPlayback.TryEnterExercise(workout));
        Assert.Equal(0, workout.CurrentIndex);
        Assert.Equal(phase, workout.PlaybackPhase);
    }

    private static WorkoutItem TimedItem() => new() { Measure = "time", TargetSeconds = 30 };
}
