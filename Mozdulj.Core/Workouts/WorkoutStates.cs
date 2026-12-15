namespace Mozdulj.Core;

/// <summary>Stable persisted workout status identifiers. Values must remain backup-compatible.</summary>
public static class WorkoutStatuses
{
    public const string Planned = "planned";
    public const string InProgress = "in_progress";
    public const string Completed = "completed";
    public const string Partial = "partial";
    public const string Cancelled = "cancelled";
}

/// <summary>Stable persisted workout kind identifiers.</summary>
public static class WorkoutKinds
{
    public const string Standard = "standard";
    public const string Recovery = "recovery";
}

/// <summary>Stable persisted exercise-item status identifiers.</summary>
public static class WorkoutItemStatuses
{
    public const string Pending = "pending";
    public const string Completed = "completed";
    public const string Skipped = "skipped";
}

/// <summary>Stable persisted playback phase identifiers.</summary>
public static class WorkoutPlaybackPhases
{
    public const string Preparation = "preparation";
    public const string Exercise = "exercise";
    public const string Transition = "transition";
}
