using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Exercises;

public sealed class ExerciseEditorValidationTests
{
    [Theory]
    [InlineData(-1,"30")]
    [InlineData(99,"30")]
    [InlineData(0,"4")]
    [InlineData(0,"3601")]
    [InlineData(0,"bad")]
    public void InvalidTimeRowDoesNotReturnPartialTargets(int direction,string count)
    {
        Assert.False(ExerciseEditorValidation.TryReadTimeTargets(true,[new(0,"10"),new(direction,count)],out var targets));
        Assert.Null(targets);
    }

    [Fact]
    public void TimeTargetsRespectTotalAndOrder()
    {
        Assert.True(ExerciseEditorValidation.TryReadTimeTargets(true,[new(1,"30"),new(2,"25")],out var targets));
        Assert.Equal(new[]{"left","right"},targets!.Select(t=>t.Code));
        Assert.Equal(55,targets!.Sum(t=>t.Seconds));
        Assert.False(ExerciseEditorValidation.TryReadTimeTargets(true,[new(0,"3600"),new(1,"5")],out _));
        Assert.DoesNotContain(ExerciseEditorValidation.TimeDirections,t=>t.Id=="each_side");
    }

    [Theory]
    [InlineData(-1,"5")]
    [InlineData(99,"5")]
    [InlineData(0,"0")]
    [InlineData(0,"201")]
    [InlineData(0,"bad")]
    public void InvalidRepetitionRowDoesNotReturnPartialTargets(int direction,string count)
    {
        Assert.False(ExerciseEditorValidation.TryReadRepTargets(true,[new(0,"5"),new(direction,count)],out var targets));
        Assert.Empty(targets);
    }

    [Fact]
    public void HiddenModeAndEmptyDraftAreAcceptedWithoutTargets()
    {
        Assert.True(ExerciseEditorValidation.TryReadTimeTargets(false,[new(-1,"bad")],out var time));
        Assert.Null(time);
        Assert.True(ExerciseEditorValidation.TryReadTimeTargets(true,[],out time));
        Assert.Null(time);
        Assert.True(ExerciseEditorValidation.TryReadRepTargets(false,[new(-1,"bad")],out var reps));
        Assert.Empty(reps);
    }

    [Fact]
    public void SharedDetailsCanCoverMultipleAreasButLegacyNeedsReplacement()
    {
        Assert.True(ExerciseEditorValidation.HasMatchingDetails(["back","lower_back"],["gerinc"],false));
        Assert.False(ExerciseEditorValidation.HasMatchingDetails(["back","shoulder"],["gerinc"],false));
        Assert.False(ExerciseEditorValidation.HasMatchingDetails([],[],true));
        Assert.True(ExerciseEditorValidation.HasMatchingDetails([],[],false));
    }

    [Fact]
    public void InvalidExecutionFieldsLeadToExecutionSection()
    {
        var draft=new Exercise{Name="Test",Category="nyújtás",Regions=["váll"],Phase="invalid",
            RepTargets=[RepetitionDirections.Create("all",5)],Summary="Move"};
        Assert.Equal(1,ExerciseEditorValidation.FirstInvalidStep(draft));
        draft.Phase="main";draft.Summary="";
        Assert.Equal(2,ExerciseEditorValidation.FirstInvalidStep(draft));
        draft.Name="";
        Assert.Equal(0,ExerciseEditorValidation.FirstInvalidStep(draft));
    }
}
