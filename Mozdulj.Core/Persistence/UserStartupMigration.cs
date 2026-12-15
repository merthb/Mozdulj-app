namespace Mozdulj.Core;

/// <summary>Applies startup migrations, catalog upgrades and progression maintenance.</summary>
public static class UserStartupMigration
{
    /// <summary>Returns upgraded user data, its effective catalog and whether persistence is required.</summary>
    public static (LocalData Data, ExerciseCatalog Catalog, bool NeedsSave) Apply(LocalData data,
        ExerciseCatalog baseCatalog, int bundledVersion, bool hasUserFile, bool readFromBackup, TimeProvider? clock=null, bool applyLanguage=true)
    {
        var needsInitialSave = readFromBackup || !hasUserFile || data.SchemaVersion < LocalDataMigrations.CurrentVersion;
        var previousLanguage = data.ApplicationLanguage;
        var oldFocus = data.Preferences?.FocusRegions?.ToArray() ?? [];
        var oldDeferredFocus = data.DeferredTodayPreferences?.FocusRegions?.ToArray() ?? [];
        data = LocalDataMigrations.Upgrade(data);
        if (!oldFocus.SequenceEqual(data.Preferences.FocusRegions) ||
            !oldDeferredFocus.SequenceEqual(data.DeferredTodayPreferences?.FocusRegions ?? [])) needsInitialSave = true;
        if (previousLanguage != data.ApplicationLanguage) needsInitialSave = true;
        if(applyLanguage)AppLocalization.Apply(data.ApplicationLanguage);
        var today=WorkoutDay.For(data,clock??TimeProvider.System);
        if(CatalogArchiveMigration.Apply(baseCatalog,data,hasUserFile || readFromBackup))
            needsInitialSave=true;
        if (baseCatalog.CatalogVersion == bundledVersion &&
            data.AppliedBuiltInCatalogVersion < bundledVersion)
        {
            // One-time, release-authored reset policy; tracked in USER data, not just
            // the catalog file, so an interrupted update remains recoverable.
            if (baseCatalog.ResetContentOverridesOnUpgrade.Count>0)
                data.BuiltInContentOverrides.RemoveAll(x =>
                    baseCatalog.ResetContentOverridesOnUpgrade.Contains(x.ExerciseId));
            data.AppliedBuiltInCatalogVersion=bundledVersion;
            needsInitialSave = true;
        }
        // v0.9: migrate existing lifetime XP without resetting the player's history.
        data.UnlockedBadgeIds ??= [];
        data.RewardProgress ??= new RewardProgress();
        var progress=data.RewardProgress;
        var previousXp=progress.LifetimeXp;
        var previousFreezes=progress.AvailableFreezes;
        var previousMilestones=progress.ProcessedFreezeMilestones;
        var missingProtectedDates=progress.ProtectedDates is null;
        Rewards.ApplyXpMilestones(data);
        if(progress.LifetimeXp!=previousXp || progress.AvailableFreezes!=previousFreezes ||
            progress.ProcessedFreezeMilestones!=previousMilestones || missingProtectedDates)
            needsInitialSave=true;
        if(data.OnboardingCompleted && Rewards.ProtectMissedDays(data, today)>0) needsInitialSave=true;
        var badgeCount = data.UnlockedBadgeIds.Count;
        Rewards.UnlockAchievements(data, today);
        if(data.UnlockedBadgeIds.Count!=badgeCount) needsInitialSave=true;
        var catalog = ExerciseLibraryRules.BuildEffectiveCatalog(baseCatalog, data);
        // Persist this month's targets BEFORE users start adding completions.
        if(data.OnboardingCompleted)
        {
            var hadMonthly = data.MonthlyChallenges.Any(x=>x.Year==today.Year && x.Month==today.Month);
            var monthly=MonthlyChallengePlanner.EnsureMonth(data, catalog, today);
            if(!hadMonthly) needsInitialSave=true;
            if(MonthlyChallengePlanner.UpdateAwards(data, catalog, monthly)) needsInitialSave=true;
        }
        return (data, catalog, needsInitialSave);
    }
}
