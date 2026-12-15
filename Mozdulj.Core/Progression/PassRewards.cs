namespace Mozdulj.Core;

/// <summary>Credits derive from immutable achievements and lifetime XP; debits
/// are permanent unique item receipts, not an independently editable balance.</summary>
public static class PassRewards
{
    public const int StarterPasses=3;
    public const int PerLevel=1;
    public const int PerWeeklyGoal=1;
    public static int BadgeReward(string id)=>id switch
    {
        "first-step" or "first-workout" or "recovery" => 1,
        "explorer" or "balance" or "endurance" or "weeks-4" or "all-durations" => 2,
        "regular" or "variety" or "hundred" or "active-30" or "explore-50" or "recovery-15" or "balanced-weeks-5" => 3,
        "active-60" or "weeks-12" or "recovery-30" => 4,
        "active-100" or "explore-100" => 5,
        _=>0
    };
    public static int MonthlyTierReward(int tier)=>Math.Clamp(tier,0,3);
    private static string MonthlySlot(string id)
    {
        var parts=id.Split(':',3);
        return parts.Length>=2 && (parts[1] is "active-days" or "region" or "variety") ? parts[1] : id;
    }
    public sealed record Breakdown(long Starter,long Levels,long Badges,long Weekly,long Monthly,long Spent)
    {
        public long Earned=>Starter+Levels+Badges+Weekly+Monthly;
        public long Balance=>Math.Max(0,Earned-Spent);
    }
    public static Breakdown GetBreakdown(LocalData data)
    {
        var badges=(data.UnlockedBadgeIds??[]).Distinct().Sum(id=>(long)BadgeReward(id));
        var weekly=(data.WeeklyGoalAwards??[]).Where(a=>!string.IsNullOrWhiteSpace(a.WeekMonday))
            .Select(a=>a.WeekMonday).Distinct().LongCount()*PerWeeklyGoal;
        var monthly=(data.MonthlyGoalAwards??[]).Where(a=>!string.IsNullOrWhiteSpace(a.EarnedMonth))
            .GroupBy(a=>(a.EarnedMonth,Slot:MonthlySlot(a.GoalId)))
            .Sum(g=>Enumerable.Range(1,Math.Clamp(g.Max(a=>a.HighestTier),0,3)).Sum(t=>(long)MonthlyTierReward(t)));
        return new(StarterPasses,(Rewards.Level(data)-1)*PerLevel,badges,weekly,monthly,
            (data.RewardProgress?.PassSpentItemIds??[]).Distinct().LongCount());
    }
    public static long TotalEarned(LocalData data)=>GetBreakdown(data).Earned;
    public static long Balance(LocalData data)=>GetBreakdown(data).Balance;
    public static bool IsPaidSkip(LocalData data,WorkoutItem item)=>item.Status==WorkoutItemStatuses.Skipped &&
        (data.RewardProgress?.PassSpentItemIds?.Contains(item.Id)??false);
    public static bool IsFullyResolved(LocalData data,Workout workout)=>workout.Kind==WorkoutKinds.Standard &&
        workout.Items.Any(i=>i.Status==WorkoutItemStatuses.Completed) &&
        workout.Items.All(i=>i.Status==WorkoutItemStatuses.Completed || IsPaidSkip(data,i));
    public static bool TrySpend(LocalData data,Workout workout,WorkoutItem item)
    {
        if(workout.Kind!=WorkoutKinds.Standard || workout.Status!=WorkoutStatuses.InProgress ||
            workout.PlaybackPhase!="exercise" || item.Status!=WorkoutItemStatuses.Pending ||
            workout.CurrentIndex<0 || workout.CurrentIndex>=workout.Items.Count ||
            !ReferenceEquals(workout.Items[workout.CurrentIndex],item) ||
            string.IsNullOrWhiteSpace(item.Id) || Balance(data)<=0)return false;
        data.RewardProgress??=new RewardProgress();
        var receipts=data.RewardProgress.PassSpentItemIds??= [];
        if(receipts.Contains(item.Id))return false;
        receipts.Add(item.Id);
        item.Status=WorkoutItemStatuses.Skipped;
        return true;
    }
    /// <summary>One durable transaction includes the receipt, resolved item, cursor
    /// and final awards. If persistence fails, leave the same live workout usable.</summary>
    public static async Task<bool> SpendAndSaveAsync(LocalData data,Workout workout,WorkoutItem item,
        Func<bool,Task> persist)
    {
        var oldProgress=Copy(data.RewardProgress);
        var oldBadges=data.UnlockedBadgeIds.ToList();
        var oldWeekly=data.WeeklyGoalAwards.ToList();
        var oldMonthly=Copy(data.MonthlyGoalAwards);
        var oldChallenges=data.MonthlyChallenges.ToList();
        var oldRecovery=data.RecoveryDates.ToList();
        var oldStatus=workout.Status;var oldPhase=workout.PlaybackPhase;
        var oldRemaining=workout.RemainingSeconds;var oldFinished=workout.FinishedLocalDate;
        var oldItemStatus=item.Status;
        if(!TrySpend(data,workout,item))return false;
        try
        {
            bool last=workout.CurrentIndex+1>=workout.Items.Count;
            if(!last)
            {
                workout.PlaybackPhase="transition";
                workout.RemainingSeconds=Math.Clamp(item.TransitionAfterSeconds,5,10);
            }
            await persist(last);
            return true;
        }
        catch
        {
            data.RewardProgress=oldProgress;
            data.UnlockedBadgeIds=oldBadges;data.WeeklyGoalAwards=oldWeekly;
            data.MonthlyGoalAwards=oldMonthly;data.MonthlyChallenges=oldChallenges;
            data.RecoveryDates=oldRecovery;
            workout.Status=oldStatus;workout.PlaybackPhase=oldPhase;
            workout.RemainingSeconds=oldRemaining;workout.FinishedLocalDate=oldFinished;
            item.Status=oldItemStatus;
            throw;
        }
    }

    private static T Copy<T>(T value)=>System.Text.Json.JsonSerializer.Deserialize<T>(
        System.Text.Json.JsonSerializer.Serialize(value,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;

    public static void MergeHistory(LocalData restored,LocalData current)
    {
        var receipts=(restored.RewardProgress.PassSpentItemIds??[])
            .Concat(current.RewardProgress.PassSpentItemIds??[]).Distinct().ToList();
        restored.RewardProgress.PassSpentItemIds=receipts.Count==0?null:receipts;
        foreach(var award in current.WeeklyGoalAwards)
            if(!restored.WeeklyGoalAwards.Any(a=>a.WeekMonday==award.WeekMonday))restored.WeeklyGoalAwards.Add(award);
        WorkoutHistoryMerge.Merge(restored,current);

    }
}
