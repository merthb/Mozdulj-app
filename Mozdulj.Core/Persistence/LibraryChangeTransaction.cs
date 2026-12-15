namespace Mozdulj.Core;

/// <summary>Rollback for library commands that replace exercise definitions, change entry
/// statuses/exclusions/favorites and rebuild today's unstarted offers. The caller owns
/// the mutation gate. Do not edit existing exercise definitions or workout items in place.</summary>
public static class LibraryChangeTransaction
{
    public static async Task<T> RunAsync<T>(LocalData data,DateOnly day,Func<T> change,Func<Task> persist)
    {
        var revision=data.LibraryRevision;
        var notice=data.CatalogUpgradeNoticePending;
        var entries=data.UserExercises;
        var entryState=entries.Select(e=>(Entry:e,e.Exercise,e.Status,e.CreatedAtUtc,e.ModifiedAtUtc)).ToArray();
        var disabled=data.DisabledBuiltInIds;
        var disabledValues=disabled.ToArray();
        var favorites=data.FavoriteIds;
        var favoriteValues=favorites.ToArray();
        var overrides=data.BuiltInContentOverrides;
        var overrideValues=overrides.ToArray();
        var today=data.Plans.FirstOrDefault(p=>p.Date==day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        var workouts=today?.Workouts;
        var workoutValues=workouts?.ToArray();
        try
        {
            var result=change();
            await persist();
            return result;
        }
        catch
        {
            foreach(var old in entryState)
            {
                old.Entry.Exercise=old.Exercise;
                old.Entry.Status=old.Status;
                old.Entry.CreatedAtUtc=old.CreatedAtUtc;
                old.Entry.ModifiedAtUtc=old.ModifiedAtUtc;
            }
            data.UserExercises=Restore(entries,entryState.Select(e=>e.Entry));
            data.DisabledBuiltInIds=Restore(disabled,disabledValues);
            data.FavoriteIds=Restore(favorites,favoriteValues);
            data.BuiltInContentOverrides=Restore(overrides,overrideValues);
            data.LibraryRevision=revision;
            data.CatalogUpgradeNoticePending=notice;
            if(today is not null && workouts is not null && workoutValues is not null)
                today.Workouts=Restore(workouts,workoutValues);
            throw;
        }
    }

    private static List<T> Restore<T>(List<T> original,IEnumerable<T> values)
    {
        original.Clear();
        original.AddRange(values);
        return original;
    }
}
