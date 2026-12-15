using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Validates profile changes and applies their explicitly selected effects.</summary>
public static class ProfileUpdate
{
    /// <summary>Validates the supported preference ranges.</summary>
    public static void Validate(UserPreferences chosen)
    {
        if (chosen.WorkoutMinutes is not (5 or 10 or 15 or 20 or 30) ||
            chosen.MaximumDifficulty is < 1 or > 3 || chosen.TransitionSeconds is < 5 or > 10 ||
            chosen.WeeklyTargetDays is < 0 or > 7 || !WorkoutDay.ValidBoundary(chosen.DayBoundaryMinutes) ||
            chosen.DailyReminderHour is < 0 or > 23 || chosen.DailyReminderMinute is < 0 or > 59)
            throw new ArgumentException(AppLocalization.Text("Validation010"),nameof(chosen));
    }

    /// <summary>Updates preferences, deferred daily settings and optionally workout offers and monthly goals.</summary>
    /// <remarks>The caller validates input and owns persistence and rollback.</remarks>
    public static int Apply(LocalData data, ExerciseCatalog catalog, UserPreferences chosen,
        bool? applyToday, bool replaceCurrentMonth, DateOnly day, PlanGenerator generator)
    {
        var date = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        int rebuilt = 0;
        var previous=JsonSerializer.Deserialize<UserPreferences>(
            JsonSerializer.Serialize(data.Preferences,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
        // Do not permit user identity to be changed from a preferences screen.
        var prepared=JsonSerializer.Deserialize<UserPreferences>(
            JsonSerializer.Serialize(chosen,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
        prepared.UserId=previous.UserId;
        data.Preferences=prepared;
        if(applyToday.HasValue)
        {
            if(applyToday.Value)
            {
                data.DeferredTodayDate="";
                data.DeferredTodayPreferences=null;
            }
            else if(data.DeferredTodayDate!=date || data.DeferredTodayPreferences is null)
            {
                data.DeferredTodayDate=date;
                data.DeferredTodayPreferences=previous;
            }
        }
        if (applyToday==true)
        {
            rebuilt = ProfilePlanRefresh.Rebuild(data, catalog, day, generator);
        }
        if(replaceCurrentMonth)
            MonthlyChallengePlanner.RegenerateCurrentMonth(data,catalog,day);
        return rebuilt;
    }
}
