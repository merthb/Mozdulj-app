namespace Mozdulj.Core;

/// <summary>Raw editor row; stable direction indices map to the closed vocabulary.</summary>
public sealed record EditorTargetInput(int DirectionIndex,string? Count);

public static class ExerciseEditorValidation
{
    public static IReadOnlyList<RepetitionDirection> TimeDirections { get; } =
        Array.AsReadOnly(RepetitionDirections.Options.Where(d=>d.Id!="each_side").ToArray());

    public static bool TryReadTimeTargets(bool timed,IEnumerable<EditorTargetInput> rows,out List<TimeTarget>? targets)
    {
        targets=null;
        if(!timed)return true;
        var result=new List<TimeTarget>();
        foreach(var row in rows)
        {
            if(row.DirectionIndex<0 || row.DirectionIndex>=TimeDirections.Count ||
                !int.TryParse(row.Count,out var seconds) || seconds is <5 or >3600)
                return false;
            result.Add(new TimeTarget{Code=TimeDirections[row.DirectionIndex].Id,Seconds=seconds});
        }
        if(result.Sum(t=>(long)t.Seconds)>3600)return false;
        // An empty target list is permitted for an incomplete draft, not activation.
        if(result.Count>0)targets=result;
        return true;
    }

    public static bool TryReadRepTargets(bool repetitions,IEnumerable<EditorTargetInput> rows,out List<RepTarget> targets)
    {
        targets=[];
        if(!repetitions)return true;
        var result=new List<RepTarget>();
        foreach(var row in rows)
        {
            if(row.DirectionIndex<0 || row.DirectionIndex>=RepetitionDirections.Options.Count ||
                !int.TryParse(row.Count,out var count) || count is <1 or >200)
                return false;
            result.Add(RepetitionDirections.Create(RepetitionDirections.Options[row.DirectionIndex].Id,count));
        }
        targets=result;
        return true;
    }

    public static bool HasMatchingDetails(IEnumerable<string> areas,IReadOnlyCollection<string> details,bool hasLegacyDetails)
    {
        var derived=RegionTaxonomy.AreaIds(details);
        return areas.All(derived.Contains) && (!hasLegacyDetails || details.Count>0);
    }

    /// <summary>Choose the first relevant editor section after failed activation validation.</summary>
    public static int FirstInvalidStep(Exercise draft)
    {
        if(!ExerciseLanguage.HasName(draft) || !ExerciseLibraryRules.Categories.Contains(draft.Category) ||
            draft.Regions.Count==0)return 0;
        if(!ExerciseLibraryRules.Phases.Contains(draft.Phase) || !ExerciseDemand.ValidCue(draft.DemandCue) ||
            draft.EstimatedSeconds is <5 or >3600 || draft.Measure is not ("time" or "reps") ||
            (draft.Measure=="reps" && (draft.RepTargets.Count==0 || draft.RepTargets.Any(r=>r.Count is <1 or >200 || string.IsNullOrWhiteSpace(r.Label)) || draft.TargetSeconds.HasValue || draft.TimeTargets is not null)) ||
            (draft.Measure=="time" && (!TimedTargets.IsValid(draft.TargetSeconds,draft.TimeTargets) ||
                draft.RepTargets.Count>0 || (draft.TimeTargets is not null && draft.EstimatedSeconds<draft.TargetSeconds))) ||
            draft.Equipment.Any(string.IsNullOrWhiteSpace))return 1;
        if(!ExerciseLanguage.HasInstructions(draft))return 2;
        return 3;
    }
}
