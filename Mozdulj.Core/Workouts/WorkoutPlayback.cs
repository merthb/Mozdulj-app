namespace Mozdulj.Core;

/// <summary>Platform-independent playback transitions. Persistence and audio remain caller responsibilities.</summary>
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
