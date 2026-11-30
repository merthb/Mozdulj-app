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
        Check(effective.Exercises.Single(e=>e.Id==right.Id).ReviewStatus!="withdrawn" &&
            effective.Exercises.Single(e=>e.Id==merged.Id).ReviewStatus=="withdrawn" &&
            effective.Exercises.All(e=>e.Id!=left.Id),"old disable preserved");
        Check(ExerciseConsolidation.ProjectIds(effective,data.FavoriteIds).Contains(right.Id),"favorite follows fallback");
        data.DisabledBuiltInIds.Clear();
        var hidden=ExerciseConsolidation.HiddenIds(catalog,new LocalData{
            BuiltInContentOverrides=[new(){ExerciseId=right.Id}]});
        Check(hidden.SetEquals(new[]{merged.Id}),"old editorial override preserves original pair");
        Check(!JsonSerializer.Serialize(right,CatalogCodec.JsonOptions).Contains("supersedes"),"legacy serialization unchanged");
        merged.TimeTargets[0].Seconds=20;
        try { ExerciseConsolidation.Validate(catalog); throw new Exception("TEST FAIL: mismatched timer accepted"); }
        catch(InvalidDataException) {}
        var installedPath=Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
            "..","..","..","..","Mozdulj.Maui","Resources","Raw","exercises.catalog.json"));
        var installed=CatalogCodec.Parse(File.ReadAllText(installedPath));
        var active=ExerciseLibraryRules.BuildEffectiveCatalog(installed,new LocalData());
        var combined=installed.Exercises.Where(e=>e.Supersedes is {Count:2}).ToList();
        Check(combined.Count>=7,"bundled consolidated pairs");
        foreach(var exercise in combined)
        {
            Check(active.Exercises.Single(e=>e.Id==exercise.Id).ReviewStatus!="withdrawn","merged item active");
            Check(exercise.Supersedes!.All(id=>active.Exercises.Single(e=>e.Id==id).ReviewStatus=="withdrawn"),"originals retained but not selectable");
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
        Console.WriteLine("PASS bilateral consolidation, historical IDs, favorites, overrides and directional timers");
    }
    private static void Check(bool ok,string message){if(!ok)throw new Exception("TEST FAIL: "+message);}
}
