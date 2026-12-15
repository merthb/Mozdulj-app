namespace Mozdulj.Core;

/// <summary>Resolves workout-specific preferences and mandatory exercise eligibility without platform dependencies.</summary>
public static class WorkoutPreferenceSnapshot
{
    /// <summary>Resolves the saved workout settings against the applicable daily preferences.</summary>
    public static UserPreferences Resolve(LocalData data, Workout workout, DateOnly day)
    {
        var today=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var p=data.DeferredTodayDate==today && data.DeferredTodayPreferences is not null
            ? data.DeferredTodayPreferences : data.Preferences;
        return new UserPreferences
        {
            UserId=p.UserId,
            WorkoutMinutes=workout.TargetMinutes>0?workout.TargetMinutes:p.WorkoutMinutes,
            MaximumDifficulty=3,
            TransitionSeconds=workout.TransitionSeconds>0?workout.TransitionSeconds:p.TransitionSeconds,
            AvailableEquipment=workout.TargetMinutes>0?workout.AvailableEquipmentAtGeneration.ToList():p.AvailableEquipment.ToList(),
            FocusRegions=p.FocusRegions.ToList(),PreferredCategories=p.PreferredCategories.ToList(),
            ExcludedExercises=p.ExcludedExercises.ToList(),
            WeeklyTargetDays=p.WeeklyTargetDays,
            DayBoundaryMinutes=p.DayBoundaryMinutes,
            RelaxationAudioFileName=p.RelaxationAudioFileName,
            RelaxationPlaylist=p.RelaxationPlaylist?.Select(t=>new RelaxationTrack
                {FileName=t.FileName,DisplayName=t.DisplayName}).ToList() ?? [],
            RelaxationMusicSource=p.RelaxationMusicSource,
            RelaxationYouTubeMusicPremiumConfirmed=p.RelaxationYouTubeMusicPremiumConfirmed,
            RelaxationYouTubeMusicPlaylistUrl=p.RelaxationYouTubeMusicPlaylistUrl
        };
    }
    /// <summary>Returns the mandatory exercise limit for the resolved workout settings.</summary>
    public static int MaximumMandatoryExercisesFor(LocalData data, Workout workout, DateOnly day) =>
        PlanGenerator.MaxRequiredCount(Resolve(data, workout, day));

    /// <summary>Returns exercises eligible for mandatory selection under the saved workout settings.</summary>
    public static IReadOnlyList<Exercise> EligibleMandatoryExercises(LocalData data, ExerciseCatalog catalog, Workout workout, DateOnly day)
    {
        var p=Resolve(data, workout, day);
        return catalog.Exercises.Where(e=>e.ReviewStatus!="withdrawn" &&
            !ExerciseConsolidation.IsExcluded(e,p.ExcludedExercises) &&
            (workout.FocusAreaIds is not { Count: > 0 } focus || WorkoutFocus.Includes(e,focus)) &&
            e.Equipment.All(p.AvailableEquipment.Contains)).ToList();
    }
}
