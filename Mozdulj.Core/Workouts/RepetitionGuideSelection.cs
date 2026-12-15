namespace Mozdulj.Core;

/// <summary>Transient, display-only direction selection. Never changes workout progress or rewards.</summary>
public sealed class RepetitionGuideSelection
{
    private string? itemId;
    private int startedAt;

    public IReadOnlyList<RepGuideTarget> Targets { get; private set; } = Array.Empty<RepGuideTarget>();
    public int SelectedIndex { get; private set; } = -1;

    /// <summary>Refresh picker choices once per workout item and reset the illustrative animation.</summary>
    public bool Synchronize(WorkoutItem item)
    {
        if(item.Measure!="reps" || itemId==item.Id)return false;
        itemId=item.Id;
        Targets=Rig3DMovement.RepetitionGuideTargets(item).AsReadOnly();
        SelectedIndex=Targets.Count>0?0:-1;
        startedAt=item.ActiveSeconds;
        return true;
    }

    public bool TrySelect(WorkoutItem item,int index)
    {
        if(item.Measure!="reps" || itemId!=item.Id || index<0 || index>=Targets.Count)return false;
        SelectedIndex=index;
        startedAt=item.ActiveSeconds;
        return true;
    }

    public WorkoutGuideTiming? Timing(Workout workout,WorkoutItem item,bool paused)
    {
        if(itemId!=item.Id || SelectedIndex<0 || SelectedIndex>=Targets.Count)return null;
        return Rig3DMovement.ForRepetitionWorkout(workout,item,Targets[SelectedIndex],startedAt,paused);
    }
}
