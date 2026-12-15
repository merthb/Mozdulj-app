namespace Mozdulj.Core;

/// <summary>Read-only projection of playback state for the presentation layer.
/// No platform dependencies, localization side effects or workout mutations.</summary>
public sealed record WorkoutPlaybackPresentation(
    int CurrentIndex,
    int DisplayIndex,
    bool IsPreparation,
    bool IsTransition,
    bool ShowsCountdown,
    bool ShowsRecoveryGuidance,
    bool ShowsCompletion,
    bool ShowsSkip,
    int ResolvedCount,
    double Progress,
    double RecoveryFraction)
{
    public static WorkoutPlaybackPresentation? Create(Workout workout,int currentIndex)
    {
        if(currentIndex<0 || currentIndex>=workout.Items.Count)return null;
        var preparing=workout.PlaybackPhase==WorkoutPlaybackPhases.Preparation;
        var transition=workout.PlaybackPhase==WorkoutPlaybackPhases.Transition;
        var exercise=workout.PlaybackPhase==WorkoutPlaybackPhases.Exercise;
        if(!preparing && !transition && !exercise)return null;
        if(transition && currentIndex+1>=workout.Items.Count)return null;
        var recovery=workout.Kind==WorkoutKinds.Recovery;
        var item=workout.Items[currentIndex];
        var resolved=workout.Items.Count(i=>i.Status is WorkoutItemStatuses.Completed or WorkoutItemStatuses.Skipped);
        var canResolve=exercise && workout.Status==WorkoutStatuses.InProgress &&
            item.Status==WorkoutItemStatuses.Pending;
        return new(
            currentIndex,
            transition?currentIndex+1:currentIndex,
            preparing,
            transition,
            preparing||transition||item.Measure=="time",
            recovery&&exercise,
            canResolve&&!recovery&&item.Measure=="reps",
            canResolve&&!recovery,
            resolved,
            resolved/(double)workout.Items.Count,
            recovery?Math.Clamp(1-workout.RemainingSeconds/(double)Math.Max(1,workout.EstimatedSeconds),0,1):0);
    }
}
