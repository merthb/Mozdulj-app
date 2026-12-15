using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

[Collection("Player localization")]
public sealed class WorkoutInstructionCacheTests
{
    [Fact]
    public void TimerRefreshDoesNotRebuildInstructions()
    {
        var item=new WorkoutItem{Instruction="Fallback"};
        var exercise=new Exercise{StartingPosition="Start",Summary="Move",Steps=["Move"]};
        var cache=new WorkoutInstructionCache();
        Assert.True(cache.TryRefresh(item,exercise,false,out var first));
        item.ActiveSeconds++;
        Assert.False(cache.TryRefresh(item,exercise,false,out var second));
        Assert.Same(first,second);
    }

    [Fact]
    public void PreviewToActiveUpdatesShortInstruction()
    {
        var item=new WorkoutItem();
        var exercise=new Exercise{StartingPosition="Start",Summary="Move"};
        var cache=new WorkoutInstructionCache();
        Assert.True(cache.TryRefresh(item,exercise,true,out var preview));
        Assert.True(cache.TryRefresh(item,exercise,false,out var active));
        Assert.Equal("Start",preview.ShortInstruction);
        Assert.Equal("Move",active.ShortInstruction);
        Assert.False(cache.TryRefresh(item,exercise,false,out _));
    }

    [Fact]
    public void LanguageChangeInvalidatesEvenForSameItem()
    {
        var old=AppLocalization.Language;
        try
        {
            var item=new WorkoutItem();
            var exercise=new Exercise{Summary="Mozdulj",EnglishText=new ExerciseTranslation{Summary="Move"}};
            var cache=new WorkoutInstructionCache();
            AppLocalization.Apply("hu");
            Assert.True(cache.TryRefresh(item,exercise,false,out var hu));
            AppLocalization.Apply("en");
            Assert.True(cache.TryRefresh(item,exercise,false,out var en));
            Assert.Equal("Mozdulj",hu.ShortInstruction);
            Assert.Equal("Move",en.ShortInstruction);
        }
        finally { AppLocalization.Apply(old); }
    }

    [Fact]
    public void DefinitionRevisionAndReplacementInvalidate()
    {
        var item=new WorkoutItem();
        var exercise=new Exercise{Summary="First"};
        var cache=new WorkoutInstructionCache();
        Assert.True(cache.TryRefresh(item,exercise,false,out _));
        exercise.Revision++;
        exercise.Summary="Second";
        Assert.True(cache.TryRefresh(item,exercise,false,out var revised));
        Assert.Equal("Second",revised.ShortInstruction);
        Assert.True(cache.TryRefresh(item,new Exercise{Summary="Third"},false,out var replaced));
        Assert.Equal("Third",replaced.ShortInstruction);
    }

    [Fact]
    public void HistoricalSnapshotAndNewItemInvalidate()
    {
        var item=new WorkoutItem{Instruction="First"};
        var cache=new WorkoutInstructionCache();
        Assert.True(cache.TryRefresh(item,null,false,out _));
        item.Instruction="Second";
        Assert.True(cache.TryRefresh(item,null,false,out var revised));
        Assert.Equal("Second",revised.Description);
        Assert.True(cache.TryRefresh(new WorkoutItem{Instruction="Third"},null,false,out var next));
        Assert.Equal("Third",next.Description);
    }
}
