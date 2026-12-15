namespace Mozdulj.Core;

/// <summary>
/// Egyetlen, folyamatos, tízperces, teljes testre és elmére irányuló relaxáció.
/// NINCS szakaszváltás, átvezetési idő, feladatcsere vagy kihagyás.
/// A használó természetesen lélegezhet, szabadon választhat kényelmes testhelyzetet.
/// </summary>
public static class RecoveryRoutine
{
    public const int TotalSeconds = 600;
    // V5 AAC duration: 628.475 s. Round up so the final spoken words play fully.
    public const int GuidedSeconds = 629;
    public const string GuidedAuthor = "Székesvári Melinda";
    public const string GuidedAsset = "audio/vezetett_relaxacio_szekesvari_melinda.m4a";

    // A recovery session is continuous in all audio modes and languages.
    public static bool CanPause(Workout workout) => workout.Kind!="recovery";

    public static bool IsGuided(Workout workout) => workout.Kind=="recovery" &&
        workout.Items.Count==1 && workout.Items[0].TargetSeconds==GuidedSeconds;
    public static int DurationFor(UserPreferences prefs,string? language) =>
        RelaxationAudioReferences.PlaybackSource(prefs,language)==RelaxationAudioReferences.BuiltIn
            ? GuidedSeconds : TotalSeconds;
    public static string DisplayTitle(Workout? workout,UserPreferences prefs,string? language)
    {
        bool guided=workout is not null ? IsGuided(workout) : DurationFor(prefs,language)==GuidedSeconds;
        return guided && AppLanguage.Effective(language)=="hu"
            ? AppLocalization.Text("GuidedRelaxationTitle")+" – "+GuidedAuthor
            : AppLocalization.Text("RelaxationTitle");
    }
    public static string DisplayDuration(int seconds) => $"{seconds/60}:{seconds%60:00}";
    public const string ExerciseId = "recovery:continuous-whole-body";
    public const string Guidance =
        "Feküdj le vagy ülj megtámasztva. " +
        "Engedd el fokozatosan az izmaid feszülését, és lélegezz természetesen. " +
        "Ha elkalandozik a figyelmed, finoman térj vissza a légzésedhez.";

    public static Workout Create(DateOnly day, bool guided=false)
    {
        int seconds=guided?GuidedSeconds:TotalSeconds;
        var workout = new Workout
        {
            Kind = "recovery",
            Slot = 0,
            Theme = "testi és mentális ellazulás",
            Title = guided ? "Vezetett relaxáció" : "10 perc teljes testes relaxáció",
            Description = guided ? "Vezetett relaxáció, egyetlen megszakítás nélküli szakaszban." : "Tíz perc nyugalom, egyetlen megszakítás nélküli szakaszban.",
            TargetMinutes = 10,
            TransitionSeconds = 0,
            PlanningNote = "A relaxáció nem szüneteltethető. Idő előtti kilépéskor elölről indul.",
            Items =
            [
                new WorkoutItem
                {
                    ExerciseId = ExerciseId,
                    Name = "Teljes test és elme ellazítása",
                    Category = "relaxáció",
                    Phase = "recovery",
                    Measure = "time",
                    TargetSeconds = seconds,
                    EstimatedSeconds = seconds,
                    TransitionAfterSeconds = 0,
                    Instruction = Guidance
                }
            ]
        };
        if (!IsValid(workout)) throw new InvalidOperationException(AppLocalization.Text("Validation115"));
        return workout;
    }

    /// <summary>A replay is deliberately detached from persisted daily history.</summary>
    public static Workout CreateReplay(Workout completed,DateOnly day,bool guided)
    {
        if(!IsValid(completed) || completed.Status!="completed")
            throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        return Create(day,guided);
    }

    /// <summary>Never carry interrupted recovery progress over to the next attempt.</summary>
    public static void Restart(Workout workout)
    {
        if (workout.Kind != "recovery" || workout.Status == "completed") return;
        workout.Status = "planned";
        workout.CurrentIndex = 0;
        workout.RemainingSeconds = workout.Items[0].TargetSeconds ?? TotalSeconds;
        workout.PlaybackPhase = "exercise";
        workout.ActiveSeconds = 0;
        workout.StartedLocalDate = "";
        workout.FinishedLocalDate = "";
        foreach (var item in workout.Items)
        {
            item.Status = "pending";
            item.ActiveSeconds = 0;
        }
    }

    /// <summary>Restart under the caller's mutation gate. Completed sessions stay intact.
    /// On write failure retain the reset in memory: an interruption cannot be undone.</summary>
    public static async Task RestartAndSaveAsync(Workout workout,Func<Task> persist)
    {
        if(workout.Kind!=WorkoutKinds.Recovery || workout.Status==WorkoutStatuses.Completed)return;
        Restart(workout);
        await persist();
    }

    public static bool IsValid(Workout? workout)
    {
        if (workout is null || workout.Kind != "recovery" || workout.Items.Count != 1 ||
            workout.TargetMinutes != 10 || workout.EstimatedSeconds is not (TotalSeconds or GuidedSeconds) ||
            workout.TransitionSeconds != 0) return false;
        var item = workout.Items[0];
        return item.ExerciseId == ExerciseId && item.Phase == "recovery" &&
               item.Category == "relaxáció" && item.Measure == "time" &&
               item.TargetSeconds == workout.EstimatedSeconds && item.TimeTargets is null && item.EstimatedSeconds == workout.EstimatedSeconds &&
               item.TransitionAfterSeconds == 0 && !string.IsNullOrWhiteSpace(item.Instruction);
    }

    /// <summary>
    /// A korábbi, hatrészes kísérleti v0.8 relaxációt egységesítjük;
    /// a lezárt jóváírás és az ID megmarad, a megszakított alkalom elölről indul.
    /// </summary>
    public static Workout? MigrateLegacy(Workout old, DateOnly day)
    {
        if (old.Kind != "recovery" || old.Items.Count != 6 ||
            old.Items.Any(x => !x.ExerciseId.StartsWith("recovery:", StringComparison.Ordinal))) return null;
        var replacement = Create(day);
        replacement.Id = old.Id;
        replacement.Status = old.Status;
        if (old.Status == "completed")
        {
            replacement.Items[0].Status = "completed";
            replacement.CurrentIndex = 1;
            replacement.RemainingSeconds = 0;
            return replacement;
        }
        if (old.Status == "planned") return replacement;
        // Under the uninterrupted rule an old, unfinished session also restarts.
        Restart(replacement);
        return replacement;
    }
}
