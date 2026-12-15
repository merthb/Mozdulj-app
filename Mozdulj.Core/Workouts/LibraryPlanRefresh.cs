namespace Mozdulj.Core;

/// <summary>Refreshes unstarted workout offers affected by changes to the exercise library.</summary>
public static class LibraryPlanRefresh
{
    /// <summary>Rebuilds affected pending offers without changing completed or started workouts.</summary>
    public static void RebuildAffected(LocalData data, ExerciseCatalog catalog, DateOnly day,
        IReadOnlyCollection<string> affectedIds, bool rebuildPlans, PlanGenerator generator)
    {
        // Only unstarted plans containing changed exercises are rebuilt. Completed
        // workouts and their completion snapshots are NEVER modified.
        var key=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var today=data.Plans.FirstOrDefault(p=>p.Date==key);
        var slots=today?.Workouts.Where(w=>w.Status=="planned" &&
            w.Items.All(i=>i.Status=="pending") &&
            w.Items.Any(i=>affectedIds.Contains(i.ExerciseId))).ToList() ?? [];
        if (rebuildPlans && slots.Count>0)
        {
            try
            {
                var fresh = generator.Generate(catalog, data.Preferences, ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds), data.Completions,day);
                foreach(var old in slots)
                {
                    var index=today!.Workouts.IndexOf(old);
                    today.Workouts[index]=fresh.Workouts.First(w=>w.Slot==old.Slot);
                }
            }
            catch(WorkoutUnavailableException)
            {
                // The user's exclusion is more important than a generated offer.
                // GetTodayAsync will retry invalid unstarted plans when the library permits.
            }
        }
    }
}
