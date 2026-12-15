using System.Globalization;
using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Workouts;

public sealed class WorkoutCultureTests
{
    private static readonly DateOnly Day=new(2026,12,15);

    [Theory]
    [InlineData("hu-HU")]
    [InlineData("en-US")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public async Task PlaybackAndRewardsUseGregorianPersistedDates(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);
            var item=new WorkoutItem{Measure="time",TargetSeconds=20,ExerciseId="test"};
            var workout=new Workout{Items=[item]};
            var goal=new MonthlyGoal{Id="test-goal",Kind=MonthlyChallengeKinds.ActiveDays,TierThresholds=[1,2,3]};
            var data=new LocalData
            {
                Plans=[new(){Date="2026-12-15",Workouts=[workout]}],
                MonthlyChallenges=[new(){Year=2026,Month=12,Goals=[goal]}]
            };
            data.Preferences.DayBoundaryMinutes=180;
            data.Preferences.WeeklyTargetDays=1;
            Assert.Equal(Day,WorkoutDay.For(data,new DateTime(2026,12,15,1,0,0)));
            Assert.True(WorkoutPlanEditing.CanEdit(data,workout,Day));
            Assert.True(WorkoutPlayback.TryStart(workout,Day));
            Assert.Equal("2026-12-15",workout.StartedLocalDate);
            Assert.True(WorkoutDay.CanPlay(data,workout,Day));
            workout.RemainingSeconds=0;
            Assert.True(WorkoutPlayback.TryEnterExercise(workout));
            workout.RemainingSeconds=0;
            Assert.Equal(10,await WorkoutItemCompletion.CompleteAsync(data,new ExerciseCatalog(),
                workout,item,true,Day,_=>null,()=>Task.CompletedTask));
            Assert.Equal("2026-12-15",workout.FinishedLocalDate);
            Assert.Equal("2026-12-15",Assert.Single(data.Completions).LocalDate);
            Assert.Equal("2026-12-15",Assert.Single(ActiveDayRules.Dates(data)));
            Assert.Equal(1,Rewards.CurrentStreak(data,Day));
            Assert.Equal(1,Rewards.ActiveDays(data,2026,12));
            Assert.Equal("2026-12-14",Assert.Single(data.WeeklyGoalAwards).WeekMonday);
            Assert.Equal("2026-12",Assert.Single(data.MonthlyGoalAwards).EarnedMonth);
            Assert.Equal(1,Assert.Single(ActivityStatistics.ForPeriod(data,Day,Day)).CompletedWorkouts);
        }
        finally { CultureInfo.CurrentCulture=previous; }
    }

    [Theory]
    [InlineData("hu-HU")]
    [InlineData("en-US")]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void ProtectionDatesAndPostureMatchingAreCultureIndependent(string culture)
    {
        var previous=CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture=CultureInfo.GetCultureInfo(culture);
            var data=new LocalData
            {
                Plans=[new(){Date="2026-12-13",Workouts=[new(){Status=WorkoutStatuses.Completed,
                    Items=[new(){Status=WorkoutItemStatuses.Completed}]}]}],
                RewardProgress=new(){AvailableFreezes=2,LifetimeXp=1100}
            };
            Assert.Equal(1,Rewards.ProtectMissedDays(data,Day));
            Assert.Equal("2026-12-14",Assert.Single(data.RewardProgress.ProtectedDates));
            Assert.Equal(1,Rewards.CurrentStreak(data,Day));
            Assert.Equal("supine",WorkoutOrdering.Position(new Exercise{StartingPosition="Feküdj hanyatt."}));
            Assert.Equal("standing",WorkoutOrdering.Position(new Exercise{StartingPosition="Állj egyenesen."}));
        }
        finally { CultureInfo.CurrentCulture=previous; }
    }
}
