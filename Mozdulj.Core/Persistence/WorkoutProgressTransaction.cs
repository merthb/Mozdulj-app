namespace Mozdulj.Core;

/// <summary>Rollback only progress fields if a workout write fails, preserving the
/// live workout and item references used by the player. Completion records are append-only.</summary>
public static class WorkoutProgressTransaction
{
    public static void BeginTransition(Workout workout,WorkoutItem item)
    {
        workout.PlaybackPhase=WorkoutPlaybackPhases.Transition;
        workout.RemainingSeconds=Math.Clamp(item.TransitionAfterSeconds,5,10);
    }

    public static Task RunAsync(LocalData data,Workout workout,WorkoutItem? item,Func<Task> operation) =>
        RunAsync<bool>(data,workout,item,async () => { await operation(); return true; });

    public static async Task<T> RunAsync<T>(LocalData data,Workout workout,WorkoutItem? item,Func<Task<T>> operation)
    {
        var progress=Copy(data.RewardProgress);
        var completions=data.Completions.ToList();
        var badges=data.UnlockedBadgeIds.ToList();
        var weekly=data.WeeklyGoalAwards.ToList();
        var monthly=Copy(data.MonthlyGoalAwards);
        var challenges=data.MonthlyChallenges.ToList();
        var recovery=data.RecoveryDates.ToList();
        var status=workout.Status;
        var phase=workout.PlaybackPhase;
        var remaining=workout.RemainingSeconds;
        var finished=workout.FinishedLocalDate;
        var index=workout.CurrentIndex;
        var started=workout.StartedLocalDate;
        var itemStatus=item?.Status;
        var targetIndex=item?.CurrentTimeTargetIndex;
        try { return await operation(); }
        catch
        {
            data.RewardProgress=progress;
            data.Completions=completions;
            data.UnlockedBadgeIds=badges;
            data.WeeklyGoalAwards=weekly;
            data.MonthlyGoalAwards=monthly;
            data.MonthlyChallenges=challenges;
            data.RecoveryDates=recovery;
            workout.Status=status;
            workout.PlaybackPhase=phase;
            workout.RemainingSeconds=remaining;
            workout.FinishedLocalDate=finished;
            workout.CurrentIndex=index;
            workout.StartedLocalDate=started;
            if(item is not null && itemStatus is not null)
            {
                item.Status=itemStatus;
                item.CurrentTimeTargetIndex=targetIndex;
            }
            throw;
        }
    }

    private static T Copy<T>(T value)=>System.Text.Json.JsonSerializer.Deserialize<T>(
        System.Text.Json.JsonSerializer.Serialize(value,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
}
