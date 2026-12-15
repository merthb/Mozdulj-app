using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutPlaybackLifecycleTests
{
    private static readonly DateOnly Day = new(2026, 12, 31);
    private static readonly DateOnly NextDay = Day.AddDays(1);

    [Fact]
    public void ForegroundSessionMayCrossDayUntilInterrupted()
    {
        var state = new WorkoutPlaybackLifecycle();
        Assert.True(state.CanContinue(Day, NextDay));
        state.BackgroundStandard();
        Assert.True(state.CanContinue(Day, Day));
        Assert.False(state.CanContinue(Day, NextDay));
        state.ForegroundStandard();
        Assert.False(state.StandardBackgrounded);
        Assert.True(state.RequiresExplicitResume);
        Assert.False(state.CanContinue(Day, NextDay));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ForegroundEventOrderPreservesExplicitPause(bool appearingFirst)
    {
        var state = new WorkoutPlaybackLifecycle();
        state.BackgroundStandard();
        if (appearingFirst) state.Appear(true);
        else state.ForegroundStandard();
        Assert.False(state.StandardBackgrounded);
        Assert.True(state.RequiresExplicitResume);
        Assert.True(state.CanContinue(Day, Day));
        Assert.False(state.CanContinue(Day, NextDay));
        state.ResumeExplicitly();
        Assert.False(state.RequiresExplicitResume);
        Assert.True(state.CanContinue(Day, NextDay));
    }

    [Fact]
    public void DisappearingStandardRequiresExplicitResume()
    {
        var state = new WorkoutPlaybackLifecycle();
        state.Disappear(true);
        state.Appear(true);
        Assert.True(state.RequiresExplicitResume);
        Assert.False(state.CanContinue(Day, NextDay));
    }

    [Fact]
    public void RecoveryInterruptionIsNotAStandardPause()
    {
        var state = new WorkoutPlaybackLifecycle();
        state.Disappear(false);
        state.InterruptRecovery();
        Assert.True(state.RecoveryInterrupted);
        Assert.False(state.RequiresExplicitResume);
        Assert.False(state.CanContinue(Day, NextDay));
        state.Appear(false);
        Assert.True(state.RecoveryInterrupted);
        state.AcknowledgeRecoveryInterruption();
        Assert.False(state.RecoveryInterrupted);
    }

    [Fact]
    public void ExplicitExitPreventsNextDayContinuation()
    {
        var state = new WorkoutPlaybackLifecycle();
        state.Leave();
        Assert.True(state.LeftPlayer);
        Assert.False(state.CanContinue(Day, NextDay));
        Assert.True(state.CanContinue(Day, Day));
        state.CancelLeave();
        Assert.True(state.CanContinue(Day, NextDay));
    }
}
