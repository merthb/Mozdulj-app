namespace Mozdulj.Core;

/// <summary>Serializes asynchronous state mutations, including their persistence and rollback.</summary>
/// <remarks>Operations must not recursively enter the same gate.</remarks>
public sealed class StateMutationGate
{
    private readonly SemaphoreSlim gate = new(1, 1);

    /// <summary>Executes one mutation exclusively and releases the gate even on failure.</summary>
    public async Task<T> RunAsync<T>(Func<Task<T>> operation)
    {
        await gate.WaitAsync();
        try { return await operation(); }
        finally { gate.Release(); }
    }

    /// <summary>Executes one mutation without a return value.</summary>
    public Task RunAsync(Func<Task> operation) =>
        RunAsync(async () => { await operation(); return true; });
}
