using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutDayClockTests
{
    [Theory]
    [InlineData(0, 0, 0, 15)]
    [InlineData(180, 2, 59, 14)]
    [InlineData(180, 3, 0, 15)]
    [InlineData(90, 1, 29, 14)]
    [InlineData(90, 1, 30, 15)]
    public void CutoffUsesLocalClock(int boundary, int hour, int minute, int expectedDay)
    {
        var zone = TimeZoneInfo.CreateCustomTimeZone("Test+01", TimeSpan.FromHours(1), "Test", "Test");
        var local = new DateTimeOffset(2026, 12, 15, hour, minute, 0, TimeSpan.FromHours(1));
        var data = new LocalData();
        data.Preferences.DayBoundaryMinutes = boundary;
        Assert.Equal(new DateOnly(2026, 12, expectedDay), WorkoutDay.For(data, new FixedClock(local, zone)));
    }

    [Fact]
    public void ExistingCalendarDayCannotBeReopenedByLaterCutoff()
    {
        var data = new LocalData { Plans = [new DailyPlan { Date = "2026-12-15" }] };
        data.Preferences.DayBoundaryMinutes = 180;
        Assert.Equal(new DateOnly(2026, 12, 15), WorkoutDay.For(data, new DateTime(2026, 12, 15, 1, 0, 0)));
    }

    private sealed class FixedClock(DateTimeOffset instant, TimeZoneInfo zone) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant.ToUniversalTime();
        public override TimeZoneInfo LocalTimeZone => zone;
    }
}
