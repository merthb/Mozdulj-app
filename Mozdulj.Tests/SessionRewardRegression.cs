using Mozdulj.Core;

internal static class SessionRewardRegression
{
    public static void Run()
    {
        var d=new LocalData();
        d.RewardProgress.LifetimeXp=749;
        var start=SessionRewardSnapshot.Capture(d);
        d.RewardProgress.LifetimeXp=750;
        d.UnlockedBadgeIds.Add("first-step");
        d.RewardProgress.PassSpentItemIds=["paid"];
        var delta=start.Since(d);
        if(delta.EarnedPasses!=2 || delta.SpentPasses!=1 || delta.LevelsGained!=1 ||
            delta.Badges.Single().Id!="first-step")
            throw new InvalidOperationException("Session rewards must show gross credits and debits separately.");
        var reopened=SessionRewardSnapshot.Capture(d).Since(d);
        if(reopened.EarnedPasses!=0 || reopened.SpentPasses!=0 || reopened.Badges.Count!=0)
            throw new InvalidOperationException("Reopening does not report previous rewards again.");
        Console.WriteLine("PASS session reward feedback");
    }
}
