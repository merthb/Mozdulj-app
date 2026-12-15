namespace Mozdulj.Core;

/// <summary>Validates exercise completion and applies rewards within a rollback-aware transaction.</summary>
public static class WorkoutItemCompletion
{
    /// <summary>Completes the current exercise, awards eligible XP and persists the resulting progress.</summary>
    /// <remarks>The caller supplies historical exercise lookup and persistence; neither requires a platform dependency.</remarks>
    public static async Task<int> CompleteAsync(LocalData data, ExerciseCatalog catalog, Workout workout,
        WorkoutItem item, bool finalize, DateOnly day, Func<string, Exercise?> findExercise, Func<Task> saveAsync)
    {
        if (!WorkoutDay.CanPlay(data,workout,day) || workout.Status!=WorkoutStatuses.InProgress)
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        if(workout.PlaybackPhase!="exercise" || workout.CurrentIndex<0 ||
            workout.CurrentIndex>=workout.Items.Count || !ReferenceEquals(workout.Items[workout.CurrentIndex],item) ||
            item.Status is not (WorkoutItemStatuses.Pending or WorkoutItemStatuses.Completed) || finalize!=(workout.CurrentIndex==workout.Items.Count-1))
            throw new InvalidOperationException(AppLocalization.Text("Validation013"));
        if (!TimedTargets.CanComplete(workout,item) || (item.Measure=="time" && workout.RemainingSeconds!=0))
            throw new InvalidOperationException(AppLocalization.Text("TimeCompleteAll"));
        if(workout.Kind==WorkoutKinds.Recovery && (!RecoveryRoutine.IsValid(workout) || !finalize))
            throw new InvalidOperationException(AppLocalization.Text("Validation013"));

        int xp=0;
        await WorkoutProgressTransaction.RunAsync(data,workout,item,async ()=>
        {
            // Recover an already recorded legacy item without granting it XP twice.
            if(workout.Kind!=WorkoutKinds.Recovery && item.Status!=WorkoutItemStatuses.Completed &&
                !data.Completions.Any(x=>x.ItemId==item.Id))
            {
                var date=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                var already=data.Completions.Where(x=>x.LocalDate==date).Sum(x=>x.Xp);
                xp=Math.Min(10,Math.Max(0,150-already));
                var definition=findExercise(item.ExerciseId);
                data.Completions.Add(new CompletionRecord
                {
                    ItemId=item.Id,WorkoutId=workout.Id,ExerciseId=item.ExerciseId,
                    LocalDate=date,Xp=xp,ActiveSeconds=item.ActiveSeconds,
                    Regions=definition?.Regions.ToList()??[],
                    Equipment=definition?.Equipment.ToList()??[],
                    Category=definition?.Category??item.Category
                });
            }
            item.Status=WorkoutItemStatuses.Completed;
            if(workout.Kind!=WorkoutKinds.Recovery)
            {
                Rewards.ApplyXpMilestones(data);
                Rewards.UnlockAchievements(data,day);
                var monthly=MonthlyChallengePlanner.EnsureMonth(data,catalog,day);
                MonthlyChallengePlanner.UpdateAwards(data,catalog,monthly);
            }
            if(finalize)
            {
                WorkoutCompletion.Finish(data, catalog, workout, day);
                await saveAsync();
            }
            else
            {
                // Commit the resolved item, reward and next phase in the same file write.
                WorkoutProgressTransaction.BeginTransition(workout,item);
                await saveAsync();
            }
        });
        return xp;
    }
}
