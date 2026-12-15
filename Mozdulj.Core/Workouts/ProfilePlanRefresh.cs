namespace Mozdulj.Core;

/// <summary>Rebuilds unstarted workout offers after an explicit profile update.</summary>
public static class ProfilePlanRefresh
{
    /// <summary>Replaces pending offers for the given day and returns the number of replacements.</summary>
    public static int Rebuild(LocalData data, ExerciseCatalog catalog, DateOnly date, PlanGenerator generator)
    {
        var plan=data.Plans.FirstOrDefault(p=>p.Date==date.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        if(plan is null) return 0; // Tomorrow's first generation will use the new settings.
        var indices=Enumerable.Range(0,plan.Workouts.Count)
            .Where(i=>plan.Workouts[i].Status=="planned" &&
                plan.Workouts[i].Items.All(x=>x.Status=="pending")).ToList();
        if(indices.Count==0) return 0;
        // Generate first, mutate the persisted state only after a successful composition.
        var fresh=generator.Generate(catalog,data.Preferences,ExerciseConsolidation.ProjectIds(catalog,data.FavoriteIds),data.Completions,date);
        foreach(var i in indices)
        {
            var old=plan.Workouts[i];
            var replacement=fresh.Workouts.First(w=>w.Slot==old.Slot);
            plan.Workouts[i]=replacement;
        }
        return indices.Count;
    }
}
