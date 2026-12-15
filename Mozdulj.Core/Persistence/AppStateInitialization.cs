namespace Mozdulj.Core;

/// <summary>Loads and persists an initialized candidate before the application publishes it.</summary>
public static class AppStateInitialization
{
    public sealed record Result(LocalData Data,ExerciseCatalog BaseCatalog,ExerciseCatalog Catalog,
        Dictionary<string,Exercise> ArchivedExercises);

    public static async Task<Result> LoadAsync(IAppStateStore store,TimeProvider clock)
    {
        var bundledJson=await store.ReadBundledCatalogAsync();
        using var document=System.Text.Json.JsonDocument.Parse(bundledJson);
        var version=document.RootElement.GetProperty("catalogVersion").GetInt32();
        var active=await store.LoadCatalogAsync(bundledJson,version);
        var archived=new Dictionary<string,Exercise>(StringComparer.Ordinal);
        if(active.CatalogVersion>=CatalogArchiveMigration.Version)
        {
            var archive=CatalogCodec.Parse(await store.ReadBundledArchiveAsync());
            archived=archive.Exercises.ToDictionary(e=>e.Id,StringComparer.Ordinal);
            if(!CatalogArchiveMigration.Aliases(active).Keys.ToHashSet(StringComparer.Ordinal).SetEquals(archived.Keys))
                throw new InvalidDataException("Catalog archive does not match active aliases.");
        }
        var (data,recovered)=await store.LoadUserAsync(new LocalData());
        var (candidate,catalog,needsSave)=UserStartupMigration.Apply(data,active,version,
            store.UserFileExists,recovered,clock,applyLanguage:false);
        if(needsSave)await store.SaveUserAsync(candidate,preserveRecoveryCopy:recovered);
        return new(candidate,active,catalog,archived);
    }
}
