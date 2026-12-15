using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Records completed exercise activity and historical reward metadata.</summary>
public sealed class CompletionRecord
{
    public string ItemId { get; set; } = "";
    public string WorkoutId { get; set; } = "";
    public string ExerciseId { get; set; } = "";
    public string LocalDate { get; set; } = "";
    public DateTimeOffset CompletedAt { get; set; } = DateTimeOffset.UtcNow;
    public int Xp { get; set; }
    public int ActiveSeconds { get; set; }
    /// <summary>Immutable metadata used for monthly challenge credit after catalog changes.</summary>
    public List<string> Regions { get; set; } = [];
    public List<string> Equipment { get; set; } = [];
    public string Category { get; set; } = "";
}
