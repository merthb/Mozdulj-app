namespace Mozdulj.Core;

/// <summary>Serializes asynchronous state mutations, including their persistence and rollback.</summary>
/// <remarks>Operations must not recursively enter the same gate. Disposal closes admission,
/// but already admitted operations are allowed to finish before the semaphore is disposed.</remarks>
public sealed class StateMutationGate : IDisposable
{
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly object lifetime = new();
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
                if (closed && admitted == 0) gate.Dispose();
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
    public void Dispose()
    {
        lock (lifetime)
        {
            if (closed) return;
            closed = true;
            if (admitted == 0) gate.Dispose();
        }
    }
}
