using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Stores a planned workout and its persisted playback progress.</summary>
public sealed class Workout
{
    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public int Slot { get; set; }
    /// <summary>standard / recovery. The recovery session never replaces one of the three daily offers.</summary>
    public string Kind { get; set; } = WorkoutKinds.Standard;
    public string Theme { get; set; } = "";
    public string Title { get; set; } = "";
    public string Description { get; set; } = "";
    // Optional on old saved plans and signed backups.
    public List<string>? FocusAreaIds { get; set; }
    public int TargetMinutes { get; set; } = 0; // 0 means legacy plan without a saved snapshot
    public int MaximumDifficulty { get; set; } = 0;
    public int TransitionSeconds { get; set; } = 0;
    public List<string> AvailableEquipmentAtGeneration { get; set; } = [];
    public string PlanningNote { get; set; } = "";
    /// <summary>Count of explicitly removed, optional exercises in a draft session.</summary>
    public int ManuallyRemovedCount { get; set; }
    public List<WorkoutItem> Items { get; set; } = [];
    public string Status { get; set; } = WorkoutStatuses.Planned;
    public int CurrentIndex { get; set; }
    public int RemainingSeconds { get; set; }
    public string PlaybackPhase { get; set; } = "exercise";
    /// <summary>Measured, unpaused playback seconds (including transitions). Old backups may have zero.</summary>
    public int ActiveSeconds { get; set; }
    public string StartedLocalDate { get; set; } = "";
    public string FinishedLocalDate { get; set; } = "";
    [JsonIgnore] public int EstimatedSeconds => Items.Sum(x => x.EstimatedSeconds + x.TransitionAfterSeconds);
    [JsonIgnore] public int CompletedCount => Items.Count(x => x.Status == WorkoutItemStatuses.Completed);
}
