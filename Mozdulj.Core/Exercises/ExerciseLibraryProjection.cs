using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Projects the visible exercise library and builds its portable export.</summary>
public static class ExerciseLibraryProjection
{
    /// <summary>Enumerates visible built-in and custom exercises with their library status.</summary>
    public static IEnumerable<(Exercise Exercise, bool BuiltIn, string Status)> Items(ExerciseCatalog baseCatalog, LocalData data)
    {
        var disabled = data.DisabledBuiltInIds.ToHashSet(StringComparer.Ordinal);
        var hidden = ExerciseConsolidation.HiddenIds(baseCatalog,data);
        foreach(var exercise in baseCatalog.Exercises.Where(e=>!hidden.Contains(e.Id)))
        {
            yield return (exercise,true,
                disabled.Contains(exercise.Id) ? LibraryStatuses.Disabled : LibraryStatuses.Active);
        }
        foreach(var entry in data.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
            yield return (entry.Exercise,false,entry.Status);
    }

    /// <summary>Serializes the validated library package as UTF-8 JSON.</summary>
    public static byte[] Export(ExerciseCatalog baseCatalog, LocalData data)
    {
        var package=new ExerciseLibraryPackage
        {
            BuiltInCatalogVersion=baseCatalog.CatalogVersion,
            BuiltInSnapshot=baseCatalog.Exercises,
            DisabledBuiltInIds=data.DisabledBuiltInIds.ToList(),
            BuiltInContentOverrides=[],
            UserExercises=data.UserExercises.Select(x=>new UserExerciseEntry
            {
                Exercise=ExerciseLibraryRules.Clone(x.Exercise),Status=x.Status,
                CreatedAtUtc=x.CreatedAtUtc,ModifiedAtUtc=x.ModifiedAtUtc
            }).ToList()
        };
        ExerciseLibraryRules.ValidateLibraryPackage(package,baseCatalog);
        var json=JsonSerializer.Serialize(package,CatalogCodec.JsonOptions);
        return System.Text.Encoding.UTF8.GetBytes(json);
    }
}
