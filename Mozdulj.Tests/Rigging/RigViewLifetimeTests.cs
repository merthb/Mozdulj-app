using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Rigging;

public sealed class RigViewLifetimeTests
{
    [Fact]
    public void DocumentAndVisibilityAreBothRequired()
    {
        var life=new RigViewLifetime();
        Assert.False(life.TryRequest(out _));
        life.DocumentChanged(true);
        Assert.False(life.TryRequest(out _));
        life.Appear();
        Assert.True(life.TryRequest(out var token));
        Assert.True(life.IsCurrent(token));
    }

    [Fact]
    public void LatestRequestSupersedesQueuedLoads()
    {
        var life=new RigViewLifetime();
        life.Appear();life.DocumentChanged(true);
        Assert.True(life.TryRequest(out var first));
        Assert.True(life.TryRequest(out var second));
        Assert.False(life.IsCurrent(first));
        Assert.True(life.IsCurrent(second));
    }

    [Fact]
    public void ReturningFromEditorDoesNotReviveOldRequest()
    {
        var life=new RigViewLifetime();
        life.Appear();life.DocumentChanged(true);
        Assert.True(life.TryRequest(out var first));
        life.Disappear();
        Assert.False(life.IsCurrent(first));
        life.Appear();
        Assert.False(life.IsCurrent(first));
        Assert.True(life.TryRequest(out var next));
        Assert.True(life.IsCurrent(next));
    }

    [Fact]
    public void NavigationInvalidatesPreviousDocument()
    {
        var life=new RigViewLifetime();
        life.Appear();life.DocumentChanged(true);
        Assert.True(life.TryRequest(out var first));
        life.DocumentChanged(false);
        Assert.False(life.IsCurrent(first));
        Assert.False(life.TryRequest(out _));
        life.DocumentChanged(true);
        Assert.True(life.TryRequest(out var next));
        Assert.True(life.IsCurrent(next));
        Assert.False(life.IsCurrent(first));
    }

    [Fact]
    public void ClosedLifetimeCannotBeReactivated()
    {
        var life=new RigViewLifetime();
        life.Appear();life.DocumentChanged(true);
        Assert.True(life.TryRequest(out var first));
        life.Close();
        life.Appear();life.DocumentChanged(true);
        Assert.False(life.TryRequest(out _));
        Assert.False(life.IsCurrent(first));
    }
}
