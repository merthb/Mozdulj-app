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
        var key = today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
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
                await PublishOffersAsync(existing,fresh.Workouts,saveAsync);
                return existing;
            }
            // One-time safety migration of old, never-started v0.4 plans only.
            // A legacy mismatched warmup must not remain playable after an update.
            var invalid=existing.Workouts.Where(w=>WorkoutPlanEditing.IsUnstarted(w) &&
                (!WorkoutCoherence.IsReadyToStart(catalog,w) || w.FocusAreaIds is not { Count: > 0 } ||
                 w.TargetMinutes!=WorkoutFocus.MinutesForSlot(w.Slot))).ToList();
            if(invalid.Count>0)
            {
                var snapshot=data.DeferredTodayDate==key && data.DeferredTodayPreferences is not null
                    ? data.DeferredTodayPreferences : data.Preferences;
                var safer=generator.Generate(catalog,snapshot,ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds),data.Completions,today);
                // Resolve every replacement before publishing any change. An invalid
                // legacy slot must not leave the preceding offers partially migrated.
                var replacements=existing.Workouts.ToList();
                foreach(var old in invalid)
                {
                    var index=existing.Workouts.IndexOf(old);
                    var replacement=safer.Workouts.FirstOrDefault(x=>x.Slot==old.Slot)
                        ?? throw new InvalidDataException(AppLocalization.Text("Validation011"));
                    if(!WorkoutCoherence.IsReadyToStart(catalog,old))
                        replacement.PlanningNote=(replacement.PlanningNote+" Régi, testtájilag nem illeszkedő terv biztonsági frissítése.").Trim();
                    replacements[index]=replacement;
                }
                await PublishOffersAsync(existing,replacements,saveAsync);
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
    private static async Task PublishOffersAsync(DailyPlan plan,List<Workout> offers,Func<Task> saveAsync)
    {
        var original=plan.Workouts;
        plan.Workouts=offers;
        try { await saveAsync(); }
        catch { plan.Workouts=original; throw; }
    }
}
