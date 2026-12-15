namespace Mozdulj.Core;

/// <summary>One-player, one-entry cache for stable instructions. Invalidate on item,
/// definition identity/revision, language, preview mode or snapshot instruction changes.
/// Exercise definitions are not edited during playback; replacements use new references/revisions.</summary>
public sealed class WorkoutInstructionCache
{
    private WorkoutItem? item;
    private Exercise? definition;
    private int? revision;
    private string? language;
    private string? snapshotInstruction;
    private bool preview;
    private WorkoutPlaybackInstructions? value;

    /// <summary>Returns true only when the presentation must be applied again.</summary>
    public bool TryRefresh(WorkoutItem current,Exercise? exercise,bool isPreview,out WorkoutPlaybackInstructions instructions)
    {
        if(value is not null && ReferenceEquals(item,current) && ReferenceEquals(definition,exercise)
            && revision==exercise?.Revision && language==AppLocalization.Language
            && snapshotInstruction==current.Instruction && preview==isPreview)
        {
            instructions=value;
            return false;
        }

        instructions=WorkoutPlaybackText.Instructions(current,exercise,isPreview);
        item=current;
        definition=exercise;
        revision=exercise?.Revision;
        language=AppLocalization.Language;
        snapshotInstruction=current.Instruction;
        preview=isPreview;
        value=instructions;
        return true;
    }
}
