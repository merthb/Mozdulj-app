using Mozdulj.Core;
using System.Text.Json;

internal static class ApprovedCatalogRegression
{
    internal static void Run(ExerciseCatalog catalog)
    {
        void Check(bool ok,string message)
        {
            if(!ok) throw new Xunit.Sdk.XunitException("TEST FAIL: approved catalog: "+message);
        }
        Check(catalog.CatalogVersion>=66 && catalog.Exercises.Count==269,"approved release");
        Check(catalog.Exercises.All(e=>e.ReviewStatus=="reviewed" &&
            e.EnglishText is { } en && !string.IsNullOrWhiteSpace(en.Name) &&
            !string.IsNullOrWhiteSpace(en.Summary) && !string.IsNullOrWhiteSpace(en.StartingPosition) &&
            en.Steps.Count>0 && !string.IsNullOrWhiteSpace(en.SafetyNote)),"complete bilingual approved content");
        Check(catalog.Exercises.Single(e=>e.Id=="oldalso-nyakdontes").Name=="Fejbillentés oldalra","approved name");
        var canonical=catalog.Exercises[0];
        var patch=BuiltInContentRules.FromExercise(canonical);
        patch.Summary="Legacy edit";
        patch.Pose=new MotionPose();
        var data=new LocalData{AppliedBuiltInCatalogVersion=catalog.CatalogVersion,
            BuiltInContentOverrides=[patch],FavoriteIds=[canonical.Id],
            Completions=[new(){ExerciseId=canonical.Id,Xp=20}]};
        var effective=ExerciseLibraryRules.BuildEffectiveCatalog(catalog,data);
        var actual=effective.Exercises.Single(e=>e.Id==canonical.Id);
        Check(JsonSerializer.Serialize(actual,CatalogCodec.JsonOptions)==JsonSerializer.Serialize(canonical,CatalogCodec.JsonOptions),"overlay cannot affect canonical text or pose");
        data.DisabledBuiltInIds.Add(canonical.Id);
        Check(ExerciseLibraryRules.BuildEffectiveCatalog(catalog,data).Exercises.All(e=>e.Id!=canonical.Id),"disable still works");
        var package=new ExerciseLibraryPackage{BuiltInCatalogVersion=catalog.CatalogVersion,BuiltInContentOverrides=[patch]};
        Check(CatalogArchiveMigration.UpgradePackage(catalog,package) && package.BuiltInContentOverrides.Count==0,"library import ignores overlays even from same version");
        ExerciseLibraryRules.ValidateLibraryPackage(package,catalog);
        var key=new byte[32];
        var json=System.Text.Encoding.UTF8.GetString(LocalBackupCodec.Export(data,key));
        var restored=LocalBackupCodec.Import(json,catalog,key);
        Check(restored.BuiltInContentOverrides.Count==0 && restored.CatalogUpgradeNoticePending==true &&
            restored.DisabledBuiltInIds.Contains(canonical.Id) && restored.FavoriteIds.Contains(canonical.Id) &&
            restored.Completions.Single().Xp==20,"signed backup retains state but discards override");
        Console.WriteLine("PASS approved bilingual catalog, immutable definitions and legacy restore");
    }
}
