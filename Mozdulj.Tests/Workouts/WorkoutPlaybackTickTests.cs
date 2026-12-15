using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutPlaybackTickTests
{
    [Theory]
    [InlineData(WorkoutPlaybackPhases.Preparation, "time", 0, 0, 4, PlaybackTickKind.Countdown)]
    [InlineData(WorkoutPlaybackPhases.Transition, "time", 1, 0, 4, PlaybackTickKind.Countdown)]
    [InlineData(WorkoutPlaybackPhases.Exercise, "time", 1, 1, 4, PlaybackTickKind.Countdown)]
    [InlineData(WorkoutPlaybackPhases.Exercise, "reps", 1, 1, 5, PlaybackTickKind.Repetitions)]
    public void TickAccountsForEachPhase(string phase, string measure, int active, int itemActive, int remaining, PlaybackTickKind kind)
    {
        var workout = Create(phase, measure);
        Assert.Equal(kind, WorkoutPlayback.Tick(workout, 0));
        Assert.Equal(active, workout.ActiveSeconds);
        Assert.Equal(itemActive, workout.Items[0].ActiveSeconds);
        Assert.Equal(remaining, workout.RemainingSeconds);
        Assert.Equal(phase, workout.PlaybackPhase);
    }

    [Theory]
    [InlineData(0, 600)]
    [InlineData(17, 583)]
    [InlineData(600, 0)]
    [InlineData(650, 0)]
    public void RecoveryCountdownUsesElapsedClock(int elapsed, int remaining)
    {
        var workout = RecoveryRoutine.Create(new DateOnly(2026, 12, 15));
        Assert.True(WorkoutPlayback.TryStart(workout, new DateOnly(2026, 12, 15)));
        Assert.Equal(PlaybackTickKind.Countdown, WorkoutPlayback.Tick(workout, 0, elapsed));
        Assert.Equal(remaining, workout.RemainingSeconds);
    }

    [Fact]
    public void GuidedRecoveryUsesItsOwnDuration()
    {
        var day = new DateOnly(2026, 12, 15);
        var workout = RecoveryRoutine.Create(day, true);
        Assert.True(WorkoutPlayback.TryStart(workout, day));
        WorkoutPlayback.Tick(workout, 0, 600);
        Assert.Equal(RecoveryRoutine.GuidedSeconds - 600, workout.RemainingSeconds);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void InvalidIndexLeavesStateUntouched(int index)
    {
        var workout = Create(WorkoutPlaybackPhases.Exercise, "time");
        Assert.Equal(PlaybackTickKind.Ignored, WorkoutPlayback.Tick(workout, index));
        Assert.Equal(0, workout.ActiveSeconds);
        Assert.Equal(0, workout.Items[0].ActiveSeconds);
        Assert.Equal(5, workout.RemainingSeconds);
    }

    [Theory]
    [InlineData(WorkoutStatuses.Planned, WorkoutPlaybackPhases.Preparation)]
    [InlineData(WorkoutStatuses.Completed, WorkoutPlaybackPhases.Exercise)]
    [InlineData(WorkoutStatuses.InProgress, "unknown")]
    public void InactiveOrUnknownPhaseDoesNotAccumulateTime(string status, string phase)
    {
        var workout = Create(phase, "time");
        workout.Status = status;
        Assert.Equal(PlaybackTickKind.Ignored, WorkoutPlayback.Tick(workout, 0));
        Assert.Equal(0, workout.ActiveSeconds);
        Assert.Equal(5, workout.RemainingSeconds);
    }

    [Fact]
    public void CountdownStopsAtZeroWithoutAutomaticallyCompletingItem()
    {
        var workout = Create(WorkoutPlaybackPhases.Exercise, "time");
        workout.RemainingSeconds = 1;
        WorkoutPlayback.Tick(workout, 0);
        Assert.Equal(0, workout.RemainingSeconds);
        Assert.Equal(WorkoutItemStatuses.Pending, workout.Items[0].Status);
        Assert.Equal(WorkoutStatuses.InProgress, workout.Status);
    }

    private static Workout Create(string phase, string measure) => new()
    {
        Status = WorkoutStatuses.InProgress, PlaybackPhase = phase, RemainingSeconds = 5,
        Items = [new() { Measure = measure, TargetSeconds = 30 }]
    };
}
