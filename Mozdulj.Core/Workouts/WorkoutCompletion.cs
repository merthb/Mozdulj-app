namespace Mozdulj.Core;

/// <summary>Applies domain rules for closing a workout and recording its progression effects.</summary>
public static class WorkoutCompletion
{
    /// <summary>Validates and closes a workout, updating recovery dates and earned rewards.</summary>
    /// <remarks>The caller owns persistence and transaction rollback.</remarks>
    public static void Finish(LocalData data, ExerciseCatalog catalog, Workout workout, DateOnly finishedOn)
    {
        if(!WorkoutDay.CanPlay(data,workout,finishedOn) || workout.Status!=WorkoutStatuses.InProgress)
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        if (workout.Kind == WorkoutKinds.Recovery)
        {
            var today = finishedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            var saved = data.Plans.FirstOrDefault(x => x.Date == today)?.RecoveryWorkout;
            if (saved is null || saved.Id != workout.Id || !RecoveryRoutine.IsValid(workout) ||
                workout.RemainingSeconds != 0 || workout.Items[0].Status != WorkoutItemStatuses.Completed)
                throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        }
        workout.FinishedLocalDate = finishedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        workout.Status = (workout.Kind==WorkoutKinds.Recovery ? workout.Items.All(x=>x.Status==WorkoutItemStatuses.Completed) :
            PassRewards.IsFullyResolved(data,workout)) ? WorkoutStatuses.Completed
            : workout.Items.Any(x => x.Status == WorkoutItemStatuses.Completed) ? WorkoutStatuses.Partial : WorkoutStatuses.Cancelled;
        if (workout.Kind == WorkoutKinds.Recovery && workout.Status == WorkoutStatuses.Completed)
        {
            var date = finishedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (!data.RecoveryDates.Contains(date)) data.RecoveryDates.Add(date);
        }
        else if (workout.Kind != WorkoutKinds.Recovery && workout.Status == WorkoutStatuses.Completed)
        {
            // Commit active-day effects only once the routine is genuinely closed.
            WeeklyGoalTracker.RecordIfReached(data, finishedOn);
            var month = MonthlyChallengePlanner.EnsureMonth(data, catalog, finishedOn);
            MonthlyChallengePlanner.UpdateAwards(data, catalog, month);
        }
        Rewards.UnlockAchievements(data, finishedOn);
    }
}
