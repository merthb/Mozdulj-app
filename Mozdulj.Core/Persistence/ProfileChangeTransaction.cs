namespace Mozdulj.Core;

/// <summary>Rollback profile changes without replacing the live profile container or started workouts.
/// Profile commands replace preferences, regenerate unstarted offers and update monthly awards only.</summary>
public static class ProfileChangeTransaction
{
    public static async Task<T> RunAsync<T>(LocalData data,DateOnly day,Func<T> change,Func<T,Task> persist)
    {
        var preferences=data.Preferences;
        var deferredDate=data.DeferredTodayDate;
        var deferredPreferences=data.DeferredTodayPreferences;
        var plan=data.Plans.FirstOrDefault(p=>p.Date==day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        var workouts=plan?.Workouts;
        var previousWorkouts=workouts?.ToArray();
        var challenges=data.MonthlyChallenges;
        var previousChallenges=challenges.ToArray();
        var awards=data.MonthlyGoalAwards;
        var previousAwards=awards.Select(a=>(Award:a,a.HighestTier)).ToArray();
        try
        {
            var result=change();
            await persist(result);
            return result;
        }
        catch
        {
            data.Preferences=preferences;
            data.DeferredTodayDate=deferredDate;
            data.DeferredTodayPreferences=deferredPreferences;
            if(plan is not null&&workouts is not null&&previousWorkouts is not null)
                plan.Workouts=Restore(workouts,previousWorkouts);
            data.MonthlyChallenges=Restore(challenges,previousChallenges);
            foreach(var entry in previousAwards)entry.Award.HighestTier=entry.HighestTier;
            data.MonthlyGoalAwards=Restore(awards,previousAwards.Select(a=>a.Award));
            throw;
        }
    }

    private static List<T> Restore<T>(List<T> list,IEnumerable<T> snapshot)
    {
        list.Clear();
        list.AddRange(snapshot);
        return list;
    }
}
