using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Stores an exercise snapshot and its progress within a workout.</summary>
public sealed class WorkoutItem
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string ExerciseId { get; set; } = "";
    public int Revision { get; set; }
    public string Name { get; set; } = "";
    /// <summary>Short text cue shown by the guided recovery player.</summary>
    public string Instruction { get; set; } = "";
    public string Category { get; set; } = "";
    public string Phase { get; set; } = ""; // warmup/main/cooldown, stable snapshot
    public bool IsRequired { get; set; } = false; // user-selected non-negotiable exercise
    public string Measure { get; set; } = "";
    public int? TargetSeconds { get; set; }
    // Optional for compatibility with single-timer exercises and legacy signed backups.
    public List<TimeTarget>? TimeTargets { get; set; }
    public List<RepTarget> RepTargets { get; set; } = [];
    public int EstimatedSeconds { get; set; }
    // Current timed segment is saved with the workout item; null is the legacy state.
    public int? CurrentTimeTargetIndex { get; set; }
    public int TransitionAfterSeconds { get; set; }
    public string Status { get; set; } = WorkoutItemStatuses.Pending;
    /// <summary>Unpaused seconds in this exercise, excluding transitions.</summary>
    public int ActiveSeconds { get; set; }
    [JsonIgnore] public string TargetLabel => Measure == "time"
        ? TimedTargets.Format(TargetSeconds, TimeTargets) : string.Join(" + ", RepTargets.Select(x => $"{x.Count} {RepetitionDirections.Label(x)}"));
}
