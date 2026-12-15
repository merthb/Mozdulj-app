namespace Mozdulj.Core;

/// <summary>Validate and persist a detached restore candidate before publishing it.
/// The caller holds the domain and file-write gates; publish must be synchronous and nonthrowing.</summary>
public static class BackupRestoreTransaction
{
    public static async Task RunAsync(LocalData candidate,ExerciseCatalog installedBase,
        Func<LocalData,Task> persist,Action<LocalData,ExerciseCatalog> publish)
    {
        var catalog=ExerciseLibraryRules.BuildEffectiveCatalog(installedBase,candidate);
        await persist(candidate);
        publish(candidate,catalog);
    }
}
