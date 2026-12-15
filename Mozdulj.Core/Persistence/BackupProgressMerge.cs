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
        var completionIds=restored.Completions.Select(c=>c.ItemId).ToHashSet(StringComparer.Ordinal);
        foreach(var completion in current.Completions)
            if(completionIds.Add(completion.ItemId))
                restored.Completions.Add(Detach(completion));
        restored.RecoveryDates=restored.RecoveryDates.Concat(current.RecoveryDates).Distinct().ToList();
        restored.RewardProgress.ProtectedDates=restored.RewardProgress.ProtectedDates
            .Concat(current.RewardProgress.ProtectedDates).Distinct().ToList();
        // A pristine installation has no inventory history to reconcile.
        // Do not mistake its zero balance for evidence of spent tokens.
        var pristineRecovery=recoveryAfterReinstall && !current.OnboardingCompleted &&
            current.Completions.Count==0 && current.Plans.Count==0 &&
            current.RecoveryDates.Count==0 && current.RewardProgress.LifetimeXp==0 &&
            current.RewardProgress.ProcessedFreezeMilestones==0 &&
            current.RewardProgress.ProtectedDates.Count==0;
        restored.RewardProgress.AvailableFreezes=pristineRecovery
            ? Rewards.FreezeInventory(restored)
            : Math.Min(Rewards.FreezeInventory(current),Rewards.FreezeInventory(restored));
        restored.UnlockedBadgeIds=restored.UnlockedBadgeIds.Concat(current.UnlockedBadgeIds).Distinct().ToList();
        foreach(var award in current.MonthlyGoalAwards)
        {
            var older=restored.MonthlyGoalAwards.FirstOrDefault(x=>x.GoalId==award.GoalId &&
                x.EarnedMonth==award.EarnedMonth);
            if(older is null) restored.MonthlyGoalAwards.Add(Detach(award));
            else older.HighestTier=Math.Max(older.HighestTier,award.HighestTier);
        }
        foreach(var month in current.MonthlyChallenges)
            if(!restored.MonthlyChallenges.Any(x=>x.Year==month.Year && x.Month==month.Month))
                restored.MonthlyChallenges.Add(Detach(month));
        // Pass history merges workout history after receipts have been combined.
        // Do not insert live plans here: it would bypass its detached-copy boundary.
        // Lifetime XP is monotonic, even if the user imports an older backup.
        restored.RewardProgress.LifetimeXp=Math.Max(restored.RewardProgress.LifetimeXp,current.RewardProgress.LifetimeXp);
        restored.RewardProgress.ProcessedFreezeMilestones=Math.Max(
            restored.RewardProgress.ProcessedFreezeMilestones,current.RewardProgress.ProcessedFreezeMilestones);
        PassRewards.MergeHistory(restored,current);
        Rewards.UnlockAchievements(restored,WorkoutDay.For(restored));
    }
    internal static T Detach<T>(T value) where T:class =>
        System.Text.Json.JsonSerializer.Deserialize<T>(
            System.Text.Json.JsonSerializer.Serialize(value,CatalogCodec.JsonOptions),
            CatalogCodec.JsonOptions) ?? throw new InvalidDataException("Unable to copy restored history.");
}
