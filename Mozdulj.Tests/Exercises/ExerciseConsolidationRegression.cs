using Mozdulj.Core;
using System.Text.Json;

internal static class ExerciseConsolidationRegression
{
    public static void Run()
    {
        Exercise Side(string id,string name) => new() { Id=id, Name=name,
            Category="nyújtás", Phase="main", Regions=["váll"], Equipment=["fal"],
            Measure="time",TargetSeconds=30,EstimatedSeconds=30 };
        var right=Side("old-r","Jobb nyújtás");
        var left=Side("old-l","Bal nyújtás");
        var merged=Side("new","Nyújtás");
        merged.Supersedes=[right.Id,left.Id];
        merged.TargetSeconds=60; merged.EstimatedSeconds=60;
        merged.TimeTargets=[new(){Code="right",Seconds=30},new(){Code="left",Seconds=30}];
        var catalog=new ExerciseCatalog {Exercises=[right,left,merged]};
        ExerciseConsolidation.Validate(catalog);
        var data=new LocalData { FavoriteIds=[left.Id],
            Completions=[new(){ExerciseId=left.Id,Xp=20}],
            Plans=[new(){Workouts=[new(){Items=[new(){ExerciseId=right.Id,TargetSeconds=30}]}]}]};
        var before=JsonSerializer.Serialize(data,CatalogCodec.JsonOptions);
        var effective=ExerciseLibraryRules.BuildEffectiveCatalog(catalog,data);
        Check(effective.Exercises.Count==3,"legacy IDs retained");
        Check(effective.Exercises.Count(e=>e.ReviewStatus!="withdrawn")==1,"one active bilateral exercise");
        Check(right.ReviewStatus!="withdrawn" && left.ReviewStatus!="withdrawn","source catalog unchanged");
        Check(ExerciseConsolidation.ProjectIds(effective,data.FavoriteIds).Contains(merged.Id),"legacy favorite projected");
        Check(ExerciseConsolidation.IsExcluded(merged,[right.Id]),"legacy exclusion honored");
        Check(JsonSerializer.Serialize(data,CatalogCodec.JsonOptions)==before,"historical plans, history and stored favorites unchanged");
        ExerciseConsolidation.ToggleFavorite(effective,data.FavoriteIds,merged.Id);
        Check(data.FavoriteIds.Count==0,"unfavorite removes old favorite aliases");
        ExerciseConsolidation.ToggleFavorite(effective,data.FavoriteIds,merged.Id);
        Check(data.FavoriteIds.SequenceEqual(new[]{merged.Id}),"favorite new ID");
        data.DisabledBuiltInIds.Add(left.Id);
        effective=ExerciseLibraryRules.BuildEffectiveCatalog(catalog,data);
        Check(effective.Exercises.Single(e=>e.Id==right.Id).ReviewStatus=="withdrawn" &&
            effective.Exercises.Single(e=>e.Id==merged.Id).ReviewStatus!="withdrawn" &&
            effective.Exercises.All(e=>e.Id!=left.Id),"legacy originals never reactivated");
        data.DisabledBuiltInIds.Clear();
        var hidden=ExerciseConsolidation.HiddenIds(catalog,new LocalData{
            BuiltInContentOverrides=[new(){ExerciseId=right.Id}]});
        Check(hidden.SetEquals(new[]{right.Id,left.Id}),"old editorial override cannot reactivate original pair");
        Check(!JsonSerializer.Serialize(right,CatalogCodec.JsonOptions).Contains("supersedes"),"legacy serialization unchanged");
        merged.TimeTargets[0].Seconds=20;
        try { ExerciseConsolidation.Validate(catalog); throw new Xunit.Sdk.XunitException("TEST FAIL: mismatched timer accepted"); }
        catch(InvalidDataException) {}
        // Equivalent complete entries keep one dose and union the focus areas.
        var first=Side("dup-a","First full exercise");
        var second=Side("dup-b","Second full exercise");
        second.TargetSeconds=40; second.EstimatedSeconds=40; second.Regions=["kar"];
        var equivalent=Side("dup-new","Equivalent exercise");
        equivalent.Supersedes=[first.Id,second.Id];
        equivalent.Regions=["váll","kar"];
        equivalent.TargetSeconds=40; equivalent.EstimatedSeconds=40;
        var duplicates=new ExerciseCatalog {Exercises=[first,second,equivalent]};
        ExerciseConsolidation.Validate(duplicates);
        var duplicateLocal=new LocalData{FavoriteIds=[first.Id]};
        var duplicateEffective=ExerciseLibraryRules.BuildEffectiveCatalog(duplicates,duplicateLocal);
        Check(duplicateEffective.Exercises.Count(e=>e.ReviewStatus!="withdrawn")==1,"one active equivalent exercise");
        Check(ExerciseConsolidation.ProjectIds(duplicateEffective,duplicateLocal.FavoriteIds).Contains(equivalent.Id),"duplicate favorite projected");
        Check(ExerciseConsolidation.IsExcluded(equivalent,[second.Id]),"duplicate exclusion honored");
        equivalent.TargetSeconds=70; equivalent.EstimatedSeconds=70;
        try { ExerciseConsolidation.Validate(duplicates); throw new Xunit.Sdk.XunitException("TEST FAIL: summed duplicate dose accepted"); }
        catch(InvalidDataException) {}
        equivalent.TargetSeconds=40; equivalent.EstimatedSeconds=40;
        equivalent.Regions=["kar"];
        try { ExerciseConsolidation.Validate(duplicates); throw new Xunit.Sdk.XunitException("TEST FAIL: lost duplicate focus area accepted"); }
        catch(InvalidDataException) {}
        equivalent.Regions=["váll","kar"];
        var installedPath=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..","..","..","..","Mozdulj.Maui","Resources","Raw","exercises.catalog.json"));
        var installed=CatalogCodec.Parse(File.ReadAllText(installedPath));
        var active=ExerciseLibraryRules.BuildEffectiveCatalog(installed,new LocalData());
        var archive=CatalogCodec.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(installedPath)!,"exercises.archive.json")));
        Check(installed.Exercises.Count==269 && active.Exercises.Count==269 && archive.Exercises.Count==50,"active and archive partition");
        Check(CatalogArchiveMigration.Aliases(installed).Keys.ToHashSet(StringComparer.Ordinal).SetEquals(archive.Exercises.Select(x=>x.Id)),"complete archive aliases");
        var oldId=archive.Exercises[0].Id;
        var newId=CatalogArchiveMigration.Aliases(installed)[oldId];
        var migrating=new LocalData{AppliedBuiltInCatalogVersion=48,FavoriteIds=[oldId,newId],
            DisabledBuiltInIds=[oldId],BuiltInContentOverrides=[new(){ExerciseId=oldId},new(){ExerciseId=newId}],
            Completions=[new(){ExerciseId=oldId,Xp=20}]};
        migrating.Preferences.ExcludedExercises=[oldId];
        Check(CatalogArchiveMigration.Apply(installed,migrating,true),"v49 migration applies");
        Check(migrating.BuiltInContentOverrides.Count==0 && migrating.CatalogUpgradeNoticePending==true &&
            migrating.FavoriteIds.SequenceEqual(new[]{newId}) && migrating.DisabledBuiltInIds.SequenceEqual(new[]{newId}) &&
            migrating.Preferences.ExcludedExercises.SequenceEqual(new[]{newId}) &&
            migrating.Completions.Single().ExerciseId==oldId && migrating.Completions.Single().Xp==20,"migration preserves history and resets overrides");
        migrating.BuiltInContentOverrides.Add(new(){ExerciseId=newId});
        Check(CatalogArchiveMigration.Apply(installed,migrating,true) && migrating.BuiltInContentOverrides.Count==0,"read-only migration also discards edits from newer backups");
        Check(!CatalogArchiveMigration.Apply(installed,migrating,true),"read-only migration idempotent");
        ApprovedCatalogRegression.Run(installed);
        var combined=installed.Exercises.Where(e=>e.Supersedes is {Count:2}).ToList();
        Check(combined.Count>=7,"bundled consolidated pairs");
        Check(combined.Count(e=>e.TimeTargets is null)>=4,"bundled equivalent exercises");
        foreach(var (id, firstId, secondId, seconds) in new[] {
            ("hanyatt-fekvo-rekeszlegzes-egyesitett","hasi-legzes-hanyatt","user-yoga-haton-fekvo-rekeszlegzes",60),
            ("ulo-jogacsavaras-egyesitett","ardha-matsyendrasana","bharadvajasana",50) })
        {
            var entry=combined.Single(e=>e.Id==id);
            Check(entry.TimeTargets is null && entry.TargetSeconds==seconds &&
                entry.Supersedes!.SequenceEqual(new[]{firstId,secondId}),"complete exercise dose and aliases: "+id);
        }
        foreach(var exercise in combined)
        {
            Check(active.Exercises.Single(e=>e.Id==exercise.Id).ReviewStatus!="withdrawn","merged item active");
            Check(exercise.Supersedes!.All(id=>active.Exercises.All(e=>e.Id!=id)),"originals only in archive");
            if(exercise.TimeTargets is null) continue;
            var item=new WorkoutItem{Measure="time",TargetSeconds=exercise.TargetSeconds,
                TimeTargets=TimedTargets.Clone(exercise.TimeTargets)};
            var workout=new Workout{Items=[item]};
            TimedTargets.Start(workout,item);
            Check(workout.RemainingSeconds==exercise.TimeTargets![0].Seconds,"first side");
            workout.RemainingSeconds=0;
            Check(TimedTargets.TryAdvance(workout,item) && !TimedTargets.CanComplete(workout,item),"second side before credit");
            workout.RemainingSeconds=0;
            Check(TimedTargets.CanComplete(workout,item),"credit after both sides");
        }
        Console.WriteLine("PASS bilateral and equivalent consolidation, historical IDs, favorites, overrides and directional timers");
    }
    private static void Check(bool ok,string message){if(!ok)throw new Xunit.Sdk.XunitException("TEST FAIL: "+message);}
}
