using Mozdulj.Core;
using System.Text.Json;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutPlaybackPresentationTests
{
    [Theory]
    [InlineData(WorkoutPlaybackPhases.Preparation,"reps",0,true,false,false)]
    [InlineData(WorkoutPlaybackPhases.Transition,"reps",1,true,false,false)]
    [InlineData(WorkoutPlaybackPhases.Exercise,"reps",0,false,true,true)]
    [InlineData(WorkoutPlaybackPhases.Exercise,"time",0,true,false,true)]
    public void ProjectionSelectsCorrectItemAndControls(string phase,string measure,int display,bool countdown,bool complete,bool skip)
    {
        var workout=new Workout
        {
            Status=WorkoutStatuses.InProgress,PlaybackPhase=phase,
            Items=[new(){Measure=measure},new(){Measure="time"}]
        };
        var before=JsonSerializer.Serialize(workout,CatalogCodec.JsonOptions);
        var view=Assert.IsType<WorkoutPlaybackPresentation>(WorkoutPlaybackPresentation.Create(workout,0));
        Assert.Equal(display,view.DisplayIndex);
        Assert.Equal(countdown,view.ShowsCountdown);
        Assert.Equal(complete,view.ShowsCompletion);
        Assert.Equal(skip,view.ShowsSkip);
        Assert.Equal(before,JsonSerializer.Serialize(workout,CatalogCodec.JsonOptions));
    }

    [Fact]
    public void ProgressCountsCompletedAndSkippedButNotPending()
    {
        var workout=new Workout
        {
            Items=[new(){Status=WorkoutItemStatuses.Completed},new(){Status=WorkoutItemStatuses.Skipped},new()]
        };
        var view=Assert.IsType<WorkoutPlaybackPresentation>(WorkoutPlaybackPresentation.Create(workout,2));
        Assert.Equal(2,view.ResolvedCount);
        Assert.Equal(2d/3d,view.Progress,10);
    }

    [Theory]
    [InlineData(600,0d)]
    [InlineData(300,0.5d)]
    [InlineData(0,1d)]
    public void RecoveryShowsOnlyCountdownAndGuidance(int remaining,double fraction)
    {
        var day=new DateOnly(2026,12,15);
        var workout=RecoveryRoutine.Create(day);
        WorkoutPlayback.TryStart(workout,day);
        workout.RemainingSeconds=remaining;
        var view=Assert.IsType<WorkoutPlaybackPresentation>(WorkoutPlaybackPresentation.Create(workout,0));
        Assert.True(view.ShowsCountdown);
        Assert.True(view.ShowsRecoveryGuidance);
        Assert.False(view.ShowsCompletion);
        Assert.False(view.ShowsSkip);
        Assert.Equal(fraction,view.RecoveryFraction,10);
    }

    [Theory]
    [InlineData(-1,WorkoutPlaybackPhases.Exercise)]
    [InlineData(1,WorkoutPlaybackPhases.Exercise)]
    [InlineData(0,WorkoutPlaybackPhases.Transition)]
    [InlineData(0,"unknown")]
    public void InvalidCursorOrPhaseHasNoProjection(int index,string phase)
    {
        var workout=new Workout{PlaybackPhase=phase,Items=[new()]};
        Assert.Null(WorkoutPlaybackPresentation.Create(workout,index));
    }

    [Fact]
    public void CompletedItemCannotExposeResolutionControls()
    {
        var workout=new Workout
        {
            Status=WorkoutStatuses.InProgress,
            Items=[new(){Measure="reps",Status=WorkoutItemStatuses.Completed}]
        };
        var view=Assert.IsType<WorkoutPlaybackPresentation>(WorkoutPlaybackPresentation.Create(workout,0));
        Assert.False(view.ShowsCompletion);
        Assert.False(view.ShowsSkip);
    }
}
