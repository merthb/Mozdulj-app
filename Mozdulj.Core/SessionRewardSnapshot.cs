namespace Mozdulj.Core;

/// <summary>Read-only snapshot of permanent credits when a player opens.
/// The delta is for this visit, not reconstructed historical reward dates.</summary>
public sealed record SessionRewardSnapshot(long Level,long EarnedPasses,long SpentPasses,
    IReadOnlySet<string> BadgeIds)
{
    public static SessionRewardSnapshot Capture(LocalData data)=>new(Rewards.Level(data),
        PassRewards.TotalEarned(data),(data.RewardProgress?.PassSpentItemIds??[]).Distinct().LongCount(),
        (data.UnlockedBadgeIds??[]).ToHashSet());
    public SessionRewardDelta Since(LocalData data)
    {
        var current=Capture(data);
        return new(Math.Max(0,current.EarnedPasses-EarnedPasses),
            Math.Max(0,current.SpentPasses-SpentPasses),Math.Max(0,current.Level-Level),
            current.Level,Rewards.Achievements.Where(b=>current.BadgeIds.Contains(b.Id)&&!BadgeIds.Contains(b.Id)).ToArray());
    }
}
public sealed record SessionRewardDelta(long EarnedPasses,long SpentPasses,long LevelsGained,long Level,
    IReadOnlyList<Achievement> Badges);
