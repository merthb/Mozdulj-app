namespace Mozdulj.Core;

/// <summary>Persists monthly targets and elapsed-day protection independently of workout availability.
/// Call under the application mutation gate with one resolved workout day.</summary>
public static class DailyProgressProvider
{
    public static async Task<MonthlyChallengeSet> GetMonthAsync(LocalData data,ExerciseCatalog catalog,
        DateOnly day,Func<Task> persist)
    {
        var result=await ProfileChangeTransaction.RunAsync(data,day,()=>{
            var existed=data.MonthlyChallenges.Any(x=>x.Year==day.Year&&x.Month==day.Month);
            var set=MonthlyChallengePlanner.EnsureMonth(data,catalog,day);
            var awarded=MonthlyChallengePlanner.UpdateAwards(data,catalog,set);
            return (Set:set,Changed:!existed||awarded);
        },result=>result.Changed?persist():Task.CompletedTask);
        return result.Set;
    }

    public static async Task<int> ProtectMissedDaysAsync(LocalData data,DateOnly day,Func<Task> persist)
    {
        var progress=data.RewardProgress;
        var inventory=progress.AvailableFreezes;
        var dates=progress.ProtectedDates;
        var snapshot=dates.ToArray();
        try
        {
            var count=Rewards.ProtectMissedDays(data,day);
            if(count>0)await persist();
            return count;
        }
        catch
        {
            progress.AvailableFreezes=inventory;
            dates.Clear();
            dates.AddRange(snapshot);
            progress.ProtectedDates=dates;
            throw;
        }
    }

    public static async Task<DailyPlan> GetTodayAsync(LocalData data,ExerciseCatalog catalog,
        DateOnly day,PlanGenerator generator,Func<Task> persist)
    {
        await GetMonthAsync(data,catalog,day,persist);
        await ProtectMissedDaysAsync(data,day,persist);
        return await DailyPlanProvider.GetAsync(data,catalog,day,generator,persist);
    }
}
