namespace Mozdulj.Core;

/// <summary>Validates and applies changes to user-created exercise definitions.</summary>
public static class CustomExerciseEditing
{
    /// <summary>Reject protected IDs before performing any mutation or normalization.</summary>
    public static void RequireCustomId(ExerciseCatalog baseCatalog,string id)
    {
        if(baseCatalog.Exercises.Any(e=>e.Id==id || (e.Supersedes?.Contains(id)??false)))
            throw new InvalidOperationException(AppLocalization.Text("Validation022"));
        if(!id.StartsWith("user-",StringComparison.Ordinal))
            throw new InvalidOperationException(AppLocalization.Text("Validation021"));
    }

    /// <summary>Validate a detached draft, without changing any object owned by the caller.</summary>
    public static Exercise PrepareDraft(ExerciseCatalog baseCatalog,Exercise draft,string status)
    {
        RequireCustomId(baseCatalog,draft.Id);
        var copy=ExerciseLibraryRules.Clone(draft);
        ValidateDraft(baseCatalog,copy,status);
        return copy;
    }

    /// <summary>Canonicalizes repetition targets and validates a draft against library rules.</summary>
    public static void ValidateDraft(ExerciseCatalog baseCatalog, Exercise draft, string status)
    {
        RequireCustomId(baseCatalog,draft.Id);
        if (!RepetitionDirections.TryCanonicalize(draft.RepTargets ?? [],out var canonicalTargets))
            throw new InvalidOperationException(AppLocalization.Text("RepInvalid"));
        draft.RepTargets=canonicalTargets;
        if (draft.TimeTargets is not null && (draft.Measure!="time" || !TimedTargets.IsValid(draft.TargetSeconds,draft.TimeTargets) || draft.EstimatedSeconds<draft.TargetSeconds))
            throw new InvalidOperationException(AppLocalization.Text("TimeTargetsInvalid"));
        if (draft.Regions.Any(r=>!RegionTaxonomy.IsDetail(r)))
            throw new InvalidOperationException(AppLocalization.IsEnglish ? "Choose body parts from the fixed list." : "A testrészeket a fix listából válaszd ki.");
        if (status is not (LibraryStatuses.Draft or LibraryStatuses.Active or LibraryStatuses.Disabled))
            throw new InvalidOperationException(AppLocalization.Text("Validation020"));
        if (status == LibraryStatuses.Active)
        {
            var result=ExerciseLibraryRules.ValidateForActivation(draft);
            if(!result.IsValid) throw new InvalidOperationException(string.Join("\n",result.Errors));
        }
    }

    /// <summary>Stores a validated custom exercise as a new revision without modifying built-in definitions.</summary>
    /// <remarks>The caller must validate the draft and own persistence and rollback.</remarks>
    public static void Save(LocalData data, Exercise draft, string status)
    {
        var existing=data.UserExercises.FirstOrDefault(x=>x.Exercise.Id==draft.Id);
        if (existing?.Status == LibraryStatuses.Archived)
            throw new InvalidOperationException(AppLocalization.Text("Validation023"));
        var value=ExerciseLibraryRules.Clone(draft);
        value.Revision=(existing?.Exercise.Revision ?? 0)+1;
        if(existing == null) data.UserExercises.Add(new UserExerciseEntry
            {Exercise=value,Status=status});
        else { existing.Exercise=value;existing.Status=status;existing.ModifiedAtUtc=DateTimeOffset.UtcNow; }
    }
}
