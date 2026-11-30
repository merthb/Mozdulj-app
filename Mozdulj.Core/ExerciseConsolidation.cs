namespace Mozdulj.Core;

/// <summary>Consolidated built-ins keep their original definitions for old plans,
/// signed backups, editorial overrides and completion history.</summary>
public static class ExerciseConsolidation
{
    public static void Validate(ExerciseCatalog catalog)
    {
        var byId=catalog.Exercises.ToDictionary(e=>e.Id,StringComparer.Ordinal);
        var claimed=new HashSet<string>(StringComparer.Ordinal);
        foreach(var combined in catalog.Exercises.Where(e=>e.Supersedes is not null))
        {
            var ids=combined.Supersedes!;
            var targets=combined.TimeTargets;
            if(ids.Count!=2)
                throw new InvalidDataException("Invalid consolidation: "+combined.Id);
            var originals=new List<Exercise>();
            foreach(var id in ids)
            {
                if(!byId.TryGetValue(id,out var old) || old.Id==combined.Id ||
                    old.Supersedes is not null || !claimed.Add(old.Id) ||
                    old.TimeTargets is not null || old.Phase!=combined.Phase ||
                    old.Category!=combined.Category || old.Difficulty!=combined.Difficulty ||
                    !old.Equipment.ToHashSet(StringComparer.Ordinal).SetEquals(combined.Equipment))
                    throw new InvalidDataException("Invalid legacy exercise in consolidation: "+id);
                originals.Add(old);
            }
            if(targets is not null)
            {
                // Bilateral variants contribute one side each: their durations add.
                if(!TimedTargets.HasBothSides(combined) ||
                    targets is not {Count:2} || targets[0].Code!="right" || targets[1].Code!="left")
                    throw new InvalidDataException("Invalid bilateral consolidation: "+combined.Id);
                for(int i=0;i<originals.Count;i++)
                    if(originals[i].Measure!="time" || originals[i].TargetSeconds!=targets[i].Seconds ||
                        !originals[i].Regions.ToHashSet(StringComparer.Ordinal).SetEquals(combined.Regions))
                        throw new InvalidDataException("Invalid legacy side in consolidation: "+ids[i]);
            }
            else
            {
                // Equivalent complete exercises contribute aliases, not extra
                // workload. Keep one authored dose, never the sum of both.
                var regions=originals.SelectMany(e=>e.Regions).ToHashSet(StringComparer.Ordinal);
                if(!regions.SetEquals(combined.Regions) ||
                    originals.Any(e=>e.Measure!=combined.Measure) ||
                    !originals.Any(e=>e.TargetSeconds==combined.TargetSeconds &&
                        e.EstimatedSeconds==combined.EstimatedSeconds) ||
                    originals.Any(e=>!e.RepTargets.Select(r=>(r.Code,r.Label,r.Count))
                        .SequenceEqual(combined.RepTargets.Select(r=>(r.Code,r.Label,r.Count)))))
                    throw new InvalidDataException("Invalid equivalent exercise consolidation: "+combined.Id);
            }
        }
    }

    /// <summary>Keep the original rows if the user disabled or edited either
    /// legacy exercise. Do not silently overwrite an individual-exercise customization.</summary>
    public static HashSet<string> HiddenIds(ExerciseCatalog baseCatalog,LocalData local)
    {
        var customized=local.BuiltInContentOverrides.Select(p=>p.ExerciseId)
            .Concat(local.DisabledBuiltInIds).ToHashSet(StringComparer.Ordinal);
        var hidden=new HashSet<string>(StringComparer.Ordinal);
        foreach(var combined in baseCatalog.Exercises.Where(e=>e.Supersedes is {Count:2}))
        {
            if(combined.Supersedes!.Any(customized.Contains) &&
                !local.DisabledBuiltInIds.Contains(combined.Id) &&
                !local.BuiltInContentOverrides.Any(p=>p.ExerciseId==combined.Id))
                hidden.Add(combined.Id);
            else hidden.UnionWith(combined.Supersedes!);
        }
        return hidden;
    }

    public static Exercise ForEffectiveCatalog(Exercise exercise,IReadOnlySet<string> hidden)
    {
        if(!hidden.Contains(exercise.Id)) return exercise;
        var copy=ExerciseLibraryRules.Clone(exercise);
        copy.ReviewStatus="withdrawn";
        return copy;
    }

    public static HashSet<string> ProjectIds(ExerciseCatalog effective,IEnumerable<string> storedIds)
    {
        var ids=storedIds.ToHashSet(StringComparer.Ordinal);
        foreach(var e in effective.Exercises.Where(e=>e.Supersedes is {Count:2}))
        {
            if(e.ReviewStatus!="withdrawn" && e.Supersedes!.Any(ids.Contains)) ids.Add(e.Id);
            else if(e.ReviewStatus=="withdrawn" && ids.Contains(e.Id)) ids.UnionWith(e.Supersedes!);
        }
        return ids;
    }

    public static bool IsExcluded(Exercise exercise,IReadOnlyCollection<string> excluded) =>
        excluded.Contains(exercise.Id) || (exercise.Supersedes?.Any(excluded.Contains) ?? false);

    public static void ToggleFavorite(ExerciseCatalog effective,List<string> stored,string id)
    {
        var selected=effective.Exercises.FirstOrDefault(e=>e.Id==id && e.ReviewStatus!="withdrawn");
        var group=(selected?.Supersedes ?? []).Append(id).ToHashSet(StringComparer.Ordinal);
        var parent=effective.Exercises.FirstOrDefault(e=>e.ReviewStatus=="withdrawn" &&
            e.Supersedes is not null && e.Supersedes.Contains(id) && stored.Contains(e.Id));
        if(parent is not null)
        {
            stored.RemoveAll(x=>x==parent.Id || x==id);
            foreach(var other in parent.Supersedes!.Where(x=>x!=id && !stored.Contains(x)))
                stored.Add(other);
        }
        else if(stored.Any(group.Contains)) stored.RemoveAll(group.Contains);
        else stored.Add(id);
    }
}
