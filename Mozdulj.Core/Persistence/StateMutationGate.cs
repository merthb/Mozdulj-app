namespace Mozdulj.Core;

/// <summary>Serializes asynchronous state mutations, including their persistence and rollback.</summary>
/// <remarks>Operations must not recursively enter the same gate. Disposal closes admission,
/// but already admitted operations are allowed to finish before the semaphore is disposed.</remarks>
public sealed class StateMutationGate : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object lifetime = new();
    private readonly TaskCompletionSource drained = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int admitted;
    private bool closed;

    /// <summary>Executes one mutation exclusively and releases the gate even on failure.</summary>
    public async Task<T> RunAsync<T>(Func<Task<T>> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        lock (lifetime)
        {
            ObjectDisposedException.ThrowIf(closed, this);
            admitted++;
        }

        try
        {
            await gate.WaitAsync();
            try { return await operation(); }
            finally { gate.Release(); }
        }
        finally
        {
            lock (lifetime)
            {
                admitted--;
                if (closed && admitted == 0) CompleteDrain();
            }
        }
    }

    /// <summary>Executes one mutation without a return value.</summary>
    public Task RunAsync(Func<Task> operation)
    {
        ArgumentNullException.ThrowIfNull(operation);
        return RunAsync(async () => { await operation(); return true; });
    }

    /// <summary>Rejects new operations without interrupting admitted work or blocking the caller.</summary>
    public void Dispose() => _ = CloseAsync();

    /// <summary>Closes admission and completes when every admitted operation has finished.
    /// Owners of dependent resources can await this before closing those resources.</summary>
    public Task CloseAsync()
    {
        lock (lifetime)
        {
            if (!closed)
            {
                closed = true;
                if (admitted == 0) CompleteDrain();
            }
            return drained.Task;
        }
    }

    private void CompleteDrain()
    {
        gate.Dispose();
        drained.TrySetResult();
    }
}
