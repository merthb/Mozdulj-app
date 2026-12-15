using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Contains workout offers and an optional recovery session for a local date.</summary>
public sealed class DailyPlan
{
    public string Date { get; set; } = "";
    public int CatalogVersion { get; set; }
    public List<Workout> Workouts { get; set; } = [];
    /// <summary>One separate, saved, optional guided recovery session for this date.</summary>
    public Workout? RecoveryWorkout { get; set; }
}
