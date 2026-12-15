using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

// The legacy suite changes process-wide AppLocalization; don't run these tests alongside it.
[CollectionDefinition("Player localization",DisableParallelization=true)]
public sealed class PlayerLocalizationCollection { }

[Collection("Player localization")]
public sealed class WorkoutPlaybackTextTests
{
    [Theory]
    [InlineData("hu")]
    [InlineData("en")]
    public void TransitionLabelsDescribeUpcomingExercise(string language)
    {
        var old=AppLocalization.Language;
        try
        {
            AppLocalization.Apply(language);
            var workout=new Workout
            {
                Status=WorkoutStatuses.InProgress,PlaybackPhase=WorkoutPlaybackPhases.Transition,
                Items=[new(){Name="Previous",Phase="warmup",Status=WorkoutItemStatuses.Completed},
                       new(){Name="Next",Phase="main"}]
            };
            var view=WorkoutPlaybackPresentation.Create(workout,0)!;
            var text=WorkoutPlaybackText.Create(workout,view,null);
            Assert.Equal(AppLocalization.Text("WorkoutUi179")+"Next",text.Headline);
            Assert.Equal(AppLocalization.Format("WorkoutUi254",2,2),text.Meta);
            Assert.StartsWith(AppLocalization.Text("WorkoutUi141"),text.PhaseSummary);
            Assert.Equal(AppLocalization.Format("WorkoutProgressCount",1,2),text.ProgressDescription);
        }
        finally { AppLocalization.Apply(old); }
    }

    [Theory]
    [InlineData("hu")]
    [InlineData("en")]
    public void DirectionalCountdownShowsCurrentAndNextDirection(string language)
    {
        var old=AppLocalization.Language;
        try
        {
            AppLocalization.Apply(language);
            var workout=new Workout
            {
                Status=WorkoutStatuses.InProgress,
                Items=[new(){Name="Stretch",Category="nyújtás",Measure="time",TargetSeconds=55,
                    TimeTargets=[new(){Code="left",Seconds=30},new(){Code="right",Seconds=25}]}]
            };
            var text=WorkoutPlaybackText.Create(workout,WorkoutPlaybackPresentation.Create(workout,0)!,null);
            Assert.Equal("Stretch\n"+TimedTargets.Direction("left"),text.Headline);
            Assert.Contains(AppLocalization.Format("TimeNext",TimedTargets.Direction("right"),25),text.Meta);
        }
        finally { AppLocalization.Apply(old); }
    }

    [Fact]
    public void InstructionsDeduplicateStartingPositionAndPreserveSafety()
    {
        var old=AppLocalization.Language;
        try
        {
            AppLocalization.Apply("hu");
            var item=new WorkoutItem{Instruction="Fallback"};
            var exercise=new Exercise{StartingPosition="Állj egyenesen.",Summary="Mozdulj lassan.",
                Steps=["Állj egyenesen.","Emeld fel a karod."],SafetyNote="Ne erőltesd."};
            var preview=WorkoutPlaybackText.Instructions(item,exercise,true);
            var active=WorkoutPlaybackText.Instructions(item,exercise,false);
            Assert.Equal(exercise.StartingPosition,preview.ShortInstruction);
            Assert.Equal(exercise.Summary,active.ShortInstruction);
            Assert.Contains("1. Emeld fel a karod.",active.Description);
            Assert.DoesNotContain("1. Állj egyenesen.",active.Description);
            Assert.Equal(AppLocalization.Text("PlayerSafetyCue")+exercise.SafetyNote,active.SafetyInstruction);
            Assert.Equal(preview.Description,active.Description);
        }
        finally { AppLocalization.Apply(old); }
    }

    [Fact]
    public void MissingExerciseDefinitionUsesSnapshotInstruction()
    {
        var item=new WorkoutItem{Instruction="Stored instruction"};
        var text=WorkoutPlaybackText.Instructions(item,null,false);
        Assert.Equal(item.Instruction,text.ShortInstruction);
        Assert.Equal(item.Instruction,text.Description);
        Assert.Empty(text.SafetyInstruction);
    }
}
