using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Tracks persistent XP, freeze inventory and pass expenditure.</summary>
public sealed class RewardProgress
{
    /// <summary>Highest confirmed lifetime XP: never reduced by cleanup or migration.</summary>
    public long LifetimeXp { get; set; }
    /// <summary>Highest processed threshold (500 XP increments); prevents repeated rewards.</summary>
    public int ProcessedFreezeMilestones { get; set; }
    public int AvailableFreezes { get; set; }
    /// <summary>Missed local dates protected by a consumed freeze, yyyy-MM-dd.</summary>
    public List<string> ProtectedDates { get; set; } = [];
    // Null is omitted to preserve verification of pre-Pass signed backups.
    public List<string>? PassSpentItemIds { get; set; }
}
