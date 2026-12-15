namespace Mozdulj.Core;

/// <summary>Transient playback lifecycle state. Never persisted in workouts or backups.
/// The caller controls audio, UI, timer and persistence; this class only tracks continuation eligibility.</summary>
public sealed class WorkoutPlaybackLifecycle
{
    public bool LeftPlayer { get; private set; }
    public bool StandardBackgrounded { get; private set; }
    public bool RecoveryInterrupted { get; private set; }
    public bool RequiresExplicitResume { get; private set; }

    /// <summary>Changes on interruption, even if a foreground event clears the background flag.</summary>
    public long InterruptionVersion { get; private set; }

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
        if (canPause)
        {
            RequiresExplicitResume = true;
            InterruptionVersion++;
        }
    }

    public void BackgroundStandard()
    {
        StandardBackgrounded = true;
        RequiresExplicitResume = true;
        InterruptionVersion++;
    }

    public void ForegroundStandard() => StandardBackgrounded = false;
    public void ResumeExplicitly() => RequiresExplicitResume = false;

    /// <summary>Do not let a stale asynchronous resume undo a newer interruption.</summary>
    public bool TryResumeExplicitly(long expectedVersion)
    {
        if (expectedVersion != InterruptionVersion || StandardBackgrounded || RecoveryInterrupted || LeftPlayer)
            return false;
        ResumeExplicitly();
        return true;
    }

    public void InterruptRecovery()
    {
        RecoveryInterrupted = true;
        InterruptionVersion++;
    }
    public void AcknowledgeRecoveryInterruption() => RecoveryInterrupted = false;
    public void Leave()
    {
        LeftPlayer = true;
        InterruptionVersion++;
    }
    public void CancelLeave() => LeftPlayer = false;
}
