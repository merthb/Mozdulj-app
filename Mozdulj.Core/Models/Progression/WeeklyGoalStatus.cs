namespace Mozdulj.Core;

public sealed record WeeklyGoalStatus(DateOnly Monday, int TargetDays, int ActiveDays,
    int DaysRemaining, bool Met, string Message)
{
    public bool Enabled => TargetDays>0;
}
