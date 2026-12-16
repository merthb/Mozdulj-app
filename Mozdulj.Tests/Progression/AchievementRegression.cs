using Mozdulj.Core;
using System.Text.Json;

internal static class AchievementRegression
{
    public static void Run()
    {
        var today=new DateOnly(2026,12,14);
        var d=new LocalData();
        void Add(DateOnly day,int minutes,string status)
        {
            d.Plans.Add(new DailyPlan{Date=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),Workouts=[new Workout{
                TargetMinutes=minutes,Status=status,FinishedLocalDate=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                Items=[new WorkoutItem{Status="completed"}]}]});
        }
        int Current(string id)=>Rewards.AchievementProgresses(d,today).Single(x=>x.Badge.Id==id).Current;
        Require(Rewards.AchievementProgresses(d,today).Count==Rewards.Achievements.Length &&
            Rewards.Achievements.Select(b=>b.Id).Distinct().Count()==Rewards.Achievements.Length,
            "Every badge has one unique rule.");
        Add(today,10,"in_progress");
        Require(Current("first-workout")==0 && Current("active-30")==0,"Unfinished workouts do not credit badges.");
        Add(today,10,"completed");Add(today,10,"completed");Add(today,15,"completed");
        Require(Current("ten-workout-days")==1 && Current("all-durations")==2,"Distinct full days and duration targets.");
        Add(today.AddDays(-7),20,"completed");
        Require(Current("all-durations")==3 && Current("weeks-4")==2,"Duration and calendar-week credit.");
        d.RecoveryDates.Add(today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Require(Current("balanced-weeks-5")==0,"Same-day rest alone is not a balanced week.");
        d.RecoveryDates.Add(today.AddDays(-6).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        d.RecoveryDates.Add(today.AddDays(-6).ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        Require(Current("balanced-weeks-5")==1 && Current("recovery-15")==2,"Separate rest days; duplicates do not inflate progress.");
        var earned=Rewards.UnlockAchievements(d,today);
        Require(earned.Any(b=>b.Id=="all-durations") && earned.Any(b=>b.Id=="first-workout"),"Historical achievements unlock.");
        Require(Rewards.UnlockAchievements(d,today).Count==0 && Rewards.TotalXp(d)==0,"Idempotent and no XP awards.");
        d=JsonSerializer.Deserialize<LocalData>(JsonSerializer.Serialize(d,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
        d.Plans.Clear();d.RecoveryDates.Clear();
        Require(Rewards.AchievementProgresses(d,today).Single(x=>x.Badge.Id=="first-workout").Earned &&
            Rewards.UnlockAchievements(d,today).Count==0,"Permanent awards survive round-trip and missing history.");
        {
            Require(Rewards.Achievements.All(b=>!string.IsNullOrWhiteSpace(ChallengePresentation.BadgeTitle(b)) &&
                !string.IsNullOrWhiteSpace(ChallengePresentation.BadgeDescription(b))),"Badge labels are available.");
        }
        Console.WriteLine("PASS permanent badge progress and distinct-day/week milestones");
    }
    private static void Require(bool ok,string message)
    {
        if(!ok)throw new InvalidOperationException("BADGE TEST FAIL: "+message);
    }
}
