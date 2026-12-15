using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Stores the versioned local profile, workout history and reward state.</summary>
public sealed class LocalData
{
    public int SchemaVersion { get; set; } = 8;
    // Null is omitted from JSON, preserving legacy signed backup payloads.
    public string? ApplicationLanguage { get; set; }
    /// <summary>True after the user explicitly saved the initial preferences. Never reset on ordinary updates.</summary>
    public bool OnboardingCompleted { get; set; }
    /// <summary>Personal corrections to built-in instructions and illustration, never core classification.</summary>
    public List<BuiltInContentOverride> BuiltInContentOverrides { get; set; } = [];
    /// <summary>Last bundled catalog version whose release-level reset policy was applied.</summary>
    public int AppliedBuiltInCatalogVersion { get; set; }
    // Nullable to preserve the serialized payload of pre-v49 signed backups.
    public bool? CatalogUpgradeNoticePending { get; set; }
    public int LibraryRevision { get; set; }
    public List<UserExerciseEntry> UserExercises { get; set; } = [];
    public List<string> DisabledBuiltInIds { get; set; } = [];
    public UserPreferences Preferences { get; set; } = new();
    /// <summary>If changes start tomorrow, today's not-yet-generated plan uses the old settings.</summary>
    public string DeferredTodayDate { get; set; } = "";
    public UserPreferences? DeferredTodayPreferences { get; set; }
    public List<string> FavoriteIds { get; set; } = [];
    public List<DailyPlan> Plans { get; set; } = [];
    public List<CompletionRecord> Completions { get; set; } = [];
    public List<string> RecoveryDates { get; set; } = [];
    /// <summary>A completed weekly target is saved once at the point it is reached.</summary>
    public List<WeeklyGoalAward> WeeklyGoalAwards { get; set; } = [];
    /// <summary>Permanent, once-unlocked achievements. Never removed when a streak resets.</summary>
    public List<string> UnlockedBadgeIds { get; set; } = [];
    /// <summary>Monthly targets are saved once per month and never silently regenerated.</summary>
    public List<MonthlyChallengeSet> MonthlyChallenges { get; set; } = [];
    /// <summary>Highest earned tier per challenge; permanent historical badges.</summary>
    public List<MonthlyGoalAward> MonthlyGoalAwards { get; set; } = [];
    /// <summary>Separate reward inventory: spending a freeze never changes TotalXp.</summary>
    public RewardProgress RewardProgress { get; set; } = new();
}
