namespace Mozdulj.Core;

/// <summary>Restores editable workout fields and original item references when an edit or its persistence fails.</summary>
public static class WorkoutEditTransaction
{
    /// <summary>Runs a planned-workout edit and saves it, restoring the original draft on failure.</summary>
    public static async Task<T> RunAsync<T>(Workout workout, Func<T> edit, Func<Task> save)
    {
        var items = workout.Items;
        var transitions = items.Select(item => (Item: item, Seconds: item.TransitionAfterSeconds)).ToArray();
        var focus = workout.FocusAreaIds;
        var title = workout.Title;
        var description = workout.Description;
        var theme = workout.Theme;
        var note = workout.PlanningNote;
        var minutes = workout.TargetMinutes;
        var difficulty = workout.MaximumDifficulty;
        var gap = workout.TransitionSeconds;
        var equipment = workout.AvailableEquipmentAtGeneration;
        var removed = workout.ManuallyRemovedCount;
        var index = workout.CurrentIndex;
        var remaining = workout.RemainingSeconds;
        try
        {
            var result = edit();
            await save();
            return result;
        }
        catch
        {
            workout.Items = items;
            foreach (var entry in transitions)
                entry.Item.TransitionAfterSeconds = entry.Seconds;
            workout.FocusAreaIds = focus;
            workout.Title = title;
            workout.Description = description;
            workout.Theme = theme;
            workout.PlanningNote = note;
            workout.TargetMinutes = minutes;
            workout.MaximumDifficulty = difficulty;
            workout.TransitionSeconds = gap;
            workout.AvailableEquipmentAtGeneration = equipment;
            workout.ManuallyRemovedCount = removed;
            workout.CurrentIndex = index;
            workout.RemainingSeconds = remaining;
            throw;
        }
    }

    /// <summary>Runs an edit without a return value using the same rollback boundary.</summary>
    public static Task RunAsync(Workout workout, Action edit, Func<Task> save) =>
        RunAsync(workout, () => { edit(); return true; }, save);
}
