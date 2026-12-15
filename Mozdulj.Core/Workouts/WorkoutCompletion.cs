namespace Mozdulj.Core;

/// <summary>Applies domain rules for closing a workout and recording its progression effects.</summary>
public static class WorkoutCompletion
{
    /// <summary>Validates and closes a workout, updating recovery dates and earned rewards.</summary>
    /// <remarks>The caller owns persistence and transaction rollback.</remarks>
    public static void Finish(LocalData data, ExerciseCatalog catalog, Workout workout, DateOnly finishedOn)
    {
        if(!WorkoutDay.CanPlay(data,workout,finishedOn) || workout.Status!="in_progress")
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        if (workout.Kind == "recovery")
        {
            var today = finishedOn.ToString("yyyy-MM-dd");
            var saved = data.Plans.FirstOrDefault(x => x.Date == today)?.RecoveryWorkout;
            if (saved is null || saved.Id != workout.Id || !RecoveryRoutine.IsValid(workout) ||
                workout.RemainingSeconds != 0 || workout.Items[0].Status != "completed")
                throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        }
        workout.FinishedLocalDate = finishedOn.ToString("yyyy-MM-dd");
        workout.Status = (workout.Kind=="recovery" ? workout.Items.All(x=>x.Status=="completed") :
            PassRewards.IsFullyResolved(data,workout)) ? "completed"
            : workout.Items.Any(x => x.Status == "completed") ? "partial" : "cancelled";
        if (workout.Kind == "recovery" && workout.Status == "completed")
        {
            var date = finishedOn.ToString("yyyy-MM-dd");
            if (!data.RecoveryDates.Contains(date)) data.RecoveryDates.Add(date);
        }
        else if (workout.Kind != "recovery" && workout.Status is ("completed" or "partial"))
        {
            // Commit active-day effects only once the routine is genuinely closed.
            WeeklyGoalTracker.RecordIfReached(data, finishedOn);
            var month = MonthlyChallengePlanner.EnsureMonth(data, catalog, finishedOn);
            MonthlyChallengePlanner.UpdateAwards(data, catalog, month);
        }
        Rewards.UnlockAchievements(data, finishedOn);
    }
}
