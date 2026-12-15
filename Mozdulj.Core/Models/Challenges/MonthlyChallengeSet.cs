namespace Mozdulj.Core;

public sealed class MonthlyChallengeSet
{
    public int Year { get; set; }
    public int Month { get; set; }
    public List<MonthlyGoal> Goals { get; set; } = [];
}
