using Mozdulj.Core;
using System.Text.Json;

internal static class PassRegression
{
    public static void Run()
    {
        var data=new LocalData();
        Require(PassRewards.Balance(data)==3 && Rewards.Level(data)==1,"Starting inventory.");
        data.RewardProgress.LifetimeXp=749;
        Require(PassRewards.Balance(data)==3,"No early level reward.");
        data.RewardProgress.LifetimeXp=750;
        Require(Rewards.Level(data)==2 && PassRewards.Balance(data)==4,"First level adds one Pass.");
        data.RewardProgress.LifetimeXp=1750;
        Require(Rewards.Level(data)==3 && PassRewards.Balance(data)==5,"Second level adds one Pass.");
        for(int i=1;i<100;i++)
            Require(Rewards.LevelThreshold(i+1)-Rewards.LevelThreshold(i)>
                Rewards.LevelThreshold(i)-Rewards.LevelThreshold(i-1),"Strictly increasing level costs.");
        data.UnlockedBadgeIds.AddRange(["first-step","first-step","active-100"]);
        data.WeeklyGoalAwards.AddRange([new(){WeekMonday="2026-12-07"},new(){WeekMonday="2026-12-07"}]);
        data.MonthlyGoalAwards.AddRange([
            new(){EarnedMonth="2026-12",GoalId="region-exercises:region:neck",HighestTier=2},
            new(){EarnedMonth="2026-12",GoalId="region-exercises:region:shoulder",HighestTier=3}]);
        Require(PassRewards.Balance(data)==18,"Distinct permanent rewards; monthly slot grants each tier once.");
        var counts=PassRewards.GetBreakdown(data);
        Require(counts.Starter==3 && counts.Levels==2 && counts.Badges==6 && counts.Weekly==1 &&
            counts.Monthly==6 && counts.Spent==0 && counts.Earned==18,"Displayed breakdown reconciles with total.");
        var date=new DateOnly(2026,12,14);
        var saved=RecoveryRoutine.Create(date,true);
        saved.Status="completed";saved.Items[0].Status="completed";
        data.Plans.Add(new DailyPlan{Date="2026-12-14",RecoveryWorkout=saved});
        var replay=RecoveryRoutine.CreateReplay(saved,date,false);
        Require(replay.Id!=saved.Id && replay.Status=="planned" && !RecoveryRoutine.IsGuided(replay) &&
            saved.Status=="completed" && data.Plans.Single().RecoveryWorkout==saved,
            "Replay is detached and follows current language/audio settings.");
        data.Plans.Clear();
        var workout=new Workout{Status="in_progress",PlaybackPhase="exercise",CurrentIndex=1,
            Items=[new(){Status="completed"},new(){Status="pending"}]};
        var item=workout.Items[1];
        var older=JsonSerializer.Deserialize<LocalData>(JsonSerializer.Serialize(data,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
        Require(PassRewards.TrySpend(data,workout,item) && PassRewards.Balance(data)==17 &&
            PassRewards.IsFullyResolved(data,workout),"One debit and a completed workout with a paid skip.");
        Require(!PassRewards.TrySpend(data,workout,item) && data.Completions.Count==0,"No double debit or XP credit.");
        var key=new byte[32];
        var envelope=JsonSerializer.Deserialize<FullBackup>(BackupIntegrity.Sign(data,key),CatalogCodec.JsonOptions)!;
        BackupIntegrity.Verify(envelope,key);
        Require(PassRewards.Balance(envelope.Data)==17,"Balance survives signed backup.");
        PassRewards.MergeHistory(older,data);
        Require(PassRewards.Balance(older)==17,"Old backup cannot refund a spent Pass.");
        var empty=new LocalData();
        empty.RewardProgress.PassSpentItemIds=["a","b","c"];
        var next=new Workout{Status="in_progress",PlaybackPhase="exercise",Items=[new()]};
        Require(!PassRewards.TrySpend(empty,next,next.Items[0]),"No skip without a Pass.");
        next.Kind="recovery";
        Require(!PassRewards.TrySpend(data,next,next.Items[0]),"Relaxation cannot be skipped.");
        Require(!PassRewards.IsFullyResolved(data,new Workout{Items=[new(){Status="skipped"}]}),
            "No completed workout from skips alone.");
        Console.WriteLine("PASS progressive level ladder and Pass credits/debits/backup");
    }
    private static void Require(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException("PASS TEST FAIL: "+message);
    }
}
