namespace Mozdulj.Core;

/// <summary>Preserves earned progress when restoring a validated user backup.</summary>
public static class BackupProgressMerge
{
    /// <summary>Merges existing completion history, rewards and plans into the restored data.</summary>
    /// <param name="restored">Validated backup data to update.</param>
    /// <param name="current">Current local user data.</param>
    /// <param name="recoveryAfterReinstall">Whether explicit emergency recovery was selected.</param>
    public static void Apply(LocalData restored, LocalData current, bool recoveryAfterReinstall)
    {
        if (!recoveryAfterReinstall && restored.Preferences.UserId != current.Preferences.UserId)
            throw new InvalidDataException(AppLocalization.Text("Validation018"));
        // A signed older backup cannot undo progress or re-award milestones.
        // Keep all existing completion IDs and dates when merging the backup.
        foreach(var completion in current.Completions)
            if(!restored.Completions.Any(x=>x.ItemId==completion.ItemId))
                restored.Completions.Add(completion);
        restored.RecoveryDates=restored.RecoveryDates.Concat(current.RecoveryDates).Distinct().ToList();
        restored.RewardProgress.ProtectedDates=restored.RewardProgress.ProtectedDates
            .Concat(current.RewardProgress.ProtectedDates).Distinct().ToList();
        restored.RewardProgress.AvailableFreezes=Math.Min(current.RewardProgress.AvailableFreezes,
            restored.RewardProgress.AvailableFreezes);
        restored.UnlockedBadgeIds=restored.UnlockedBadgeIds.Concat(current.UnlockedBadgeIds).Distinct().ToList();
        foreach(var award in current.MonthlyGoalAwards)
        {
            var older=restored.MonthlyGoalAwards.FirstOrDefault(x=>x.GoalId==award.GoalId &&
                x.EarnedMonth==award.EarnedMonth);
            if(older is null) restored.MonthlyGoalAwards.Add(award);
            else older.HighestTier=Math.Max(older.HighestTier,award.HighestTier);
        }
        foreach(var month in current.MonthlyChallenges)
            if(!restored.MonthlyChallenges.Any(x=>x.Year==month.Year && x.Month==month.Month))
                restored.MonthlyChallenges.Add(month);
        foreach(var plan in current.Plans)
            if(!restored.Plans.Any(x=>x.Date==plan.Date)) restored.Plans.Add(plan);
        // Lifetime XP is monotonic, even if the user imports an older backup.
        restored.RewardProgress.LifetimeXp=Math.Max(restored.RewardProgress.LifetimeXp,current.RewardProgress.LifetimeXp);
        restored.RewardProgress.ProcessedFreezeMilestones=Math.Max(
            restored.RewardProgress.ProcessedFreezeMilestones,current.RewardProgress.ProcessedFreezeMilestones);
        PassRewards.MergeHistory(restored,current);
        Rewards.UnlockAchievements(restored,WorkoutDay.For(restored));
    }
}
