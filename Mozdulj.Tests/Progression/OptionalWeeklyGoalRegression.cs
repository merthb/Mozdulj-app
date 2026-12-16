using Mozdulj.Core;
using System.Text.Json;

internal static class OptionalWeeklyGoalRegression
{
    public static void Run(ExerciseCatalog catalog)
    {
        var day=new DateOnly(2026,12,14);
        var key=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        var data=new LocalData{OnboardingCompleted=true};
        Require(data.Preferences.WeeklyTargetDays==0,"New profiles default to no weekly goal.");
        data.Plans.Add(new DailyPlan{Date=key,Workouts=[new Workout
        {
            Status="completed",FinishedLocalDate=key,Items=[new WorkoutItem{Status="completed"}]
        }]});
        var off=WeeklyGoalTracker.Evaluate(data,day);
        Require(!off.Enabled && !off.Met && off.ActiveDays==1 &&
            !WeeklyGoalTracker.RecordIfReached(data,day),"No false award when the goal is disabled.");
        data.Preferences.WeeklyTargetDays=1;
        Require(WeeklyGoalTracker.Evaluate(data,day).Met &&
            WeeklyGoalTracker.RecordIfReached(data,day),"Enabled goal uses real activity.");
        data.Preferences.WeeklyTargetDays=0;
        Require(!WeeklyGoalTracker.RecordIfReached(data,day) &&
            WeeklyGoalTracker.AwardsInMonth(data,day.Year,day.Month)==1 &&
            ActiveDayRules.IsActive(data,day),"Disabling preserves earlier awards and real activity.");
        data.Preferences.WeeklyTargetDays=1;
        Require(!WeeklyGoalTracker.RecordIfReached(data,day),"Re-enabling cannot award twice.");
        data.Preferences.WeeklyTargetDays=0;
        var baseline=new LocalData{Preferences=new UserPreferences{WeeklyTargetDays=4}};
        var disabled=new LocalData();
        var withGoal=MonthlyChallengePlanner.EnsureMonth(baseline,catalog,day);
        var withoutGoal=MonthlyChallengePlanner.EnsureMonth(disabled,catalog,day);
        Require(withGoal.Goals.Select(g=>g.Target).SequenceEqual(withoutGoal.Goals.Select(g=>g.Target)),
            "No weekly goal retains the standard monthly baseline.");
        var hmacKey=new byte[32];
        var envelope=JsonSerializer.Deserialize<FullBackup>(BackupIntegrity.Sign(data,hmacKey),CatalogCodec.JsonOptions)!;
        BackupIntegrity.Verify(envelope,hmacKey);
        Require(LocalDataMigrations.Upgrade(envelope.Data).Preferences.WeeklyTargetDays==0 &&
            envelope.Data.WeeklyGoalAwards.Count==1,"Disabled goal and historical awards survive signed backup.");
        var legacy=new LocalData{Preferences=new UserPreferences{WeeklyTargetDays=4}};
        envelope=JsonSerializer.Deserialize<FullBackup>(BackupIntegrity.Sign(legacy,hmacKey),CatalogCodec.JsonOptions)!;
        BackupIntegrity.Verify(envelope,hmacKey);
        Require(LocalDataMigrations.Upgrade(envelope.Data).Preferences.WeeklyTargetDays==4,
            "Previously saved weekly targets remain enabled.");
        Console.WriteLine("PASS optional weekly goals, monthly baseline, activity and signed backups");
    }
    private static void Require(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException("WEEKLY GOAL TEST FAIL: "+message);
    }
}
