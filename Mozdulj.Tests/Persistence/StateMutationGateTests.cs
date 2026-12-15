using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class StateMutationGateTests
{
    [Fact]
    public async Task SecondMutationWaitsForFirst()
    {
        using var gate = new StateMutationGate();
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
        using var gate = new StateMutationGate();
        await Assert.ThrowsAsync<IOException>(() => gate.RunAsync(() => Task.FromException(new IOException())));
        var result = await gate.RunAsync(() => Task.FromResult(42)).WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(42, result);
    }
    [Fact]
    public async Task DisposalRejectsNewOperationsAndDrainsAdmittedWork()
    {
        using var gate = new StateMutationGate();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = gate.RunAsync(async () => { await release.Task; return 1; });
        var second = gate.RunAsync(() => Task.FromResult(2));
        try
        {
            gate.Dispose();
            gate.Dispose();
            await Assert.ThrowsAsync<ObjectDisposedException>(() => gate.RunAsync(() => Task.FromResult(3)));
            Assert.False(second.IsCompleted);
        }
        finally { release.TrySetResult(true); }
        Assert.Equal(1, await first.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(2, await second.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task DisposalAfterFailedOperationRemainsSafe()
    {
        using var gate = new StateMutationGate();
        await Assert.ThrowsAsync<IOException>(() => gate.RunAsync(() => Task.FromException(new IOException())));
        gate.Dispose();
        await Assert.ThrowsAsync<ObjectDisposedException>(() => gate.RunAsync(() => Task.CompletedTask));
    }
    [Fact]
    public async Task ClosingOuterGateAllowsAdmittedTransactionsToUseDependentGate()
    {
        using var outer = new StateMutationGate();
        using var inner = new StateMutationGate();
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var mutation = outer.RunAsync(async () =>
        {
            await release.Task;
            return await inner.RunAsync(() => Task.FromResult(42));
        });
        async Task CloseBothAsync()
        {
            await outer.CloseAsync();
            await inner.CloseAsync();
        }
        var closing = CloseBothAsync();
        try
        {
            Assert.False(closing.IsCompleted);
            await Assert.ThrowsAsync<ObjectDisposedException>(() => outer.RunAsync(() => Task.CompletedTask));
            Assert.Equal(7, await inner.RunAsync(() => Task.FromResult(7)));
        }
        finally { release.TrySetResult(true); }
        Assert.Equal(42, await mutation.WaitAsync(TimeSpan.FromSeconds(5)));
        await closing.WaitAsync(TimeSpan.FromSeconds(5));
        await Assert.ThrowsAsync<ObjectDisposedException>(() => inner.RunAsync(() => Task.CompletedTask));
    }
}
