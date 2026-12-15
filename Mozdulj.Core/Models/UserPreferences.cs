using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Stores user-selected workout, reminder and relaxation settings.</summary>
public sealed class UserPreferences
{
    public string UserId { get; set; } = Guid.NewGuid().ToString("N");
    // Optional; omit when unset to preserve legacy signed backup payloads.
    public string? Nickname { get; set; }
    public int WorkoutMinutes { get; set; } = 10;
    public int TransitionSeconds { get; set; } = 7;
    public int MaximumDifficulty { get; set; } = 1;
    /// <summary>Optional motivational goal: zero is disabled, 1–7 active days is enabled.</summary>
    public int WeeklyTargetDays { get; set; } = 0;
    /// <summary>Minutes after local midnight, 0–180. Null means midnight and preserves old backup signatures.</summary>
    public int? DayBoundaryMinutes { get; set; }
    /// <summary>Optional daily local notification, user opt-in.</summary>
    public bool DailyReminderEnabled { get; set; }
    public int DailyReminderHour { get; set; } = 19;
    public int DailyReminderMinute { get; set; }
    public bool CountdownSoundsEnabled { get; set; } = true;
    public bool RelaxationMusicEnabled { get; set; } = true;
    /// <summary>App-private audio file chosen from Android document picker. Empty uses bundled music.</summary>
    public string RelaxationAudioFileName { get; set; } = ""; // Legacy single-file choice.
    /// <summary>Ordered, device-local relaxation tracks. Repeats until the 10-minute timer ends.</summary>
    public List<RelaxationTrack> RelaxationPlaylist { get; set; } = [];
    /// <summary>built_in, local (own files), or youtube_music. Legacy local-with-empty-list means built_in.</summary>
    public string RelaxationMusicSource { get; set; } = "local";
    /// <summary>Self-confirmed Premium access, not verifiable through YouTube Music.</summary>
    public bool RelaxationYouTubeMusicPremiumConfirmed { get; set; }
    public string RelaxationYouTubeMusicPlaylistUrl { get; set; } = "";
    public List<string> FocusRegions { get; set; } = ["back", "pelvis_hip", "lower_back", "abdomen"];
    public List<string> PreferredCategories { get; set; } = ["mobilizálás", "nyújtás", "erősítés"];
    public List<string> AvailableEquipment { get; set; } = [];
    public List<string> ExcludedExercises { get; set; } = [];
}
