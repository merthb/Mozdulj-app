namespace Mozdulj.Core;

/// <summary>Creates daily workout offers and repairs eligible legacy plans.</summary>
public static class DailyPlanProvider
{
    /// <summary>Returns the daily plan, persisting new or repaired offers with rollback on failure.</summary>
    /// <param name="data">Current user data.</param>
    /// <param name="catalog">Effective exercise catalog.</param>
    /// <param name="today">Workout day to resolve.</param>
    /// <param name="generator">Workout composition engine.</param>
    /// <param name="saveAsync">Persistence callback supplied by the caller.</param>
    /// <returns>The existing or newly generated daily plan.</returns>
    public static async Task<DailyPlan> GetAsync(LocalData data, ExerciseCatalog catalog, DateOnly today,
        PlanGenerator generator, Func<Task> saveAsync)
    {
        var key = today.ToString("yyyy-MM-dd");
        var existing = data.Plans.FirstOrDefault(x => x.Date == key);
        if (existing != null)
        {
            // Recovery may have been used on a day without any eligible standard workouts.
            // Generate offers when the library permits them, without replacing recovery.
            if(existing.Workouts.Count==0)
            {
                var prefs=data.DeferredTodayDate==key && data.DeferredTodayPreferences is not null
                    ? data.DeferredTodayPreferences : data.Preferences;
                var fresh=generator.Generate(catalog,prefs,ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds),data.Completions,today);
                existing.Workouts=fresh.Workouts;
                try { await saveAsync(); }
                catch { existing.Workouts=[]; throw; }
                return existing;
            }
            // One-time safety migration of old, never-started v0.4 plans only.
            // A legacy mismatched warmup must not remain playable after an update.
            var invalid=existing.Workouts.Where(w=>w.Status=="planned" && w.Items.All(i=>i.Status=="pending") &&
                (!WorkoutCoherence.IsReadyToStart(catalog,w) || w.FocusAreaIds is not { Count: > 0 } ||
                 w.TargetMinutes!=WorkoutFocus.MinutesForSlot(w.Slot))).ToList();
            if(invalid.Count>0)
            {
                var snapshot=data.DeferredTodayDate==key && data.DeferredTodayPreferences is not null
                    ? data.DeferredTodayPreferences : data.Preferences;
                var safer=generator.Generate(catalog,snapshot,ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds),data.Completions,today);
                var previous=existing.Workouts.ToList();
                foreach(var old in invalid)
                {
                    var index=existing.Workouts.IndexOf(old);
                    var replacement=safer.Workouts.First(x=>x.Slot==old.Slot);
                    if(!WorkoutCoherence.IsReadyToStart(catalog,old))
                        replacement.PlanningNote=(replacement.PlanningNote+" Régi, testtájilag nem illeszkedő terv biztonsági frissítése.").Trim();
                    existing.Workouts[index]=replacement;
                }
                try { await saveAsync(); }
                catch { existing.Workouts=previous; throw; }
            }
            return existing;
        }
        var effective=data.DeferredTodayDate==key && data.DeferredTodayPreferences is not null
            ? data.DeferredTodayPreferences : data.Preferences;
        var plan = generator.Generate(catalog, effective, ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds), data.Completions, today);
        data.Plans.Add(plan);
        try { await saveAsync(); }
        catch { data.Plans.Remove(plan); throw; }
        return plan;
    }
}
