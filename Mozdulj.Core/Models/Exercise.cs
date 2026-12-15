using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Defines a catalog exercise, its instructions, targets and illustrative pose.</summary>
public sealed class Exercise
{
    public string Id { get; set; } = "";
    public int Revision { get; set; } = 1;
    public string Name { get; set; } = "";
    // Optional translation; null is omitted to preserve old signed backup payloads.
    public ExerciseTranslation? EnglishText { get; set; }
    // Null is omitted for historical signed backups.
    public List<string>? Supersedes { get; set; }
    [JsonIgnore] public string DisplayName => ExerciseLanguage.Name(this);
    [JsonIgnore] public ExerciseTranslation DisplayText => ExerciseLanguage.Content(this);
    /// <summary>Movement TYPE, e.g. mobilizálás / erősítés. Never a body region or "jóga".</summary>
    public string Category { get; set; } = "";
    /// <summary>Affected anatomical areas; not to be conflated with exercise category.</summary>
    public List<string> Regions { get; set; } = [];
    /// <summary>Group of any custom anatomical region, persisted with the exercise.</summary>
    public Dictionary<string, string> RegionGroups { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public List<string> Tags { get; set; } = [];
    public List<string> Equipment { get; set; } = [];
    public int Difficulty { get; set; } = 1;
    // Optional self-assessed cue for own exercises; old signed backups omit null.
    public string? DemandCue { get; set; }
    public string Phase { get; set; } = "main"; // warmup/main/cooldown
    public string Measure { get; set; } = "reps"; // reps/time
    public int? TargetSeconds { get; set; }
    // Optional for compatibility with single-timer exercises and legacy signed backups.
    public List<TimeTarget>? TimeTargets { get; set; }
    public List<RepTarget> RepTargets { get; set; } = [];
    public int EstimatedSeconds { get; set; } = 45;
    public string StartingPosition { get; set; } = "";
    public string Summary { get; set; } = "";
    public List<string> Steps { get; set; } = [];
    public List<string> CommonMistakes { get; set; } = [];
    public string SafetyNote { get; set; } = "";
    public string ReviewStatus { get; set; } = "draft"; // draft/reviewed/withdrawn
    public MotionPose Pose { get; set; } = new();
    [JsonIgnore] public string TargetLabel => Measure == "time"
        ? TimedTargets.Format(TargetSeconds, TimeTargets) : string.Join(" + ", RepTargets.Select(x => $"{x.Count} {RepetitionDirections.Label(x)}"));
    [JsonIgnore] public string EquipmentLabel => Equipment.Count == 0 ? AppLocalization.Text("WorkoutUi200") : string.Join(", ", Equipment.Select(PresentationText.Known));
    [JsonIgnore] public IReadOnlyList<string> RegionAreaIds => RegionTaxonomy.AreaIds(Regions);
    [JsonIgnore] public string RegionAreaLabel => RegionTaxonomy.AreaLabels(Regions);
    [JsonIgnore] public string RegionLabel => RegionTaxonomy.DetailLabels(Regions);
}
