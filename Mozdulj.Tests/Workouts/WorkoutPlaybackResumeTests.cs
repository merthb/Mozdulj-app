using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutPlaybackResumeTests
{
    [Fact]
    public void SuccessfulCheckpointCanResumeExplicitly()
    {
        var lifecycle = new WorkoutPlaybackLifecycle();
        lifecycle.BackgroundStandard();
        lifecycle.ForegroundStandard();
        Assert.True(lifecycle.TryResumeExplicitly(lifecycle.InterruptionVersion));
        Assert.False(lifecycle.RequiresExplicitResume);
    }

    [Theory]
    [InlineData("background")]
    [InlineData("disappear")]
    [InlineData("exit")]
    [InlineData("recovery")]
    public void InterruptionDuringPendingCheckpointInvalidatesResume(string interruption)
    {
        var lifecycle = new WorkoutPlaybackLifecycle();
        lifecycle.BackgroundStandard();
        lifecycle.ForegroundStandard();
        var version = lifecycle.InterruptionVersion;
        switch (interruption)
        {
            case "background":
                lifecycle.BackgroundStandard();
                lifecycle.ForegroundStandard();
                break;
            case "disappear":
                lifecycle.Disappear(true);
                lifecycle.Appear(true);
                break;
            case "exit":
                lifecycle.Leave();
                lifecycle.CancelLeave();
                break;
            case "recovery":
                lifecycle.InterruptRecovery();
                lifecycle.AcknowledgeRecoveryInterruption();
                break;
        }
        Assert.False(lifecycle.TryResumeExplicitly(version));
        Assert.True(lifecycle.RequiresExplicitResume);
    }

    [Fact]
    public void CannotResumeWhileStillBackgrounded()
    {
        var lifecycle = new WorkoutPlaybackLifecycle();
        lifecycle.BackgroundStandard();
        Assert.False(lifecycle.TryResumeExplicitly(lifecycle.InterruptionVersion));
        Assert.True(lifecycle.RequiresExplicitResume);
    }
}
