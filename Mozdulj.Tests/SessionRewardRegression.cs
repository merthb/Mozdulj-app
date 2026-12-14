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
        CompletionTransaction();
        Console.WriteLine("PASS session reward feedback");
    }
    private static void CompletionTransaction()
    {
        var data=new LocalData();
        data.RewardProgress.LifetimeXp=490;
        var first=new WorkoutItem{Status="pending",TransitionAfterSeconds=7};
        var workout=new Workout{Status="in_progress",PlaybackPhase="exercise",RemainingSeconds=0,Items=[first,new()]};
        data.Plans.Add(new DailyPlan{Date="2026-12-14",Workouts=[workout]});
        try
        {
            WorkoutProgressTransaction.RunAsync(data,workout,first,()=>
            {
                first.Status="completed";
                data.Completions.Add(new CompletionRecord{ItemId=first.Id,Xp=10,LocalDate="2026-12-14"});
                data.RewardProgress.LifetimeXp=500;
                data.UnlockedBadgeIds.Add("first-step");
                WorkoutProgressTransaction.BeginTransition(workout,first);
                throw new IOException("injected write failure");
            }).GetAwaiter().GetResult();
            throw new InvalidOperationException("Expected write failure.");
        }
        catch(IOException){}
        if(first.Status!="pending" || workout.PlaybackPhase!="exercise" || workout.RemainingSeconds!=0 ||
            data.Completions.Count!=0 || data.RewardProgress.LifetimeXp!=490 || data.UnlockedBadgeIds.Count!=0 ||
            !ReferenceEquals(data.Plans[0].Workouts[0],workout))
            throw new InvalidOperationException("Failed completion must restore rewards and the live cursor.");
        WorkoutProgressTransaction.RunAsync(data,workout,first,()=>
        {
            first.Status="completed";
            data.Completions.Add(new CompletionRecord{ItemId=first.Id,Xp=10,LocalDate="2026-12-14"});
            WorkoutProgressTransaction.BeginTransition(workout,first);
            if(workout.PlaybackPhase!="transition" || workout.RemainingSeconds!=7 || data.Completions.Count!=1)
                throw new InvalidOperationException("Persist completion and transition together.");
            return Task.CompletedTask;
        }).GetAwaiter().GetResult();
        try
        {
            WorkoutProgressTransaction.RunAsync(data,workout,null,()=>
            {
                workout.Status="partial";
                workout.FinishedLocalDate="2026-12-14";
                data.WeeklyGoalAwards.Add(new WeeklyGoalAward());
                throw new IOException("injected final write failure");
            }).GetAwaiter().GetResult();
            throw new InvalidOperationException("Expected final write failure.");
        }
        catch(IOException){}
        if(workout.Status!="in_progress" || !string.IsNullOrEmpty(workout.FinishedLocalDate) ||
            data.WeeklyGoalAwards.Count!=0 || data.Completions.Count!=1 || first.Status!="completed")
            throw new InvalidOperationException("Failed finalization must preserve the previous committed exercise.");
    }
}
