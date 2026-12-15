namespace Mozdulj.Core;

/// <summary>Platform-independent playback transitions. Persistence and audio remain caller responsibilities.</summary>
public enum PlaybackTickKind
{
    Ignored,
    Repetitions,
    Countdown
}

public static class WorkoutPlayback
{
    /// <summary>Initialize a planned session without resetting an already started session.</summary>
    public static bool TryStart(Workout workout, DateOnly sessionDay)
    {
        if (workout.Status != WorkoutStatuses.Planned || workout.Items.Count == 0) return false;
        workout.Status = WorkoutStatuses.InProgress;
        workout.StartedLocalDate = sessionDay.ToString("yyyy-MM-dd");
        var recovery = workout.Kind == WorkoutKinds.Recovery;
        workout.PlaybackPhase = recovery ? WorkoutPlaybackPhases.Exercise : WorkoutPlaybackPhases.Preparation;
        if (recovery)
            TimedTargets.Start(workout, workout.Items[0]);
        else
            workout.RemainingSeconds = 5;
        return true;
    }

    /// <summary>Account for one active callback. Lifecycle and pause checks belong to the caller.
    /// Recovery uses a monotonic elapsed time when supplied, rather than counting delayed callbacks.</summary>
    public static PlaybackTickKind Tick(Workout workout, int itemIndex, int? recoveryElapsedSeconds = null)
    {
        if (workout.Status != WorkoutStatuses.InProgress || itemIndex < 0 || itemIndex >= workout.Items.Count)
            return PlaybackTickKind.Ignored;

        var phase = workout.PlaybackPhase;
        if (phase is not (WorkoutPlaybackPhases.Preparation or WorkoutPlaybackPhases.Transition or WorkoutPlaybackPhases.Exercise))
            return PlaybackTickKind.Ignored;

        var item = workout.Items[itemIndex];
        if (phase != WorkoutPlaybackPhases.Preparation) workout.ActiveSeconds++;
        if (phase == WorkoutPlaybackPhases.Exercise) item.ActiveSeconds++;

        if (phase == WorkoutPlaybackPhases.Exercise && item.Measure != "time")
            return PlaybackTickKind.Repetitions;

        workout.RemainingSeconds = workout.Kind == WorkoutKinds.Recovery && recoveryElapsedSeconds.HasValue
            ? Math.Max(0, (workout.Items[0].TargetSeconds ?? RecoveryRoutine.TotalSeconds) - Math.Max(0, recoveryElapsedSeconds.Value))
            : Math.Max(0, workout.RemainingSeconds - 1);
        return PlaybackTickKind.Countdown;
    }

    /// <summary>Advance an expired preparation or transition timer to its exercise.</summary>
    public static bool TryEnterExercise(Workout workout)
    {
        if (workout.Status != WorkoutStatuses.InProgress || workout.RemainingSeconds != 0)
            return false;
        var index = workout.CurrentIndex;
        if (index < 0 || index >= workout.Items.Count) return false;
        if (workout.PlaybackPhase == WorkoutPlaybackPhases.Transition) index++;
        else if (workout.PlaybackPhase != WorkoutPlaybackPhases.Preparation) return false;
        if (index < 0 || index >= workout.Items.Count) return false;
        workout.CurrentIndex = index;
        workout.PlaybackPhase = WorkoutPlaybackPhases.Exercise;
        TimedTargets.Start(workout, workout.Items[index]);
        return true;
    }
}
