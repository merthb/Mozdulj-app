namespace Mozdulj.Core;

public sealed class MonthlyGoalAward
{
    public string GoalId { get; set; } = "";
    public int HighestTier { get; set; }
    public string EarnedMonth { get; set; } = "";
}
