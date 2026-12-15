namespace Mozdulj.Core;

/// <summary>Expected absence of coherent daily offers, not a storage or app failure.</summary>
public sealed class WorkoutUnavailableException : InvalidOperationException
{
    public WorkoutUnavailableException(string message) : base(message) { }
}
