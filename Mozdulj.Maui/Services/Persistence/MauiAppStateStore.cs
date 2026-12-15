using System.Text.Json;
using Microsoft.Maui.Storage;
using Mozdulj.Core;

namespace Mozdulj.Maui.Services;

/// <summary>Device-local implementation of application persistence. Existing filenames,
/// backup signing key and serialization settings are intentionally unchanged.</summary>
public sealed class MauiAppStateStore : IAppStateStore
{
    private string CatalogPath=>Path.Combine(FileSystem.Current.AppDataDirectory,"exercises.catalog.json");
    private string UserPath=>Path.Combine(FileSystem.Current.AppDataDirectory,"user-data.json");
    public bool UserFileExists=>File.Exists(UserPath);
    public Task<string> ReadBundledCatalogAsync()=>ReadAssetAsync("exercises.catalog.json");
    public Task<string> ReadBundledArchiveAsync()=>ReadAssetAsync("exercises.archive.json");

    private static async Task<string> ReadAssetAsync(string name)
    {
        using var stream=await FileSystem.Current.OpenAppPackageFileAsync(name);
        using var reader=new StreamReader(stream);
        return await reader.ReadToEndAsync();
    }

    public Task<ExerciseCatalog> LoadCatalogAsync(string bundledJson,int bundledVersion)=>
        LocalCatalogStore.LoadAsync(CatalogPath,bundledJson,bundledVersion);

    public Task<(LocalData Data,bool ReadFromBackup)> LoadUserAsync(LocalData fallback)=>
        LocalUserStore.LoadAsync(UserPath,fallback);

    public Task SaveUserAsync(LocalData data,bool preserveRecoveryCopy=false)=>
        AtomicFileStore.WriteAsync(UserPath,JsonSerializer.Serialize(data,CatalogCodec.JsonOptions),!preserveRecoveryCopy);

    public Task<byte[]> GetBackupKeyAsync()=>BackupKeyStore.GetAsync();

    public AudioRestoreCheck ReconcileAudio(UserPreferences preferences)=>
        RelaxationAudioReferences.Reconcile(preferences,FileSystem.Current.AppDataDirectory);
}
