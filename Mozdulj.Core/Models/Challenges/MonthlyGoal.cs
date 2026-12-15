namespace Mozdulj.Core;

public sealed class MonthlyGoal
{
    public string Id { get; set; } = "";
    public string Kind { get; set; } = "";
    public string TargetKey { get; set; } = "";
    public string Icon { get; set; } = "🌱";
    public string Title { get; set; } = "";
    public string Unit { get; set; } = "";
    /// <summary>The highest (haladó) tier; smaller tiers derived from it.</summary>
    public int Target { get; set; }
    public List<int> TierThresholds { get; set; } = [];
}
