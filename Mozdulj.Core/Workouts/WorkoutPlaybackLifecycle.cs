namespace Mozdulj.Core;

/// <summary>Transient playback lifecycle state. Never persisted in workouts or backups.
/// The caller controls audio, UI, timer and persistence; this class only tracks continuation eligibility.</summary>
public sealed class WorkoutPlaybackLifecycle
{
    public bool LeftPlayer { get; private set; }
    public bool StandardBackgrounded { get; private set; }
    public bool RecoveryInterrupted { get; private set; }
    public bool RequiresExplicitResume { get; private set; }

    public bool CanContinue(DateOnly startedOn, DateOnly today) =>
        WorkoutDay.CanContinueOpenSession(startedOn, today, LeftPlayer,
            StandardBackgrounded || RecoveryInterrupted || RequiresExplicitResume);

    public void Appear(bool canPause)
    {
        LeftPlayer = false;
        // Some platforms send Appearing instead of Resumed.
        if (canPause && RequiresExplicitResume) StandardBackgrounded = false;
    }

    public void Disappear(bool canPause)
    {
        if (canPause) RequiresExplicitResume = true;
    }

    public void BackgroundStandard()
    {
        StandardBackgrounded = true;
        RequiresExplicitResume = true;
    }

    public void ForegroundStandard() => StandardBackgrounded = false;
    public void ResumeExplicitly() => RequiresExplicitResume = false;
    public void InterruptRecovery() => RecoveryInterrupted = true;
    public void AcknowledgeRecoveryInterruption() => RecoveryInterrupted = false;
    public void Leave() => LeftPlayer = true;
    public void CancelLeave() => LeftPlayer = false;
}
