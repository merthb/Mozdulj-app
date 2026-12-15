using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class RepetitionGuideSelectionTests
{
    [Fact]
    public void SameItemKeepsSelectedDirectionAndAnimationOrigin()
    {
        var item=Item();
        var workout=new Workout{Items=[item]};
        var guide=new RepetitionGuideSelection();
        Assert.True(guide.Synchronize(item));
        Assert.Equal(0,guide.SelectedIndex);
        Assert.Equal(2,guide.Targets.Count);
        item.ActiveSeconds=4;
        Assert.True(guide.TrySelect(item,1));
        item.ActiveSeconds=7;
        Assert.False(guide.Synchronize(item));
        var timing=Assert.IsType<WorkoutGuideTiming>(guide.Timing(workout,item,false));
        Assert.Equal("right",timing.Direction);
        Assert.Equal(3,timing.ElapsedSeconds);
        Assert.True(timing.Playing);
        Assert.False(guide.Timing(workout,item,true)!.Playing);
        Assert.Equal(7,item.ActiveSeconds);
        Assert.Equal(WorkoutItemStatuses.Pending,item.Status);
    }

    [Fact]
    public void NewItemResetsSelectionAndRejectsStalePickerEvent()
    {
        var first=Item();
        var second=Item();
        var guide=new RepetitionGuideSelection();
        guide.Synchronize(first);
        Assert.True(guide.TrySelect(first,1));
        Assert.True(guide.Synchronize(second));
        Assert.Equal(0,guide.SelectedIndex);
        Assert.False(guide.TrySelect(first,1));
        Assert.Null(guide.Timing(new Workout{Items=[second]},first,false));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [InlineData(int.MaxValue)]
    public void InvalidPickerIndexDoesNotChangeSelection(int index)
    {
        var item=Item();
        var guide=new RepetitionGuideSelection();
        guide.Synchronize(item);
        Assert.False(guide.TrySelect(item,index));
        Assert.Equal(0,guide.SelectedIndex);
    }

    [Fact]
    public void EmptyTargetsHaveNoSelectionOrAnimation()
    {
        var item=new WorkoutItem{Measure="reps"};
        var guide=new RepetitionGuideSelection();
        Assert.True(guide.Synchronize(item));
        Assert.Equal(-1,guide.SelectedIndex);
        Assert.Empty(guide.Targets);
        Assert.Null(guide.Timing(new Workout{Items=[item]},item,false));
    }

    private static WorkoutItem Item()=>new()
    {
        Measure="reps",RepTargets=[RepetitionDirections.Create("each_side",6)]
    };
}
