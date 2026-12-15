using System.Text.Json;
using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Exercises;

public sealed class CustomExerciseProtectionTests
{
    [Theory]
    [InlineData("user-approved")]
    [InlineData("user-retired")]
    [InlineData("other-id")]
    public void RejectedDraftCannotMutateCaller(string id)
    {
        var canonical=new Exercise{Id="user-approved",Supersedes=["user-retired"]};
        var catalog=new ExerciseCatalog{Exercises=[canonical]};
        var draft=id==canonical.Id?canonical:new Exercise{Id=id};
        var before=JsonSerializer.Serialize(draft,CatalogCodec.JsonOptions);
        Assert.Throws<InvalidOperationException>(()=>CustomExerciseEditing.ValidateDraft(catalog,draft,LibraryStatuses.Draft));
        Assert.Equal(before,JsonSerializer.Serialize(draft,CatalogCodec.JsonOptions));
    }

    [Fact]
    public void PreparedDraftIsDetachedIncludingPoseAndLists()
    {
        var draft=new Exercise{Id="user-new",Regions=["váll"],Steps=["Start"],
            Pose=new MotionPose{Rig3D=new Rig3DPose{Frames=[new(){Name="Start"}]}}};
        var prepared=CustomExerciseEditing.PrepareDraft(new ExerciseCatalog(),draft,LibraryStatuses.Draft);
        Assert.NotSame(draft,prepared);
        prepared.Steps[0]="Changed";
        prepared.Regions.Clear();
        prepared.Pose.Rig3D!.Frames[0].Name="Changed";
        Assert.Equal("Start",draft.Steps[0]);
        Assert.Single(draft.Regions);
        Assert.Equal("Start",draft.Pose.Rig3D!.Frames[0].Name);
    }

    [Fact]
    public void InvalidDraftDoesNotAlterOriginalTargets()
    {
        var draft=new Exercise{Id="user-new",Regions=["unknown"],RepTargets=[new(){Count=5,Label="ismétlés"}]};
        var before=JsonSerializer.Serialize(draft,CatalogCodec.JsonOptions);
        Assert.Throws<InvalidOperationException>(()=>CustomExerciseEditing.PrepareDraft(new ExerciseCatalog(),draft,LibraryStatuses.Draft));
        Assert.Equal(before,JsonSerializer.Serialize(draft,CatalogCodec.JsonOptions));
    }

    [Fact]
    public void SavingCustomDraftDoesNotShareMutablePoseOrSteps()
    {
        var draft=new Exercise{Id="user-new",Steps=["Start"],Pose=new MotionPose()};
        var data=new LocalData();
        CustomExerciseEditing.Save(data,draft,LibraryStatuses.Draft);
        draft.Steps[0]="Changed";
        var saved=Assert.Single(data.UserExercises).Exercise;
        Assert.Equal("Start",saved.Steps[0]);
        Assert.NotSame(draft.Pose,saved.Pose);
    }
}
