using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Reads, validates and applies portable exercise libraries without platform dependencies.</summary>
public static class ExerciseLibraryImport
{
    /// <summary>Reads a size-limited library stream, migrates legacy formats and validates imported exercises.</summary>
    public static async Task<(ExerciseLibraryPackage Package, bool DiscardedLegacyOverrides)> ReadAsync(
        Stream input, ExerciseCatalog baseCatalog, LocalData data, string mode)
    {
        if(mode is not ("append" or "merge" or "replace"))
            throw new InvalidOperationException(AppLocalization.Text("Validation026"));
        using var memory=new MemoryStream();
        var buffer=new byte[81920];int length;
        while((length=await input.ReadAsync(buffer.AsMemory()))!=0)
        {
            if(memory.Length+length>CatalogCodec.MaximumCatalogBytes)
                throw new InvalidDataException(AppLocalization.Text("Validation027"));
            await memory.WriteAsync(buffer.AsMemory(0,length));
        }
        var json=System.Text.Encoding.UTF8.GetString(memory.ToArray());
        ExerciseLibraryPackage package;
        using(var root=JsonDocument.Parse(json))
        {
            if(root.RootElement.TryGetProperty("format",out _))
                package=JsonSerializer.Deserialize<ExerciseLibraryPackage>(json,CatalogCodec.JsonOptions)
                    ?? throw new InvalidDataException(AppLocalization.Text("Validation028"));
            else
            {
                // Legacy v3 catalog: existing built-in IDs are ignored, imported new IDs
                // are converted to user IDs. This never mutates a protected definition.
                var legacy=CatalogCodec.Parse(json);
                var known=baseCatalog.Exercises.Select(x=>x.Id).Concat(CatalogArchiveMigration.Aliases(baseCatalog).Keys).ToHashSet(StringComparer.Ordinal);
                package=new ExerciseLibraryPackage
                {
                    BuiltInCatalogVersion=baseCatalog.CatalogVersion,
                    BuiltInSnapshot=baseCatalog.Exercises,
                    DisabledBuiltInIds=data.DisabledBuiltInIds.ToList(),
                    UserExercises=legacy.Exercises.Where(e=>!known.Contains(e.Id) && e.Supersedes is null).Select(e=>
                    {
                        var copy=ExerciseLibraryRules.Clone(e);
                        copy.Id=copy.Id.StartsWith("user-",StringComparison.Ordinal)?copy.Id:"user-"+copy.Id;
                        return new UserExerciseEntry { Exercise=copy,Status=LibraryStatuses.Active };
                    }).ToList()
                };
            }
        }
        var discardedLegacyOverrides=CatalogArchiveMigration.UpgradePackage(baseCatalog,package);
        ExerciseLibraryRules.ValidateLibraryPackage(package,baseCatalog);
        foreach(var entry in package.UserExercises)
        {
            if (!RepetitionDirections.TryCanonicalize(entry.Exercise.RepTargets,out var canonicalTargets))
                throw new InvalidDataException(AppLocalization.Format("RepImportInvalid",entry.Exercise.DisplayName));
            entry.Exercise.RepTargets=canonicalTargets;
            var e=entry.Exercise;
            if(e.TimeTargets is not null && (e.Measure!="time" || !TimedTargets.IsValid(e.TargetSeconds,e.TimeTargets) || e.EstimatedSeconds<e.TargetSeconds))
                throw new InvalidDataException(AppLocalization.Text("TimeTargetsInvalid"));
        }
        if (package.UserExercises.Any(x=>x.Exercise.Regions.Any(r=>!RegionTaxonomy.IsDetail(r))))
            throw new InvalidDataException(AppLocalization.IsEnglish ? "The imported library contains unsupported body parts." : "Az importált gyakorlattár nem támogatott testrészeket tartalmaz.");
        return (package, discardedLegacyOverrides);
    }

    /// <summary>Applies a validated package using append, merge or replace semantics.</summary>
    /// <remarks>The caller owns persistence and rollback.</remarks>
    public static void Apply(LocalData data, ExerciseLibraryPackage package, string mode, bool discardedLegacyOverrides)
    {
        if(discardedLegacyOverrides) data.CatalogUpgradeNoticePending=true;
        if(mode=="replace")
        {
            foreach(var existing in data.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
            {
                existing.Status=LibraryStatuses.Archived;
                existing.ModifiedAtUtc=DateTimeOffset.UtcNow;
            }
        }
        var local=data.UserExercises.ToDictionary(x=>x.Exercise.Id,StringComparer.Ordinal);
        foreach(var imported in package.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
        {
            if(local.TryGetValue(imported.Exercise.Id,out var old))
            {
                if(mode=="append") continue;
                old.Exercise=ExerciseLibraryRules.Clone(imported.Exercise);
                old.Status=imported.Status;
                old.ModifiedAtUtc=DateTimeOffset.UtcNow;
            }
            else data.UserExercises.Add(new UserExerciseEntry
            {
                Exercise=ExerciseLibraryRules.Clone(imported.Exercise),Status=imported.Status,
                CreatedAtUtc=imported.CreatedAtUtc,ModifiedAtUtc=imported.ModifiedAtUtc
            });
        }
        if(mode=="replace" || mode=="merge")
            data.DisabledBuiltInIds=package.DisabledBuiltInIds.ToList();
        else
            data.DisabledBuiltInIds=data.DisabledBuiltInIds.Union(package.DisabledBuiltInIds).ToList();
        data.BuiltInContentOverrides.Clear();
    }
}
