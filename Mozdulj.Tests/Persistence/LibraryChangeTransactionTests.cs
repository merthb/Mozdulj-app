using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class LibraryChangeTransactionTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FailureRestoresLibraryAndOriginalWorkoutReferences(bool failDuringChange)
    {
        var exercise=new Exercise{Id="user-one",Name="Original"};
        var entry=new UserExerciseEntry{Exercise=exercise,Status=LibraryStatuses.Active};
        var workout=new Workout{Status=WorkoutStatuses.InProgress,Items=[new()]};
        var planned=new Workout{Status=WorkoutStatuses.Planned};
        var plan=new DailyPlan{Date="2026-12-15",Workouts=[workout,planned]};
        var data=new LocalData{LibraryRevision=7,UserExercises=[entry],DisabledBuiltInIds=["base-a"],
            FavoriteIds=[exercise.Id],Plans=[plan],BuiltInContentOverrides=[new(){ExerciseId="base-a"}]};
        var entries=data.UserExercises;
        var disabled=data.DisabledBuiltInIds;
        var favorites=data.FavoriteIds;
        var overrides=data.BuiltInContentOverrides;
        var workouts=plan.Workouts;
        var previousModified=entry.ModifiedAtUtc;
        await Assert.ThrowsAsync<IOException>(()=>LibraryChangeTransaction.RunAsync(data,Day,()=>{
            entry.Exercise=new Exercise{Id=exercise.Id,Name="Changed"};
            entry.Status=LibraryStatuses.Archived;
            entry.ModifiedAtUtc=previousModified.AddDays(1);
            data.UserExercises.Add(new());
            data.DisabledBuiltInIds=["base-b"];
            data.FavoriteIds.Clear();
            data.BuiltInContentOverrides.Clear();
            data.CatalogUpgradeNoticePending=true;
            data.LibraryRevision++;
            plan.Workouts[1]=new Workout();
            if(failDuringChange)throw new IOException("change");
            return true;
        },()=>throw new IOException("write")));
        Assert.Equal(7,data.LibraryRevision);
        Assert.Null(data.CatalogUpgradeNoticePending);
        Assert.Same(entries,data.UserExercises);
        Assert.Same(entry,Assert.Single(entries));
        Assert.Same(exercise,entry.Exercise);
        Assert.Equal(LibraryStatuses.Active,entry.Status);
        Assert.Equal(previousModified,entry.ModifiedAtUtc);
        Assert.Same(disabled,data.DisabledBuiltInIds);
        Assert.Equal("base-a",Assert.Single(disabled));
        Assert.Same(favorites,data.FavoriteIds);
        Assert.Equal(exercise.Id,Assert.Single(favorites));
        Assert.Same(overrides,data.BuiltInContentOverrides);
        Assert.Single(overrides);
        Assert.Same(plan,Assert.Single(data.Plans));
        Assert.Same(workouts,plan.Workouts);
        Assert.Same(workout,plan.Workouts[0]);
        Assert.Same(planned,plan.Workouts[1]);
    }

    [Fact]
    public async Task SuccessKeepsChangesAndPersistsOnce()
    {
        var data=new LocalData();
        int writes=0;
        var result=await LibraryChangeTransaction.RunAsync(data,Day,()=>{
            data.LibraryRevision++;
            data.DisabledBuiltInIds.Add("base-a");
            return 42;
        },()=>{writes++;return Task.CompletedTask;});
        Assert.Equal(42,result);
        Assert.Equal(1,writes);
        Assert.Equal(1,data.LibraryRevision);
        Assert.Equal("base-a",Assert.Single(data.DisabledBuiltInIds));
    }

    [Fact]
    public async Task FailedImportRestoresReplacedEntryAndAllowsRetry()
    {
        var original=new Exercise{Id="user-one",Name="Original"};
        var data=new LocalData{UserExercises=[new(){Exercise=original,Status=LibraryStatuses.Active}]};
        var package=new ExerciseLibraryPackage{UserExercises=[new(){Exercise=new Exercise{Id="user-one",Name="Imported"},Status=LibraryStatuses.Draft}]};
        Task Apply(Func<Task> persist)=>LibraryChangeTransaction.RunAsync(data,Day,()=>{
            ExerciseLibraryImport.Apply(data,package,"merge",false);
            return true;
        },persist);
        await Assert.ThrowsAsync<IOException>(()=>Apply(()=>throw new IOException("write")));
        Assert.Same(original,Assert.Single(data.UserExercises).Exercise);
        await Apply(()=>Task.CompletedTask);
        Assert.Equal("Imported",Assert.Single(data.UserExercises).Exercise.Name);
        Assert.Equal(LibraryStatuses.Draft,data.UserExercises[0].Status);
        Assert.NotSame(package.UserExercises[0].Exercise,data.UserExercises[0].Exercise);
    }
}
