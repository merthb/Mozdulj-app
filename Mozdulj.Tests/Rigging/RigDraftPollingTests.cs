using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Rigging;

public sealed class RigDraftPollingTests
{
    [Fact]
    public void HiddenEditorCannotPoll()
    {
        var p=new RigDraftPolling();
        Assert.False(p.TryBegin(out _));
        p.Appear();
        Assert.True(p.TryBegin(out var token));
        Assert.True(p.IsCurrent(token));
        Assert.False(p.TryBegin(out _));
        p.End();
        Assert.False(p.IsCurrent(token));
    }

    [Fact]
    public void DelayedCaptureCannotWriteAfterDisappearanceAndReturn()
    {
        var p=new RigDraftPolling();
        p.Appear();
        Assert.True(p.TryBegin(out var old));
        p.Disappear();
        Assert.False(p.IsCurrent(old));
        p.Appear();
        Assert.False(p.IsCurrent(old));
        Assert.False(p.TryBegin(out _));
        p.End();
        Assert.True(p.TryBegin(out var fresh));
        Assert.True(p.IsCurrent(fresh));
        Assert.False(p.IsCurrent(old));
    }

    [Fact]
    public void SaveOrExitInvalidatesOutstandingCapture()
    {
        var p=new RigDraftPolling();
        p.Appear();
        Assert.True(p.TryBegin(out var token));
        p.Invalidate();
        Assert.False(p.IsCurrent(token));
        p.End();
        Assert.True(p.TryBegin(out var next));
        Assert.True(p.IsCurrent(next));
    }

    [Fact]
    public void ClosedEditorNeverRestartsPolling()
    {
        var p=new RigDraftPolling();
        p.Appear();
        Assert.True(p.TryBegin(out var token));
        p.Close();
        Assert.True(p.IsClosed);
        Assert.False(p.IsCurrent(token));
        p.End();
        p.Appear();
        Assert.False(p.CanPoll);
        Assert.False(p.TryBegin(out _));
    }
}
