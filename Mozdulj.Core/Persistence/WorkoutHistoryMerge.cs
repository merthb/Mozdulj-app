namespace Mozdulj.Core;

/// <summary>Preserve newer workout progress when restoring an older backup.
/// Existing completion records and paid-skip receipts have already been merged.
/// Keep one standard offer per slot; never create a second playable offer.</summary>
public static class WorkoutHistoryMerge
{
    private static int Rank(Workout w)=>w.Status switch
    {
        WorkoutStatuses.Completed=>4,WorkoutStatuses.Partial=>3,WorkoutStatuses.Cancelled=>2,WorkoutStatuses.InProgress=>1,_=>0
    };
    private static int Resolved(Workout w)=>w.Items.Count(i=>i.Status is WorkoutItemStatuses.Completed or WorkoutItemStatuses.Skipped);
    private static Workout Prefer(Workout restored,Workout current)
    {
        // Finalization is irreversible. Otherwise prefer the more advanced cursor.
        var a=(Rank(restored),Resolved(restored),restored.ActiveSeconds);
        var b=(Rank(current),Resolved(current),current.ActiveSeconds);
        return b.CompareTo(a)>=0?current:restored;
    }
    public static void Merge(LocalData restored,LocalData current)
    {
        var paid=(restored.RewardProgress.PassSpentItemIds??[]).ToHashSet();
        var completed=restored.Completions.Select(c=>c.ItemId).ToHashSet();
        foreach(var livePlan in current.Plans)
        {
            var target=restored.Plans.FirstOrDefault(p=>p.Date==livePlan.Date);
            if(ReferenceEquals(target,livePlan))continue;
            // Every adopted workout (including missing slots and recovery) must be
            // detached from the live data before later restore normalization.
            var plan=System.Text.Json.JsonSerializer.Deserialize<DailyPlan>(
                System.Text.Json.JsonSerializer.Serialize(livePlan,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
            if(target is null){restored.Plans.Add(plan);continue;}
            foreach(var workout in plan.Workouts)
            {
                var idx=target.Workouts.FindIndex(w=>w.Id==workout.Id);
                if(idx<0)idx=target.Workouts.FindIndex(w=>w.Slot==workout.Slot);
                if(idx<0){target.Workouts.Add(workout);continue;}
                var earlier=target.Workouts[idx];
                var chosen=Prefer(earlier,workout);
                if(earlier.Id==workout.Id)
                {
                    var other=ReferenceEquals(chosen,workout)?earlier:workout;
                    // Do not mutate the still-live data if the restore subsequently fails.
                    chosen=System.Text.Json.JsonSerializer.Deserialize<Workout>(
                        System.Text.Json.JsonSerializer.Serialize(chosen,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
                    foreach(var item in chosen.Items)
                    {
                        var old=other.Items.FirstOrDefault(i=>i.Id==item.Id);
                        if(completed.Contains(item.Id) || old?.Status==WorkoutItemStatuses.Completed)item.Status=WorkoutItemStatuses.Completed;
                        else if(paid.Contains(item.Id))item.Status=WorkoutItemStatuses.Skipped;
                        if(old is not null)item.ActiveSeconds=Math.Max(item.ActiveSeconds,old.ActiveSeconds);
                    }
                    chosen.ActiveSeconds=Math.Max(earlier.ActiveSeconds,workout.ActiveSeconds);
                }
                target.Workouts[idx]=chosen;
            }
            if(plan.RecoveryWorkout is not null)
                target.RecoveryWorkout=target.RecoveryWorkout is null?plan.RecoveryWorkout:
                    Prefer(target.RecoveryWorkout,plan.RecoveryWorkout);
        }
    }
}
