using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class StateMutationGateTests
{
    [Fact]
    public async Task SecondMutationWaitsForFirst()
    {
        var gate = new StateMutationGate();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = gate.RunAsync(async () => { await release.Task; });
        var entered = false;
        var second = gate.RunAsync(() => { entered = true; return Task.CompletedTask; });
        try { Assert.False(entered); }
        finally { release.TrySetResult(true); }
        await Task.WhenAll(first, second).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.True(entered);
    }

    [Fact]
    public async Task FailureDoesNotBlockLaterMutation()
    {
        var gate = new StateMutationGate();
        await Assert.ThrowsAsync<IOException>(() => gate.RunAsync(() => Task.FromException(new IOException())));
        var result = await gate.RunAsync(() => Task.FromResult(42)).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(42, result);
    }
}
