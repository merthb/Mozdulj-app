namespace Mozdulj.Core;

/// <summary>Validates first-run settings and creates an independent user preference snapshot.</summary>
public static class ProfileSetup
{
    /// <summary>Creates initial preferences while preserving the existing user identity and exclusions.</summary>
    /// <remarks>The caller commits onboarding completion and persists the returned preferences.</remarks>
    public static UserPreferences CreatePreferences(LocalData data, ExerciseCatalog catalog, UserPreferences chosen)
    {
        if (data.OnboardingCompleted)
            throw new InvalidOperationException(AppLocalization.Text("Validation006"));
        if (chosen is null || !new[]{5,10,15,20,30}.Contains(chosen.WorkoutMinutes) ||
            chosen.MaximumDifficulty is < 1 or > 3 || chosen.TransitionSeconds is < 5 or > 10 ||
            chosen.WeeklyTargetDays is < 0 or > 7 || !WorkoutDay.ValidBoundary(chosen.DayBoundaryMinutes))
            throw new ArgumentException(AppLocalization.Text("Validation007"),nameof(chosen));
        if (chosen.FocusRegions is null || chosen.PreferredCategories is null ||
            chosen.AvailableEquipment is null || chosen.ExcludedExercises is null)
            throw new ArgumentException(AppLocalization.Text("Validation008"),nameof(chosen));
        var validRegions = RegionTaxonomy.Areas.Select(a=>a.Id).ToHashSet(StringComparer.Ordinal);
        var validCategories = catalog.Categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var validEquipment = catalog.Exercises.SelectMany(x=>x.Equipment).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (chosen.FocusRegions.Any(x=>!validRegions.Contains(x)) ||
            chosen.PreferredCategories.Any(x=>!validCategories.Contains(x)) ||
            chosen.AvailableEquipment.Any(x=>!validEquipment.Contains(x)))
            throw new ArgumentException(AppLocalization.Text("Validation009"),nameof(chosen));
        // Preserve the generated user ID and never share mutable UI list references.
        var previousPreferences = data.Preferences;
        return new UserPreferences
        {
            UserId = previousPreferences.UserId,
            WorkoutMinutes = chosen.WorkoutMinutes,
            MaximumDifficulty = chosen.MaximumDifficulty,
            TransitionSeconds = chosen.TransitionSeconds,
            WeeklyTargetDays = chosen.WeeklyTargetDays,
            DayBoundaryMinutes=chosen.DayBoundaryMinutes,
            DailyReminderEnabled=chosen.DailyReminderEnabled,
            DailyReminderHour=chosen.DailyReminderHour,
            DailyReminderMinute=chosen.DailyReminderMinute,
            CountdownSoundsEnabled=chosen.CountdownSoundsEnabled,
            RelaxationMusicEnabled=chosen.RelaxationMusicEnabled,
            RelaxationAudioFileName=chosen.RelaxationAudioFileName,
            RelaxationPlaylist=chosen.RelaxationPlaylist?.Select(t=>new RelaxationTrack
                {FileName=t.FileName, DisplayName=t.DisplayName}).ToList() ?? [],
            RelaxationMusicSource=chosen.RelaxationMusicSource,
            RelaxationYouTubeMusicPremiumConfirmed=chosen.RelaxationYouTubeMusicPremiumConfirmed,
            RelaxationYouTubeMusicPlaylistUrl=chosen.RelaxationYouTubeMusicPlaylistUrl,
            FocusRegions = chosen.FocusRegions.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            PreferredCategories = chosen.PreferredCategories.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            AvailableEquipment = chosen.AvailableEquipment.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            ExcludedExercises = previousPreferences.ExcludedExercises.ToList()
        };
    }
}
