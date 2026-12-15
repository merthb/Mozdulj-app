namespace Mozdulj.Core;

/// <summary>Enforces exercise library status transitions without changing built-in definitions.</summary>
public static class ExerciseLibraryStatus
{
    /// <summary>Checks that the requested built-in exercise exists.</summary>
    public static void ValidateBuiltIn(ExerciseCatalog catalog, string id)
    {
        if (!catalog.Exercises.Any(e => e.Id == id))
            throw new InvalidOperationException(AppLocalization.Text("Validation019"));
    }

    /// <summary>Updates the user's built-in exercise exclusions.</summary>
    public static void SetBuiltIn(LocalData data, string id, bool enabled)
    {
        data.DisabledBuiltInIds.Remove(id);
        if (!enabled) data.DisabledBuiltInIds.Add(id);
    }

    /// <summary>Finds a custom exercise that has not already been archived.</summary>
    public static UserExerciseEntry FindArchivable(LocalData data, string id) =>
        data.UserExercises.FirstOrDefault(x => x.Exercise.Id == id && x.Status != LibraryStatuses.Archived)
        ?? throw new InvalidOperationException(AppLocalization.Text("Validation024"));

    /// <summary>Archives a custom exercise and removes its favorite marker.</summary>
    public static void Archive(LocalData data, UserExerciseEntry record, string id)
    {
        record.Status = LibraryStatuses.Archived;
        record.ModifiedAtUtc = DateTimeOffset.UtcNow;
        data.FavoriteIds.Remove(id);
    }

    /// <summary>Finds a toggleable custom exercise and validates it before activation.</summary>
    public static UserExerciseEntry FindToggleable(LocalData data, string id, bool enabled)
    {
        var record = data.UserExercises.FirstOrDefault(x => x.Exercise.Id == id && x.Status is
            (LibraryStatuses.Active or LibraryStatuses.Disabled))
            ?? throw new InvalidOperationException(AppLocalization.Text("Validation025"));
        if (enabled)
        {
            var check = ExerciseLibraryRules.ValidateForActivation(record.Exercise);
            if (!check.IsValid) throw new InvalidOperationException(string.Join("\n", check.Errors));
        }
        return record;
    }

    /// <summary>Applies the validated custom exercise status transition.</summary>
    public static void SetCustom(UserExerciseEntry record, bool enabled)
    {
        record.Status = enabled ? LibraryStatuses.Active : LibraryStatuses.Disabled;
        record.ModifiedAtUtc = DateTimeOffset.UtcNow;
    }
}
