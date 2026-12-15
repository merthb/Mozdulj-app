using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Progression;

public sealed class ActiveDayRulesTests
{
    [Theory]
    [InlineData("standard", "planned", false)]
    [InlineData("standard", "in_progress", false)]
    [InlineData("standard", "partial", false)]
    [InlineData("standard", "cancelled", false)]
    [InlineData("standard", "completed", true)]
    [InlineData("recovery", "completed", false)]
    public void OnlyCompletedStandardWorkoutCreditsDay(string kind, string status, bool expected)
    {
        var data = new LocalData
        {
            Plans = [new DailyPlan
            {
                Date = "2026-12-15",
                Workouts = [new Workout
                {
                    Kind = kind, Status = status,
                    Items = [new WorkoutItem { Status = "completed" }]
                }]
            }]
        };
        Assert.Equal(expected, ActiveDayRules.IsActive(data, new DateOnly(2026, 12, 15)));
    }
}
