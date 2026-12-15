namespace Mozdulj.Core;

/// <summary>Persistence boundary for application state. The caller serializes mutations
/// and writes, and owns the publication of a successfully persisted candidate.</summary>
public interface IAppStateStore
{
    Task<string> ReadBundledCatalogAsync();
    Task<string> ReadBundledArchiveAsync();
    Task<ExerciseCatalog> LoadCatalogAsync(string bundledJson,int bundledVersion);
    Task<(LocalData Data,bool ReadFromBackup)> LoadUserAsync(LocalData fallback);
    bool UserFileExists { get; }
    Task SaveUserAsync(LocalData data,bool preserveRecoveryCopy=false);
    Task<byte[]> GetBackupKeyAsync();
    AudioRestoreCheck ReconcileAudio(UserPreferences preferences);
}
