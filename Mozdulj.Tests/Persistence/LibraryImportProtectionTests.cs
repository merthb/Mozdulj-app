using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class LibraryImportProtectionTests
{
    private static ExerciseCatalog Base()=>new()
    {
        CatalogVersion=66,
        Exercises=[new(){Id="user-canonical",Supersedes=["user-retired"]}]
    };

    private static UserExerciseEntry Entry(string id,string name,string status=LibraryStatuses.Draft)=>
        new(){Exercise=new Exercise{Id=id,Name=name},Status=status};

    [Theory]
    [InlineData(LibraryStatuses.Draft)]
    [InlineData(LibraryStatuses.Active)]
    [InlineData(LibraryStatuses.Disabled)]
    [InlineData(LibraryStatuses.Archived)]
    public void ProtectedIdsAreRejectedForEveryStatus(string status)
    {
        foreach(var id in new[]{"user-canonical","user-retired"})
            Assert.Throws<InvalidDataException>(()=>ExerciseLibraryRules.ValidateCustomEntries(
                [Entry(id,"Collision",status)],Base()));
    }

    [Fact]
    public void DuplicateIdsAndInvalidStatusesAreRejected()
    {
        Assert.Throws<InvalidDataException>(()=>ExerciseLibraryRules.ValidateCustomEntries(
            [Entry("user-a","A"),Entry("user-a","B",LibraryStatuses.Archived)],Base()));
        Assert.Throws<InvalidDataException>(()=>ExerciseLibraryRules.ValidateCustomEntries(
            [Entry("user-b","B","unknown")],Base()));
    }

    [Fact]
    public void ConsolidationMetadataCannotBeImportedAsDraft()
    {
        var entry=Entry("user-a","A");
        entry.Exercise.Supersedes=["user-retired"];
        Assert.Throws<InvalidDataException>(()=>ExerciseLibraryRules.ValidateCustomEntries([entry],Base()));
    }

    [Theory]
    [InlineData("append","Local",LibraryStatuses.Draft,true)]
    [InlineData("merge","Imported",LibraryStatuses.Draft,false)]
    [InlineData("replace","Imported",LibraryStatuses.Archived,false)]
    public void ImportModesPreserveTheirExistingSemantics(string mode,string expectedName,string unrelatedStatus,bool keepsLocalExclusion)
    {
        var old=Entry("user-a","Local");
        var unrelated=Entry("user-b","Unrelated");
        var data=new LocalData{UserExercises=[old,unrelated],DisabledBuiltInIds=["base-a"]};
        var package=new ExerciseLibraryPackage
        {
            UserExercises=[Entry("user-a","Imported"),Entry("user-c","New"),Entry("user-d","Archived",LibraryStatuses.Archived)],
            DisabledBuiltInIds=["base-b"]
        };
        ExerciseLibraryImport.Apply(data,package,mode,false);
        Assert.Equal(expectedName,old.Exercise.Name);
        Assert.Equal(unrelatedStatus,unrelated.Status);
        Assert.Contains(data.UserExercises,e=>e.Exercise.Id=="user-c");
        Assert.DoesNotContain(data.UserExercises,e=>e.Exercise.Id=="user-d");
        Assert.Contains("base-b",data.DisabledBuiltInIds);
        Assert.Equal(keepsLocalExclusion,data.DisabledBuiltInIds.Contains("base-a"));
        Assert.NotSame(package.UserExercises[0].Exercise,old.Exercise);
    }

    [Fact]
    public void SignedBackupCannotRestoreProtectedInactiveEntry()
    {
        var data=new LocalData{UserExercises=[Entry("user-retired","Collision")]};
        var key=new byte[32];
        var json=System.Text.Encoding.UTF8.GetString(LocalBackupCodec.Export(data,key));
        Assert.Throws<InvalidDataException>(()=>LocalBackupCodec.Import(json,Base(),key));
        Assert.Throws<InvalidDataException>(()=>LocalBackupCodec.RecoverAfterReinstall(json,Base()));
    }
}
