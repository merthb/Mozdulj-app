namespace Mozdulj.Core;

/// <summary>Creates, migrates and resets daily recovery sessions independently of standard workout offers.</summary>
public static class RecoveryWorkoutProvider
{
    /// <summary>Returns the recovery workout for the requested day and audio source.</summary>
    /// <param name="data">Current user data.</param>
    /// <param name="catalog">Effective exercise catalog.</param>
    /// <param name="day">Workout day to resolve.</param>
    /// <param name="recoverySource">Optional session-specific audio source.</param>
    /// <param name="saveAsync">Persistence callback supplied by the caller.</param>
    /// <returns>The recovery workout for the requested day.</returns>
    public static async Task<Workout> GetAsync(LocalData data, ExerciseCatalog catalog, DateOnly day,
        string? recoverySource, Func<Task> saveAsync)
    {
        var key=day.ToString("yyyy-MM-dd");
        var plan=data.Plans.FirstOrDefault(p=>p.Date==key);
        // Recovery is independent of the ability to compose standard sessions.
        var guided=RelaxationAudioReferences.SessionSource(data.Preferences,data.ApplicationLanguage,recoverySource)==RelaxationAudioReferences.BuiltIn;
        if(plan is null)
        {
            plan=new DailyPlan {Date=key,CatalogVersion=catalog.CatalogVersion,
                RecoveryWorkout=RecoveryRoutine.Create(day,guided)};
            data.Plans.Add(plan);
            try { await saveAsync(); }
            catch { data.Plans.Remove(plan); throw; }
        }
        else if (plan.RecoveryWorkout is null)
        {
            plan.RecoveryWorkout = RecoveryRoutine.Create(day,guided);
            try { await saveAsync(); }
            catch { plan.RecoveryWorkout=null; throw; }
        }
        else if (!RecoveryRoutine.IsValid(plan.RecoveryWorkout))
        {
            // A rövid életű v0.8 hatrészes formátumú mentések átvezetése.
            var migrated = RecoveryRoutine.MigrateLegacy(plan.RecoveryWorkout, day);
            if (migrated is null)
                throw new InvalidDataException(AppLocalization.Text("Validation015"));
            plan.RecoveryWorkout = migrated;
            await saveAsync();
        }
        // Unfinished sessions follow the currently selected language/audio source.
        // Completed sessions keep their original duration and earned credit.
        if(plan.RecoveryWorkout.Status!="completed" && RecoveryRoutine.IsGuided(plan.RecoveryWorkout)!=guided)
        {
            var replacement=RecoveryRoutine.Create(day,guided);
            replacement.Id=plan.RecoveryWorkout.Id;
            plan.RecoveryWorkout=replacement;
            await saveAsync();
        }
        // An earlier attempt that was interrupted or killed is never resumable.
        if (plan.RecoveryWorkout.Status == "in_progress")
        {
            RecoveryRoutine.Restart(plan.RecoveryWorkout);
            await saveAsync();
        }
        return plan.RecoveryWorkout;
    }
}
