namespace Mozdulj.Core;

/// <summary>Loads the installed catalog and applies the bundled catalog upgrade policy.</summary>
public static class LocalCatalogStore
{
    /// <summary>Returns the validated installed catalog or replaces it with the bundled version when required.</summary>
    public static async Task<ExerciseCatalog> LoadAsync(string catalogPath, string bundledJson, int bundledVersion)
    {
        ExerciseCatalog? active = null;
        try
        {
            if (File.Exists(catalogPath))
                active = CatalogCodec.Parse(await File.ReadAllTextAsync(catalogPath));
        }
        catch (Exception) { /* Hibás aktív fájlnál a beépített verzióra állunk vissza. */ }
        if (active == null || bundledVersion > active.CatalogVersion ||
            (bundledVersion >= CatalogArchiveMigration.ReadOnlyVersion &&
             active.CatalogVersion != bundledVersion))
        {
            active = CatalogCodec.Parse(bundledJson);
            await AtomicFileStore.WriteAsync(catalogPath, bundledJson);
        }
        return active;
    }
}
