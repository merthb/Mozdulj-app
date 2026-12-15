namespace Mozdulj.Core;

/// <summary>One-time v49 content reset and canonical ID migration. Completion and
/// workout snapshots are intentionally not rewritten.</summary>
public static class CatalogArchiveMigration
{
    public const int Version = 49;
    public const int ReadOnlyVersion = 66;

    public static Dictionary<string,string> Aliases(ExerciseCatalog catalog) =>
        catalog.Exercises.SelectMany(e=>(e.Supersedes ?? []).Select(id=>(id,e.Id)))
            .ToDictionary(x=>x.id,x=>x.Id,StringComparer.Ordinal);

    public static List<string> CanonicalIds(ExerciseCatalog catalog,IEnumerable<string> ids)
    {
        var aliases=Aliases(catalog);
        return ids.Select(id=>aliases.GetValueOrDefault(id,id)).Distinct(StringComparer.Ordinal).ToList();
    }

    public static bool Apply(ExerciseCatalog catalog,LocalData data,bool existingUser)
    {
        if(catalog.CatalogVersion<Version) return false;
        bool changed=false;
        if(data.AppliedBuiltInCatalogVersion<Version)
        {
            data.BuiltInContentOverrides.Clear();
            data.AppliedBuiltInCatalogVersion=Version;
            if(existingUser) data.CatalogUpgradeNoticePending=true;
            changed=true;
        }
        if(catalog.CatalogVersion>=ReadOnlyVersion && data.BuiltInContentOverrides.Count>0)
        {
            data.BuiltInContentOverrides.Clear();
            if(existingUser) data.CatalogUpgradeNoticePending=true;
            changed=true;
        }
        var aliases=Aliases(catalog);
        if(data.BuiltInContentOverrides.RemoveAll(p=>aliases.ContainsKey(p.ExerciseId))>0) changed=true;
        List<string> Map(List<string> ids)
        {
            var mapped=CanonicalIds(catalog,ids);
            if(!ids.SequenceEqual(mapped)) changed=true;
            return mapped;
        }
        data.FavoriteIds=Map(data.FavoriteIds);
        data.DisabledBuiltInIds=Map(data.DisabledBuiltInIds);
        data.Preferences.ExcludedExercises=Map(data.Preferences.ExcludedExercises ?? []);
        if(data.DeferredTodayPreferences is not null)
            data.DeferredTodayPreferences.ExcludedExercises=Map(data.DeferredTodayPreferences.ExcludedExercises ?? []);
        return changed;
    }

    public static bool UpgradePackage(ExerciseCatalog catalog,ExerciseLibraryPackage package)
    {
        if(catalog.CatalogVersion<Version) return false;
        var aliases=Aliases(catalog);
        bool discarded=false;
        if(package.BuiltInContentOverrides is not null)
        {
            if(catalog.CatalogVersion>=ReadOnlyVersion || package.BuiltInCatalogVersion<Version)
            {
                discarded=package.BuiltInContentOverrides.Count>0;
                package.BuiltInContentOverrides.Clear();
            }
            else discarded=package.BuiltInContentOverrides.RemoveAll(p=>aliases.ContainsKey(p.ExerciseId))>0;
        }
        if(package.DisabledBuiltInIds is not null)
            package.DisabledBuiltInIds=CanonicalIds(catalog,package.DisabledBuiltInIds);
        return discarded;
    }
}
