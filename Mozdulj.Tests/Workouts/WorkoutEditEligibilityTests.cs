using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutEditEligibilityTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Fact]
    public void OnlyLiveReferenceCanBeEdited()
    {
        var workout=new Workout{Items=[new()]};
        var data=new LocalData{Plans=[new(){Date="2026-12-15",Workouts=[workout]}]};
        Assert.True(WorkoutPlanEditing.CanEdit(data,workout,Day));
        var replacement=new Workout{Id=workout.Id,Items=[new()]};
        data.Plans[0].Workouts[0]=replacement;
        Assert.False(WorkoutPlanEditing.CanEdit(data,workout,Day));
        Assert.Throws<InvalidOperationException>(()=>WorkoutPlanEditing.RequireCurrent(data,workout,Day));
        Assert.True(WorkoutPlanEditing.CanEdit(data,replacement,Day));
    }

    [Fact]
    public void PreviousDayCannotBeEdited()
    {
        var workout=new Workout{Items=[new()]};
        var data=new LocalData{Plans=[new(){Date="2026-12-14",Workouts=[workout]}]};
        Assert.False(WorkoutPlanEditing.CanEdit(data,workout,Day));
    }

    [Theory]
    [InlineData(WorkoutStatuses.InProgress,WorkoutItemStatuses.Pending,"")]
    [InlineData(WorkoutStatuses.Completed,WorkoutItemStatuses.Pending,"")]
    [InlineData(WorkoutStatuses.Planned,WorkoutItemStatuses.Completed,"")]
    [InlineData(WorkoutStatuses.Planned,WorkoutItemStatuses.Pending,"2026-12-15")]
    public void StartedOrResolvedOffersCannotBeEdited(string status,string itemStatus,string started)
    {
        var workout=new Workout{Status=status,StartedLocalDate=started,Items=[new(){Status=itemStatus}]};
        var data=new LocalData{Plans=[new(){Date="2026-12-15",Workouts=[workout]}]};
        Assert.False(WorkoutPlanEditing.CanEdit(data,workout,Day));
    }

    [Fact]
    public void RecoveryCannotBeEditedEvenIfInsertedIntoStandardOffers()
    {
        var workout=RecoveryRoutine.Create(Day);
        var data=new LocalData{Plans=[new(){Date="2026-12-15",Workouts=[workout]}]};
        Assert.False(WorkoutPlanEditing.CanEdit(data,workout,Day));
    }
}
