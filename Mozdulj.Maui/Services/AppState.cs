using System.Text.Json;
using System.Security.Cryptography;
using Mozdulj.Core;
using Microsoft.Maui.Storage;

namespace Mozdulj.Maui.Services;

public sealed class AppState
{
    private readonly SemaphoreSlim _gate = new(1,1);
    private readonly PlanGenerator _generator = new();
    private readonly WorkoutCustomization _customization = new();
    private string CatalogPath => Path.Combine(FileSystem.Current.AppDataDirectory, "exercises.catalog.json");
    private string UserPath => Path.Combine(FileSystem.Current.AppDataDirectory, "user-data.json");
    private ExerciseCatalog _baseCatalog = new();
    private Dictionary<string,Exercise> _archivedExercises = new(StringComparer.Ordinal);
    public ExerciseCatalog BuiltInCatalog => _baseCatalog;
    public ExerciseCatalog Catalog { get; private set; } = new();
    public IReadOnlyList<UserExerciseEntry> CustomExercises => Data.UserExercises;
    public IEnumerable<(Exercise Exercise, bool BuiltIn, string Status)> LibraryItems
    {
        get
        {
            var disabled = Data.DisabledBuiltInIds.ToHashSet(StringComparer.Ordinal);
            var hidden = ExerciseConsolidation.HiddenIds(_baseCatalog,Data);
            foreach(var exercise in _baseCatalog.Exercises.Where(e=>!hidden.Contains(e.Id)))
            {
                yield return (exercise,true,
                    disabled.Contains(exercise.Id) ? LibraryStatuses.Disabled : LibraryStatuses.Active);
            }
            foreach(var entry in Data.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
                yield return (entry.Exercise,false,entry.Status);
        }
    }
    public LocalData Data { get; private set; } = new();
    public UserPreferences Preferences => Data.Preferences;
    public DateOnly Today => WorkoutDay.For(Data);
    public bool NeedsInitialSetup => !Data.OnboardingCompleted;
    public IReadOnlyList<Exercise> Exercises => Catalog.Exercises.Where(e=>e.ReviewStatus!="withdrawn").ToList();
    public IReadOnlyCollection<string> EffectiveFavoriteIds => ExerciseConsolidation.ProjectIds(Catalog,Data.FavoriteIds);

    public async Task InitializeAsync()
    {
        // A csomagolt fájl mindig rendelkezésre áll internet nélkül is.
        using var packageStream = await FileSystem.Current.OpenAppPackageFileAsync("exercises.catalog.json");
        using var reader = new StreamReader(packageStream);
        var bundledJson = await reader.ReadToEndAsync();
        // Read only the version marker from the embedded catalog on warm launches.
        // The installed catalog has already been validated when it was saved;
        // revalidate it on each launch, but avoid also deserializing the entire
        // packaged copy unless this is a fresh install or a catalog upgrade.
        using var packageDoc = JsonDocument.Parse(bundledJson);
        var bundledVersion = packageDoc.RootElement.GetProperty("catalogVersion").GetInt32();
        ExerciseCatalog? active = null;
        bool readFromBackup = false;
        try
        {
            if (File.Exists(CatalogPath))
                active = CatalogCodec.Parse(await File.ReadAllTextAsync(CatalogPath));
        }
        catch (Exception) { /* Hibás aktív fájlnál a beépített verzióra állunk vissza. */ }
        if (active == null || bundledVersion > active.CatalogVersion ||
            (bundledVersion >= CatalogArchiveMigration.ReadOnlyVersion &&
             active.CatalogVersion != bundledVersion))
        {
            active = CatalogCodec.Parse(bundledJson);
            await AtomicWriteAsync(CatalogPath, bundledJson);
        }
        _baseCatalog = active;
        if(active.CatalogVersion>=CatalogArchiveMigration.Version)
        {
            using var archiveStream=await FileSystem.Current.OpenAppPackageFileAsync("exercises.archive.json");
            using var archiveReader=new StreamReader(archiveStream);
            var archive=CatalogCodec.Parse(await archiveReader.ReadToEndAsync());
            _archivedExercises=archive.Exercises.ToDictionary(e=>e.Id,StringComparer.Ordinal);
            if(!CatalogArchiveMigration.Aliases(active).Keys.ToHashSet(StringComparer.Ordinal).SetEquals(_archivedExercises.Keys))
                throw new InvalidDataException("Catalog archive does not match active aliases.");
        }
        if (File.Exists(UserPath) || File.Exists(UserPath+".bak"))
        {
            try
            {
                if (!File.Exists(UserPath)) throw new FileNotFoundException(AppLocalization.Text("Validation001"));
                Data = JsonSerializer.Deserialize<LocalData>(await File.ReadAllTextAsync(UserPath), CatalogCodec.JsonOptions)
                    ?? throw new InvalidDataException(AppLocalization.Text("Validation002"));
            }
            catch (Exception)
            {
                // Recovery is safe only if the previous valid backup survives unchanged.
                try
                {
                    Data = JsonSerializer.Deserialize<LocalData>(await File.ReadAllTextAsync(UserPath+".bak"),CatalogCodec.JsonOptions)
                        ?? throw new InvalidDataException(AppLocalization.Text("Validation003"));
                    readFromBackup = true;
                }
                catch(Exception recoveryException)
                {
                    // NEVER overwrite a damaged history with an empty new profile.
                    throw new InvalidDataException(AppLocalization.Text("Validation004") +
                        AppLocalization.Text("DataRecoveryInstruction"),recoveryException);
                }
            }
        }
        // v0.11: preserve a one-time pre-migration copy of ALL user progress in app-private storage.
        if (Data.SchemaVersion < LocalDataMigrations.CurrentVersion && File.Exists(UserPath))
        {
            var migrationBackup=UserPath+".before-v11";
            if(!File.Exists(migrationBackup)) File.Copy(UserPath,migrationBackup);
        }
        var needsInitialSave = readFromBackup || !File.Exists(UserPath) || Data.SchemaVersion < LocalDataMigrations.CurrentVersion;
        var previousLanguage = Data.ApplicationLanguage;
        var oldFocus = Data.Preferences?.FocusRegions?.ToArray() ?? [];
        var oldDeferredFocus = Data.DeferredTodayPreferences?.FocusRegions?.ToArray() ?? [];
        Data = LocalDataMigrations.Upgrade(Data);
        if (!oldFocus.SequenceEqual(Data.Preferences.FocusRegions) ||
            !oldDeferredFocus.SequenceEqual(Data.DeferredTodayPreferences?.FocusRegions ?? [])) needsInitialSave = true;
        if (previousLanguage != Data.ApplicationLanguage) needsInitialSave = true;
        AppLocalization.Apply(Data.ApplicationLanguage);
        if(CatalogArchiveMigration.Apply(_baseCatalog,Data,File.Exists(UserPath) || readFromBackup))
            needsInitialSave=true;
        if (_baseCatalog.CatalogVersion == bundledVersion &&
            Data.AppliedBuiltInCatalogVersion < bundledVersion)
        {
            // One-time, release-authored reset policy; tracked in USER data, not just
            // the catalog file, so an interrupted update remains recoverable.
            if (_baseCatalog.ResetContentOverridesOnUpgrade.Count>0)
                Data.BuiltInContentOverrides.RemoveAll(x =>
                    _baseCatalog.ResetContentOverridesOnUpgrade.Contains(x.ExerciseId));
            Data.AppliedBuiltInCatalogVersion=bundledVersion;
            needsInitialSave = true;
        }
        // v0.9: migrate existing lifetime XP without resetting the player's history.
        Data.UnlockedBadgeIds ??= [];
        Data.RewardProgress ??= new RewardProgress();
        var oldMilestones = Data.UnlockedBadgeIds.Count;
        Rewards.ApplyXpMilestones(Data);
        if(Data.UnlockedBadgeIds.Count!=oldMilestones) needsInitialSave=true;
        if(Data.OnboardingCompleted && Rewards.ProtectMissedDays(Data, Today)>0) needsInitialSave=true;
        var badgeCount = Data.UnlockedBadgeIds.Count;
        Rewards.UnlockAchievements(Data, Today);
        if(Data.UnlockedBadgeIds.Count!=badgeCount) needsInitialSave=true;
        Catalog = ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog, Data);
        // Persist this month's targets BEFORE users start adding completions.
        if(Data.OnboardingCompleted)
        {
            var hadMonthly = Data.MonthlyChallenges.Any(x=>x.Year==Today.Year && x.Month==Today.Month);
            var monthly=MonthlyChallengePlanner.EnsureMonth(Data, Catalog, Today);
            if(!hadMonthly) needsInitialSave=true;
            if(MonthlyChallengePlanner.UpdateAwards(Data, Catalog, monthly)) needsInitialSave=true;
        }
        if (needsInitialSave) await SaveAsync(readFromBackup);
#if ANDROID
        await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() =>
            Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.Schedule(Preferences));
#endif
    }

    public async Task SetNicknameAsync(string? value)
    {
        var previous=Data.Preferences.Nickname;
        Data.Preferences.Nickname=ProfileNickname.Normalize(value);
        try { await SaveAsync(); }
        catch { Data.Preferences.Nickname=previous; throw; }
    }

    public async Task SetApplicationLanguageAsync(string language)
    {
        if (!AppLanguage.IsSupported(language)) throw new ArgumentOutOfRangeException(nameof(language));
        if (Data.ApplicationLanguage == language) { AppLocalization.Apply(language); return; }
        var previous = Data.ApplicationLanguage;
        Data.ApplicationLanguage = language;
        try { await SaveAsync(); }
        catch { Data.ApplicationLanguage = previous; throw; }
        AppLocalization.Apply(language);
#if ANDROID
        Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.RefreshChannelLanguage(language);
#endif
    }

    private void RequireSetup()
    {
        if (!Data.OnboardingCompleted)
            throw new InvalidOperationException(AppLocalization.Text("Validation005"));
    }

    /// <summary>Only an explicit first-run Save unlocks the daily plan and monthly goals.</summary>
    public async Task CompleteInitialSetupAsync(UserPreferences chosen)
    {
        if (Data.OnboardingCompleted)
            throw new InvalidOperationException(AppLocalization.Text("Validation006"));
        if (chosen is null || !new[]{5,10,15,20,30}.Contains(chosen.WorkoutMinutes) ||
            chosen.MaximumDifficulty is < 1 or > 3 || chosen.TransitionSeconds is < 5 or > 10 ||
            chosen.WeeklyTargetDays is < 0 or > 7 || !WorkoutDay.ValidBoundary(chosen.DayBoundaryMinutes))
            throw new ArgumentException(AppLocalization.Text("Validation007"),nameof(chosen));
        if (chosen.FocusRegions is null || chosen.PreferredCategories is null ||
            chosen.AvailableEquipment is null || chosen.ExcludedExercises is null)
            throw new ArgumentException(AppLocalization.Text("Validation008"),nameof(chosen));
        var validRegions = RegionTaxonomy.Areas.Select(a=>a.Id).ToHashSet(StringComparer.Ordinal);
        var validCategories = Catalog.Categories.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var validEquipment = Catalog.Exercises.SelectMany(x=>x.Equipment).ToHashSet(StringComparer.OrdinalIgnoreCase);
        if (chosen.FocusRegions.Any(x=>!validRegions.Contains(x)) ||
            chosen.PreferredCategories.Any(x=>!validCategories.Contains(x)) ||
            chosen.AvailableEquipment.Any(x=>!validEquipment.Contains(x)))
            throw new ArgumentException(AppLocalization.Text("Validation009"),nameof(chosen));
        // Preserve the generated user ID and never share mutable UI list references.
        var previousPreferences = Data.Preferences;
        Data.Preferences = new UserPreferences
        {
            UserId = previousPreferences.UserId,
            WorkoutMinutes = chosen.WorkoutMinutes,
            MaximumDifficulty = chosen.MaximumDifficulty,
            TransitionSeconds = chosen.TransitionSeconds,
            WeeklyTargetDays = chosen.WeeklyTargetDays,
            DayBoundaryMinutes=chosen.DayBoundaryMinutes,
            DailyReminderEnabled=chosen.DailyReminderEnabled,
            DailyReminderHour=chosen.DailyReminderHour,
            DailyReminderMinute=chosen.DailyReminderMinute,
            CountdownSoundsEnabled=chosen.CountdownSoundsEnabled,
            RelaxationMusicEnabled=chosen.RelaxationMusicEnabled,
            RelaxationAudioFileName=chosen.RelaxationAudioFileName,
            RelaxationPlaylist=chosen.RelaxationPlaylist?.Select(t=>new RelaxationTrack
                {FileName=t.FileName, DisplayName=t.DisplayName}).ToList() ?? [],
            RelaxationMusicSource=chosen.RelaxationMusicSource,
            RelaxationYouTubeMusicPremiumConfirmed=chosen.RelaxationYouTubeMusicPremiumConfirmed,
            RelaxationYouTubeMusicPlaylistUrl=chosen.RelaxationYouTubeMusicPlaylistUrl,
            FocusRegions = chosen.FocusRegions.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            PreferredCategories = chosen.PreferredCategories.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            AvailableEquipment = chosen.AvailableEquipment.Distinct(StringComparer.OrdinalIgnoreCase).ToList(),
            ExcludedExercises = previousPreferences.ExcludedExercises.ToList()
        };
        Data.OnboardingCompleted = true;
        try
        {
            await SaveAsync();
        }
        catch
        {
            Data.Preferences = previousPreferences;
            Data.OnboardingCompleted = false;
            throw;
        }
        // Only after the successful save may the normal Today/Challenges pages create data.
    }

    public async Task<MonthlyChallengeSet> GetMonthlyChallengesAsync()
    {
        RequireSetup();
        var today = Today;
        bool already = Data.MonthlyChallenges.Any(x => x.Year==today.Year && x.Month==today.Month);
        var set = MonthlyChallengePlanner.EnsureMonth(Data,Catalog,today);
        bool awarded = MonthlyChallengePlanner.UpdateAwards(Data,Catalog,set);
        if (!already || awarded) await SaveAsync();
        return set;
    }

    public async Task<DailyPlan> GetTodayAsync()
    {
        RequireSetup();
        var today = Today;
        await GetMonthlyChallengesAsync();
        // Process only *elapsed* missed days; never take XP away.
        if (Rewards.ProtectMissedDays(Data, today) > 0)
            await SaveAsync();
        var key = today.ToString("yyyy-MM-dd");
        var existing = Data.Plans.FirstOrDefault(x => x.Date == key);
        if (existing != null)
        {
            // Recovery may have been used on a day without any eligible standard workouts.
            // Generate offers when the library permits them, without replacing recovery.
            if(existing.Workouts.Count==0)
            {
                var prefs=Data.DeferredTodayDate==key && Data.DeferredTodayPreferences is not null
                    ? Data.DeferredTodayPreferences : Preferences;
                var fresh=_generator.Generate(Catalog,prefs,EffectiveFavoriteIds,Data.Completions,today);
                existing.Workouts=fresh.Workouts;
                try { await SaveAsync(); }
                catch { existing.Workouts=[]; throw; }
                return existing;
            }
            // One-time safety migration of old, never-started v0.4 plans only.
            // A legacy mismatched warmup must not remain playable after an update.
            var invalid=existing.Workouts.Where(w=>w.Status=="planned" && w.Items.All(i=>i.Status=="pending") &&
                (!WorkoutCoherence.IsReadyToStart(Catalog,w) || w.FocusAreaIds is not { Count: > 0 } ||
                 w.TargetMinutes!=WorkoutFocus.MinutesForSlot(w.Slot))).ToList();
            if(invalid.Count>0)
            {
                var snapshot=Data.DeferredTodayDate==key && Data.DeferredTodayPreferences is not null
                    ? Data.DeferredTodayPreferences : Preferences;
                var safer=_generator.Generate(Catalog,snapshot,EffectiveFavoriteIds,Data.Completions,today);
                var previous=existing.Workouts.ToList();
                foreach(var old in invalid)
                {
                    var index=existing.Workouts.IndexOf(old);
                    var replacement=safer.Workouts.First(x=>x.Slot==old.Slot);
                    if(!WorkoutCoherence.IsReadyToStart(Catalog,old))
                        replacement.PlanningNote=(replacement.PlanningNote+" Régi, testtájilag nem illeszkedő terv biztonsági frissítése.").Trim();
                    existing.Workouts[index]=replacement;
                }
                try { await SaveAsync(); }
                catch { existing.Workouts=previous; throw; }
            }
            return existing;
        }
        var effective=Data.DeferredTodayDate==key && Data.DeferredTodayPreferences is not null
            ? Data.DeferredTodayPreferences : Preferences;
        var plan = _generator.Generate(Catalog, effective, EffectiveFavoriteIds, Data.Completions, today);
        Data.Plans.Add(plan);
        try { await SaveAsync(); }
        catch { Data.Plans.Remove(plan); throw; }
        return plan;
    }


    /// <summary>
    /// Regenerate today's offers ONLY after an explicit profile confirmation. Already
    /// started/completed workouts and their completion records are never touched.
    /// </summary>
    public async Task<int> ApplySettingsToUnstartedTodayAsync()
    {
        var date=Today;
        var plan=Data.Plans.FirstOrDefault(p=>p.Date==date.ToString("yyyy-MM-dd"));
        if(plan is null) return 0; // Tomorrow's first generation will use the new settings.
        var indices=Enumerable.Range(0,plan.Workouts.Count)
            .Where(i=>plan.Workouts[i].Status=="planned" &&
                plan.Workouts[i].Items.All(x=>x.Status=="pending")).ToList();
        if(indices.Count==0) return 0;
        // Generate first, mutate the persisted state only after a successful composition.
        var fresh=_generator.Generate(Catalog,Preferences,EffectiveFavoriteIds,Data.Completions,date);
        foreach(var i in indices)
        {
            var old=plan.Workouts[i];
            var replacement=fresh.Workouts.First(w=>w.Slot==old.Slot);
            plan.Workouts[i]=replacement;
        }
        await SaveAsync();
        return indices.Count;
    }

    /// <summary>Transactional profile update. Today's unstarted workouts and the
    /// current month's challenge set are changed only if the user opted in.</summary>
    public async Task<(int RebuiltWorkouts, bool RebuiltMonth)> UpdatePreferencesAsync(
        UserPreferences chosen, bool? applyToday, bool replaceCurrentMonth)
    {
        RequireSetup();
        if (chosen.WorkoutMinutes is not (5 or 10 or 15 or 20 or 30) ||
            chosen.MaximumDifficulty is < 1 or > 3 || chosen.TransitionSeconds is < 5 or > 10 ||
            chosen.WeeklyTargetDays is < 0 or > 7 || !WorkoutDay.ValidBoundary(chosen.DayBoundaryMinutes) ||
            chosen.DailyReminderHour is < 0 or > 23 || chosen.DailyReminderMinute is < 0 or > 59)
            throw new ArgumentException(AppLocalization.Text("Validation010"),nameof(chosen));
        var oldJson=JsonSerializer.Serialize(Data,CatalogCodec.JsonOptions);
        var day=Today;
        var date=day.ToString("yyyy-MM-dd");
        int rebuilt=0;
        try
        {
            var previous=JsonSerializer.Deserialize<UserPreferences>(
                JsonSerializer.Serialize(Data.Preferences,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
            // Do not permit user identity to be changed from a preferences screen.
            chosen.UserId=previous.UserId;
            Data.Preferences=JsonSerializer.Deserialize<UserPreferences>(
                JsonSerializer.Serialize(chosen,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
            if(applyToday.HasValue)
            {
                if(applyToday.Value)
                {
                    Data.DeferredTodayDate="";
                    Data.DeferredTodayPreferences=null;
                }
                else if(Data.DeferredTodayDate!=date || Data.DeferredTodayPreferences is null)
                {
                    Data.DeferredTodayDate=date;
                    Data.DeferredTodayPreferences=previous;
                }
            }
            if (applyToday==true)
            {
                var plan=Data.Plans.FirstOrDefault(x=>x.Date==date);
                if(plan is not null)
                {
                    var indices=Enumerable.Range(0,plan.Workouts.Count)
                        .Where(i=>plan.Workouts[i].Status=="planned" &&
                            plan.Workouts[i].Items.All(item=>item.Status=="pending")).ToList();
                    if(indices.Count>0)
                    {
                        var fresh=_generator.Generate(Catalog,Data.Preferences,EffectiveFavoriteIds,Data.Completions,day);
                        foreach(var index in indices)
                            plan.Workouts[index]=fresh.Workouts.First(w=>w.Slot==plan.Workouts[index].Slot);
                        rebuilt=indices.Count;
                    }
                }
            }
            if(replaceCurrentMonth)
                MonthlyChallengePlanner.RegenerateCurrentMonth(Data,Catalog,day);
            await SaveAsync();
            return (rebuilt,replaceCurrentMonth);
        }
        catch
        {
            Data=JsonSerializer.Deserialize<LocalData>(oldJson,CatalogCodec.JsonOptions)!;
            throw;
        }
    }

    /// <summary>Keep today's saved time/difficulty/equipment snapshot when the user
    /// declined applying new profile settings to today's already offered plans.</summary>
    public UserPreferences PreferencesForWorkout(Workout workout)
    {
        var today=Today.ToString("yyyy-MM-dd");
        var p=Data.DeferredTodayDate==today && Data.DeferredTodayPreferences is not null
            ? Data.DeferredTodayPreferences : Preferences;
        return new UserPreferences
        {
            UserId=p.UserId,
            WorkoutMinutes=workout.TargetMinutes>0?workout.TargetMinutes:p.WorkoutMinutes,
            MaximumDifficulty=3,
            TransitionSeconds=workout.TransitionSeconds>0?workout.TransitionSeconds:p.TransitionSeconds,
            AvailableEquipment=workout.TargetMinutes>0?workout.AvailableEquipmentAtGeneration.ToList():p.AvailableEquipment.ToList(),
            FocusRegions=p.FocusRegions.ToList(),PreferredCategories=p.PreferredCategories.ToList(),
            ExcludedExercises=p.ExcludedExercises.ToList(),
            WeeklyTargetDays=p.WeeklyTargetDays,
            DayBoundaryMinutes=p.DayBoundaryMinutes,
            RelaxationAudioFileName=p.RelaxationAudioFileName,
            RelaxationPlaylist=p.RelaxationPlaylist?.Select(t=>new RelaxationTrack
                {FileName=t.FileName,DisplayName=t.DisplayName}).ToList() ?? [],
            RelaxationMusicSource=p.RelaxationMusicSource,
            RelaxationYouTubeMusicPremiumConfirmed=p.RelaxationYouTubeMusicPremiumConfirmed,
            RelaxationYouTubeMusicPlaylistUrl=p.RelaxationYouTubeMusicPlaylistUrl
        };
    }
    public int MaximumMandatoryExercisesFor(Workout workout) =>
        PlanGenerator.MaxRequiredCount(PreferencesForWorkout(workout));

    public IReadOnlyList<Exercise> EligibleMandatoryExercises(Workout workout)
    {
        var p=PreferencesForWorkout(workout);
        return Catalog.Exercises.Where(e=>e.ReviewStatus!="withdrawn" &&
            !ExerciseConsolidation.IsExcluded(e,p.ExcludedExercises) &&
            (workout.FocusAreaIds is not { Count: > 0 } focus || WorkoutFocus.Includes(e,focus)) &&
            e.Equipment.All(p.AvailableEquipment.Contains)).ToList();
    }

    public Task<IReadOnlyList<string[]>> AvailableWorkoutFocusesAsync(Workout workout)
    {
        // Snapshot the generation inputs on the UI thread; the search may try
        // dozens of combinations and must not block rendering.
        var catalog=Catalog;
        var prefs=PreferencesForWorkout(workout);
        var favorites=EffectiveFavoriteIds.ToArray();
        var history=Data.Completions.ToArray();
        var day=Today;
        return Task.Run(()=>_generator.AvailableFocuses(catalog,prefs,workout,favorites,history,day));
    }

    public async Task RecomposeWorkoutWithFocusAsync(Workout workout,IReadOnlyList<string> focus)
    {
        var day=Today;
        var plan=Data.Plans.FirstOrDefault(p=>p.Date==day.ToString("yyyy-MM-dd"));
        if(plan is null || !plan.Workouts.Contains(workout))
            throw new InvalidOperationException(AppLocalization.Text("Validation011"));
        var revised=_generator.RecomposeWithFocus(Catalog,PreferencesForWorkout(workout),workout,focus,
            EffectiveFavoriteIds,Data.Completions,day);
        var index=plan.Workouts.IndexOf(workout);
        // Keep identity for preview and history; roll back the saved list on a failed write.
        revised.Id=workout.Id;
        plan.Workouts[index]=revised;
        try { await SaveAsync(); }
        catch { plan.Workouts[index]=workout; throw; }
        workout.Items=revised.Items;
        workout.FocusAreaIds=revised.FocusAreaIds;
        workout.Title=revised.Title;
        workout.Description=revised.Description;
        workout.Theme=revised.Theme;
        workout.PlanningNote=revised.PlanningNote;
        workout.TargetMinutes=revised.TargetMinutes;
        workout.TransitionSeconds=revised.TransitionSeconds;
        workout.MaximumDifficulty=revised.MaximumDifficulty;
        workout.AvailableEquipmentAtGeneration=revised.AvailableEquipmentAtGeneration;
        workout.ManuallyRemovedCount=0;
        workout.CurrentIndex=0;
        workout.RemainingSeconds=0;
        plan.Workouts[index]=workout;
    }

    public async Task RecomposeWorkoutWithRequiredAsync(Workout workout, IReadOnlyCollection<string> ids)
    {
        var today=Today;
        var plan=Data.Plans.FirstOrDefault(p=>p.Date==today.ToString("yyyy-MM-dd"));
        if(plan is null || !plan.Workouts.Contains(workout))
            throw new InvalidOperationException(AppLocalization.Text("Validation011"));
        var revised=_generator.RecomposeWithRequired(Catalog, PreferencesForWorkout(workout), workout, ids,
            EffectiveFavoriteIds, Data.Completions,today);
        // Keep reference identity, because the preview currently holds this Workout.
        workout.Items=revised.Items;
        workout.PlanningNote=revised.PlanningNote;
        workout.TargetMinutes=revised.TargetMinutes;
        workout.MaximumDifficulty=revised.MaximumDifficulty;
        workout.TransitionSeconds=revised.TransitionSeconds;
        workout.AvailableEquipmentAtGeneration=revised.AvailableEquipmentAtGeneration;
        workout.CurrentIndex=0;
        workout.RemainingSeconds=0;
        workout.ManuallyRemovedCount=0;
        await SaveAsync();
    }

    public Exercise? FindExercise(string id) => Catalog.Exercises.FirstOrDefault(e => e.Id == id);

    // Only saved workout playback/history may resolve frozen definitions. Never expose them to the library/editor.
    public Exercise? FindWorkoutExercise(string id) => FindExercise(id) ??
        _baseCatalog.Exercises.FirstOrDefault(e=>e.Id==id) ??
        Data.UserExercises.FirstOrDefault(e=>e.Exercise.Id==id)?.Exercise ??
        _archivedExercises.GetValueOrDefault(id);

    public async Task AcknowledgeCatalogUpgradeAsync()
    {
        if(Data.CatalogUpgradeNoticePending!=true) return;
        Data.CatalogUpgradeNoticePending=null;
        try { await SaveAsync(); }
        catch { Data.CatalogUpgradeNoticePending=true; throw; }
    }

    public IReadOnlyList<Exercise> GetReplacementCandidates(Workout workout, WorkoutItem item) =>
        _customization.Alternatives(Catalog, PreferencesForWorkout(workout), workout, item, EffectiveFavoriteIds);

    public async Task ReplaceWorkoutItemAsync(Workout workout, WorkoutItem item, string newExerciseId)
    {
        var replacement = FindExercise(newExerciseId)
            ?? throw new InvalidOperationException(AppLocalization.Text("Validation012"));
        _customization.Replace(Catalog, PreferencesForWorkout(workout), workout, item, replacement, EffectiveFavoriteIds);
        await SaveAsync();
    }

    public async Task MoveWorkoutItemAsync(Workout workout, string itemId, string beforeId)
    {
        WorkoutPlanEditing.MoveBefore(Catalog,workout,itemId,beforeId);
        await SaveAsync();
    }

    public async Task<int> RemoveWorkoutItemAsync(Workout workout,WorkoutItem item)
    {
        var removed=WorkoutPlanEditing.Remove(Catalog,workout,item);
        await SaveAsync();
        return removed;
    }

    public bool IsFavorite(string id) => EffectiveFavoriteIds.Contains(id);

    public async Task ToggleFavoriteAsync(string id)
    {
        ExerciseConsolidation.ToggleFavorite(Catalog,Data.FavoriteIds,id);
        await SaveAsync();
    }

    public async Task<int> CompleteItemAsync(Workout workout, WorkoutItem item, bool finalize=false, DateOnly? sessionDay=null)
    {
        // An open player passes its original exercise day, even after midnight.
        var day=sessionDay??Today;
        if (!WorkoutDay.CanPlay(Data,workout,day) || workout.Status!="in_progress")
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        if(workout.PlaybackPhase!="exercise" || workout.CurrentIndex<0 ||
            workout.CurrentIndex>=workout.Items.Count || !ReferenceEquals(workout.Items[workout.CurrentIndex],item) ||
            item.Status is not ("pending" or "completed") || finalize!=(workout.CurrentIndex==workout.Items.Count-1))
            throw new InvalidOperationException(AppLocalization.Text("Validation013"));
        if (!TimedTargets.CanComplete(workout,item) || (item.Measure=="time" && workout.RemainingSeconds!=0))
            throw new InvalidOperationException(AppLocalization.Text("TimeCompleteAll"));
        if(workout.Kind=="recovery" && (!RecoveryRoutine.IsValid(workout) || !finalize))
            throw new InvalidOperationException(AppLocalization.Text("Validation013"));

        int xp=0;
        await WorkoutProgressTransaction.RunAsync(Data,workout,item,async ()=>
        {
            // Recover an already recorded legacy item without granting it XP twice.
            if(workout.Kind!="recovery" && item.Status!="completed" &&
                !Data.Completions.Any(x=>x.ItemId==item.Id))
            {
                var date=day.ToString("yyyy-MM-dd");
                var already=Data.Completions.Where(x=>x.LocalDate==date).Sum(x=>x.Xp);
                xp=Math.Min(10,Math.Max(0,150-already));
                var definition=FindWorkoutExercise(item.ExerciseId);
                Data.Completions.Add(new CompletionRecord
                {
                    ItemId=item.Id,WorkoutId=workout.Id,ExerciseId=item.ExerciseId,
                    LocalDate=date,Xp=xp,ActiveSeconds=item.ActiveSeconds,
                    Regions=definition?.Regions.ToList()??[],
                    Equipment=definition?.Equipment.ToList()??[],
                    Category=definition?.Category??item.Category
                });
            }
            item.Status="completed";
            if(workout.Kind!="recovery")
            {
                Rewards.ApplyXpMilestones(Data);
                Rewards.UnlockAchievements(Data,day);
                var monthly=MonthlyChallengePlanner.EnsureMonth(Data,Catalog,day);
                MonthlyChallengePlanner.UpdateAwards(Data,Catalog,monthly);
            }
            if(finalize)await FinishWorkoutOnDayAsync(workout,day);
            else
            {
                // Commit the resolved item, reward and next phase in the same file write.
                WorkoutProgressTransaction.BeginTransition(workout,item);
                await SaveAsync();
            }
        });
        return xp;
    }

    public Task<bool> SkipWorkoutItemAsync(Workout workout,WorkoutItem item,DateOnly? sessionDay=null)
    {
        var day=sessionDay??Today;
        if(!WorkoutDay.CanResolveItem(Data,workout,item,day))return Task.FromResult(false);
        return PassRewards.SpendAndSaveAsync(Data,workout,item,last=>last?FinishWorkoutOnDayAsync(workout,day):SaveAsync());
    }

    public Task FinishWorkoutAsync(Workout workout,DateOnly? sessionDay=null)
    {
        var day=sessionDay??Today;
        return WorkoutProgressTransaction.RunAsync(Data,workout,null,()=>FinishWorkoutOnDayAsync(workout,day));
    }

    private async Task FinishWorkoutOnDayAsync(Workout workout,DateOnly finishedOn)
    {
        if(!WorkoutDay.CanPlay(Data,workout,finishedOn) || workout.Status!="in_progress")
            throw new InvalidOperationException(AppLocalization.Text("WorkoutDayEndedHint"));
        if (workout.Kind == "recovery")
        {
            var today = finishedOn.ToString("yyyy-MM-dd");
            var saved = Data.Plans.FirstOrDefault(x => x.Date == today)?.RecoveryWorkout;
            if (saved is null || saved.Id != workout.Id || !RecoveryRoutine.IsValid(workout) ||
                workout.RemainingSeconds != 0 || workout.Items[0].Status != "completed")
                throw new InvalidOperationException(AppLocalization.Text("Validation014"));
        }
        workout.FinishedLocalDate = finishedOn.ToString("yyyy-MM-dd");
        workout.Status = (workout.Kind=="recovery" ? workout.Items.All(x=>x.Status=="completed") :
            PassRewards.IsFullyResolved(Data,workout)) ? "completed"
            : workout.Items.Any(x => x.Status == "completed") ? "partial" : "cancelled";
        if (workout.Kind == "recovery" && workout.Status == "completed")
        {
            var date = finishedOn.ToString("yyyy-MM-dd");
            if (!Data.RecoveryDates.Contains(date)) Data.RecoveryDates.Add(date);
        }
        else if (workout.Kind != "recovery" && workout.Status is ("completed" or "partial"))
        {
            // Commit active-day effects only once the routine is genuinely closed.
            WeeklyGoalTracker.RecordIfReached(Data, finishedOn);
            var month = MonthlyChallengePlanner.EnsureMonth(Data, Catalog, finishedOn);
            MonthlyChallengePlanner.UpdateAwards(Data, Catalog, month);
        }
        Rewards.UnlockAchievements(Data, finishedOn);
        await SaveAsync();
    }

    /// <summary>Creates the day's recovery workout only when requested, then keeps its
    /// progress and timer in the same persisted daily plan as the regular sessions.</summary>
    public async Task<Workout> GetRecoveryWorkoutAsync(string? recoverySource=null)
    {
        RequireSetup();
        var day = Today;
        var key=day.ToString("yyyy-MM-dd");
        var plan=Data.Plans.FirstOrDefault(p=>p.Date==key);
        // Recovery is independent of the ability to compose standard sessions.
        var guided=RelaxationAudioReferences.SessionSource(Preferences,Data.ApplicationLanguage,recoverySource)==RelaxationAudioReferences.BuiltIn;
        if(plan is null)
        {
            plan=new DailyPlan {Date=key,CatalogVersion=Catalog.CatalogVersion,
                RecoveryWorkout=RecoveryRoutine.Create(day,guided)};
            Data.Plans.Add(plan);
            try { await SaveAsync(); }
            catch { Data.Plans.Remove(plan); throw; }
        }
        else if (plan.RecoveryWorkout is null)
        {
            plan.RecoveryWorkout = RecoveryRoutine.Create(day,guided);
            try { await SaveAsync(); }
            catch { plan.RecoveryWorkout=null; throw; }
        }
        else if (!RecoveryRoutine.IsValid(plan.RecoveryWorkout))
        {
            // A rövid életű v0.8 hatrészes formátumú mentések átvezetése.
            var migrated = RecoveryRoutine.MigrateLegacy(plan.RecoveryWorkout, day);
            if (migrated is null)
                throw new InvalidDataException(AppLocalization.Text("Validation015"));
            plan.RecoveryWorkout = migrated;
            await SaveAsync();
        }
        // Unfinished sessions follow the currently selected language/audio source.
        // Completed sessions keep their original duration and earned credit.
        if(plan.RecoveryWorkout.Status!="completed" && RecoveryRoutine.IsGuided(plan.RecoveryWorkout)!=guided)
        {
            var replacement=RecoveryRoutine.Create(day,guided);
            replacement.Id=plan.RecoveryWorkout.Id;
            plan.RecoveryWorkout=replacement;
            await SaveAsync();
        }
        // An earlier attempt that was interrupted or killed is never resumable.
        if (plan.RecoveryWorkout.Status == "in_progress")
        {
            RecoveryRoutine.Restart(plan.RecoveryWorkout);
            await SaveAsync();
        }
        return plan.RecoveryWorkout;
    }

    /// <summary>Writes library changes to user-data.json. Built-in definitions remain immutable.</summary>
    private async Task ChangeLibraryAsync(Action action, IReadOnlyCollection<string> affectedIds, bool rebuildPlans=true)
    {
        var backup = JsonSerializer.Serialize(Data, CatalogCodec.JsonOptions);
        try
        {
            action();
            Data.LibraryRevision++;
            Catalog = ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog, Data);
            // Only unstarted plans containing changed exercises are rebuilt. Completed
            // workouts and their completion snapshots are NEVER modified.
            var key=Today.ToString("yyyy-MM-dd");
            var today=Data.Plans.FirstOrDefault(p=>p.Date==key);
            var slots=today?.Workouts.Where(w=>w.Status=="planned" &&
                w.Items.All(i=>i.Status=="pending") &&
                w.Items.Any(i=>affectedIds.Contains(i.ExerciseId))).ToList() ?? [];
            if (rebuildPlans && slots.Count>0)
            {
                try
                {
                    var fresh = _generator.Generate(Catalog, Preferences, EffectiveFavoriteIds, Data.Completions,Today);
                    foreach(var old in slots)
                    {
                        var index=today!.Workouts.IndexOf(old);
                        today.Workouts[index]=fresh.Workouts.First(w=>w.Slot==old.Slot);
                    }
                }
                catch(WorkoutUnavailableException)
                {
                    // The user's exclusion is more important than a generated offer.
                    // GetTodayAsync will retry invalid unstarted plans when the library permits.
                }
            }
            await SaveAsync();
        }
        catch
        {
            Data=JsonSerializer.Deserialize<LocalData>(backup,CatalogCodec.JsonOptions) ?? new LocalData();
            Catalog=ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog,Data);
            throw;
        }
    }

    /// <summary>
    /// Saves only the 3D pose, preserving all existing text, metadata and the
    /// current status. Used when editing directly from the catalog 3D viewer.
    /// </summary>
    public async Task SaveExercisePoseAsync(string exerciseId, MotionPose pose)
    {
        if (_baseCatalog.Exercises.Any(x => x.Id == exerciseId) || _archivedExercises.ContainsKey(exerciseId))
            throw new InvalidOperationException(AppLocalization.IsEnglish ? "Built-in exercises are read-only." : "Az alapgyakorlatok nem szerkeszthetők.");

        var existing = Data.UserExercises.FirstOrDefault(x =>
            x.Exercise.Id == exerciseId && x.Status != LibraryStatuses.Archived)
            ?? throw new InvalidOperationException(AppLocalization.Text("Validation016"));
        var draft = ExerciseLibraryRules.Clone(existing.Exercise);
        draft.Pose = BuiltInContentRules.ClonePose(pose);
        await SaveCustomExerciseAsync(draft, existing.Status);
    }

    // The 256-bit key is generated on-device and stored by Android KeyStore-backed
    // SecureStorage. It is never included in the JSON export.
    private const string BackupKeyId = "mozdulj-backup-hmac-v19";
    private static async Task<byte[]> GetBackupKeyAsync()
    {
        var saved=await SecureStorage.Default.GetAsync(BackupKeyId);
        if (!string.IsNullOrEmpty(saved))
        {
            var key=Convert.FromBase64String(saved);
            if(key.Length!=32) throw new InvalidDataException(AppLocalization.Text("Validation017"));
            return key;
        }
        var fresh=RandomNumberGenerator.GetBytes(32);
        await SecureStorage.Default.SetAsync(BackupKeyId,Convert.ToBase64String(fresh));
        return fresh;
    }
    /// <summary>Export backup with authenticated progression. The integrity key never leaves the device.</summary>
    public async Task<byte[]> ExportUserBackupAsync() =>
        LocalBackupCodec.Export(Data,await GetBackupKeyAsync());

    // Transient import feedback, intentionally excluded from user-data and backup schemas.
    public AudioRestoreCheck? LastAudioRestoreCheck { get; private set; }

    public async Task RestoreUserBackupAsync(Stream stream, bool recoveryAfterReinstall = false)
    {
        using var mem=new MemoryStream();
        var bytes=new byte[81920];int n;
        while((n=await stream.ReadAsync(bytes.AsMemory()))>0)
        {
            if(mem.Length+n>LocalBackupCodec.MaxBackupBytes)
                throw new InvalidDataException(AppLocalization.Text("SettingsUi071"));
            await mem.WriteAsync(bytes.AsMemory(0,n));
        }
        var json = System.Text.Encoding.UTF8.GetString(mem.ToArray());
        // Never silently skip the per-installation HMAC. A lost key after an
        // uninstall requires explicit emergency recovery confirmation in the UI.
        var restored = recoveryAfterReinstall
            ? LocalBackupCodec.RecoverAfterReinstall(json, _baseCatalog)
            : LocalBackupCodec.Import(json, _baseCatalog, await GetBackupKeyAsync());
        if (!recoveryAfterReinstall && restored.Preferences.UserId != Data.Preferences.UserId)
            throw new InvalidDataException(AppLocalization.Text("Validation018"));
        // A signed older backup cannot undo progress or re-award milestones.
        // Keep all existing completion IDs and dates when merging the backup.
        foreach(var completion in Data.Completions)
            if(!restored.Completions.Any(x=>x.ItemId==completion.ItemId))
                restored.Completions.Add(completion);
        restored.RecoveryDates=restored.RecoveryDates.Concat(Data.RecoveryDates).Distinct().ToList();
        restored.RewardProgress.ProtectedDates=restored.RewardProgress.ProtectedDates
            .Concat(Data.RewardProgress.ProtectedDates).Distinct().ToList();
        restored.RewardProgress.AvailableFreezes=Math.Min(Data.RewardProgress.AvailableFreezes,
            restored.RewardProgress.AvailableFreezes);
        restored.UnlockedBadgeIds=restored.UnlockedBadgeIds.Concat(Data.UnlockedBadgeIds).Distinct().ToList();
        foreach(var award in Data.MonthlyGoalAwards)
        {
            var older=restored.MonthlyGoalAwards.FirstOrDefault(x=>x.GoalId==award.GoalId &&
                x.EarnedMonth==award.EarnedMonth);
            if(older is null) restored.MonthlyGoalAwards.Add(award);
            else older.HighestTier=Math.Max(older.HighestTier,award.HighestTier);
        }
        foreach(var month in Data.MonthlyChallenges)
            if(!restored.MonthlyChallenges.Any(x=>x.Year==month.Year && x.Month==month.Month))
                restored.MonthlyChallenges.Add(month);
        foreach(var plan in Data.Plans)
            if(!restored.Plans.Any(x=>x.Date==plan.Date)) restored.Plans.Add(plan);
        // Lifetime XP is monotonic, even if the user imports an older backup.
        restored.RewardProgress.LifetimeXp=Math.Max(restored.RewardProgress.LifetimeXp,Data.RewardProgress.LifetimeXp);
        restored.RewardProgress.ProcessedFreezeMilestones=Math.Max(
            restored.RewardProgress.ProcessedFreezeMilestones,Data.RewardProgress.ProcessedFreezeMilestones);
        PassRewards.MergeHistory(restored,Data);
        Rewards.UnlockAchievements(restored,WorkoutDay.For(restored));
        // Signature and catalog validation must finish before interpreting filesystem references.
        // Save the report only after a successful transaction.
        var audioCheck = RelaxationAudioReferences.Reconcile(
            restored.Preferences, FileSystem.Current.AppDataDirectory);
        var previous=Data;
        if(Data.CatalogUpgradeNoticePending==true) restored.CatalogUpgradeNoticePending=true;
        try
        {
            Data=restored;
            Catalog=ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog,Data);
            // A restore does not award again for thresholds already processed in the backup.
            await SaveAsync();
            AppLocalization.Apply(Data.ApplicationLanguage);
#if ANDROID
            Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.Schedule(Preferences);
#endif
            LastAudioRestoreCheck = audioCheck;
        }
        catch
        {
            Data=previous;
            AppLocalization.Apply(Data.ApplicationLanguage);
            Catalog=ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog,Data);
            throw;
        }
    }

    public async Task SetBuiltInEnabledAsync(string id, bool enabled)
    {
        if (!_baseCatalog.Exercises.Any(e=>e.Id==id))
            throw new InvalidOperationException(AppLocalization.Text("Validation019"));
        await ChangeLibraryAsync(() =>
        {
            Data.DisabledBuiltInIds.Remove(id);
            if(!enabled) Data.DisabledBuiltInIds.Add(id);
        },[id]);
    }

    public async Task SaveCustomExerciseAsync(Exercise draft, string status)
    {
        if (!RepetitionDirections.TryCanonicalize(draft.RepTargets ?? [],out var canonicalTargets))
            throw new InvalidOperationException(AppLocalization.Text("RepInvalid"));
        draft.RepTargets=canonicalTargets;
        if (draft.TimeTargets is not null && (draft.Measure!="time" || !TimedTargets.IsValid(draft.TargetSeconds,draft.TimeTargets) || draft.EstimatedSeconds<draft.TargetSeconds))
            throw new InvalidOperationException(AppLocalization.Text("TimeTargetsInvalid"));
        if (draft.Regions.Any(r=>!RegionTaxonomy.IsDetail(r)))
            throw new InvalidOperationException(AppLocalization.IsEnglish ? "Choose body parts from the fixed list." : "A testrészeket a fix listából válaszd ki.");
        if (status is not (LibraryStatuses.Draft or LibraryStatuses.Active or LibraryStatuses.Disabled))
            throw new InvalidOperationException(AppLocalization.Text("Validation020"));
        if (status == LibraryStatuses.Active)
        {
            var result=ExerciseLibraryRules.ValidateForActivation(draft);
            if(!result.IsValid) throw new InvalidOperationException(string.Join("\n",result.Errors));
        }
        if (!draft.Id.StartsWith("user-",StringComparison.Ordinal))
            throw new InvalidOperationException(AppLocalization.Text("Validation021"));
        if (_baseCatalog.Exercises.Any(e=>e.Id==draft.Id))
            throw new InvalidOperationException(AppLocalization.Text("Validation022"));
        await ChangeLibraryAsync(() =>
        {
            var existing=Data.UserExercises.FirstOrDefault(x=>x.Exercise.Id==draft.Id);
            if (existing?.Status == LibraryStatuses.Archived)
                throw new InvalidOperationException(AppLocalization.Text("Validation023"));
            var value=ExerciseLibraryRules.Clone(draft);
            value.Revision=(existing?.Exercise.Revision ?? 0)+1;
            if(existing == null) Data.UserExercises.Add(new UserExerciseEntry
                {Exercise=value,Status=status});
            else { existing.Exercise=value;existing.Status=status;existing.ModifiedAtUtc=DateTimeOffset.UtcNow; }
        },[draft.Id]);
    }

    public Task ArchiveCustomExerciseAsync(string id)
    {
        var record=Data.UserExercises.FirstOrDefault(x=>x.Exercise.Id==id && x.Status!=LibraryStatuses.Archived)
            ?? throw new InvalidOperationException(AppLocalization.Text("Validation024"));
        return ChangeLibraryAsync(() =>
        {
            record.Status=LibraryStatuses.Archived;
            record.ModifiedAtUtc=DateTimeOffset.UtcNow;
            Data.FavoriteIds.Remove(id);
        },[id]);
    }

    public Task SetCustomEnabledAsync(string id,bool enabled)
    {
        var record=Data.UserExercises.FirstOrDefault(x=>x.Exercise.Id==id && x.Status is
            (LibraryStatuses.Active or LibraryStatuses.Disabled))
            ?? throw new InvalidOperationException(AppLocalization.Text("Validation025"));
        if(enabled)
        {
            var check=ExerciseLibraryRules.ValidateForActivation(record.Exercise);
            if(!check.IsValid) throw new InvalidOperationException(string.Join("\n",check.Errors));
        }
        return ChangeLibraryAsync(() =>
        {
            record.Status=enabled?LibraryStatuses.Active:LibraryStatuses.Disabled;
            record.ModifiedAtUtc=DateTimeOffset.UtcNow;
        },[id]);
    }

    /// <summary>Imports library envelope. append skips conflicts; merge updates own IDs;
    /// replace archives local own items, then imports the new ones. Never replaces built-ins.</summary>
    public async Task<(int previous,int current)> ImportCatalogAsync(Stream input,string mode="merge")
    {
        if(mode is not ("append" or "merge" or "replace"))
            throw new InvalidOperationException(AppLocalization.Text("Validation026"));
        using var memory=new MemoryStream();
        var buffer=new byte[81920];int length;
        while((length=await input.ReadAsync(buffer.AsMemory()))!=0)
        {
            if(memory.Length+length>CatalogCodec.MaximumCatalogBytes)
                throw new InvalidDataException(AppLocalization.Text("Validation027"));
            await memory.WriteAsync(buffer.AsMemory(0,length));
        }
        var json=System.Text.Encoding.UTF8.GetString(memory.ToArray());
        ExerciseLibraryPackage package;
        using(var root=JsonDocument.Parse(json))
        {
            if(root.RootElement.TryGetProperty("format",out _))
                package=JsonSerializer.Deserialize<ExerciseLibraryPackage>(json,CatalogCodec.JsonOptions)
                    ?? throw new InvalidDataException(AppLocalization.Text("Validation028"));
            else
            {
                // Legacy v3 catalog: existing built-in IDs are ignored, imported new IDs
                // are converted to user IDs. This never mutates a protected definition.
                var legacy=CatalogCodec.Parse(json);
                var known=_baseCatalog.Exercises.Select(x=>x.Id).Concat(CatalogArchiveMigration.Aliases(_baseCatalog).Keys).ToHashSet(StringComparer.Ordinal);
                package=new ExerciseLibraryPackage
                {
                    BuiltInCatalogVersion=_baseCatalog.CatalogVersion,
                    BuiltInSnapshot=_baseCatalog.Exercises,
                    DisabledBuiltInIds=Data.DisabledBuiltInIds.ToList(),
                    UserExercises=legacy.Exercises.Where(e=>!known.Contains(e.Id) && e.Supersedes is null).Select(e=>
                    {
                        var copy=ExerciseLibraryRules.Clone(e);
                        copy.Id=copy.Id.StartsWith("user-",StringComparison.Ordinal)?copy.Id:"user-"+copy.Id;
                        return new UserExerciseEntry { Exercise=copy,Status=LibraryStatuses.Active };
                    }).ToList()
                };
            }
        }
        var discardedLegacyOverrides=CatalogArchiveMigration.UpgradePackage(_baseCatalog,package);
        ExerciseLibraryRules.ValidateLibraryPackage(package,_baseCatalog);
        foreach(var entry in package.UserExercises)
        {
            if (!RepetitionDirections.TryCanonicalize(entry.Exercise.RepTargets,out var canonicalTargets))
                throw new InvalidDataException(AppLocalization.Format("RepImportInvalid",entry.Exercise.DisplayName));
            entry.Exercise.RepTargets=canonicalTargets;
            var e=entry.Exercise;
            if(e.TimeTargets is not null && (e.Measure!="time" || !TimedTargets.IsValid(e.TargetSeconds,e.TimeTargets) || e.EstimatedSeconds<e.TargetSeconds))
                throw new InvalidDataException(AppLocalization.Text("TimeTargetsInvalid"));
        }
        if (package.UserExercises.Any(x=>x.Exercise.Regions.Any(r=>!RegionTaxonomy.IsDetail(r))))
            throw new InvalidDataException(AppLocalization.IsEnglish ? "The imported library contains unsupported body parts." : "Az importált gyakorlattár nem támogatott testrészeket tartalmaz.");
        var previous=Catalog.Exercises.Count;
        var affected=Data.UserExercises.Select(e=>e.Exercise.Id)
            .Concat(package.UserExercises.Select(x=>x.Exercise.Id))
            .Concat(Data.DisabledBuiltInIds).Concat(package.DisabledBuiltInIds).ToHashSet(StringComparer.Ordinal);
        await ChangeLibraryAsync(() =>
        {
            if(discardedLegacyOverrides) Data.CatalogUpgradeNoticePending=true;
            if(mode=="replace")
            {
                foreach(var existing in Data.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
                {
                    existing.Status=LibraryStatuses.Archived;
                    existing.ModifiedAtUtc=DateTimeOffset.UtcNow;
                }
            }
            var local=Data.UserExercises.ToDictionary(x=>x.Exercise.Id,StringComparer.Ordinal);
            foreach(var imported in package.UserExercises.Where(x=>x.Status!=LibraryStatuses.Archived))
            {
                if(local.TryGetValue(imported.Exercise.Id,out var old))
                {
                    if(mode=="append") continue;
                    old.Exercise=ExerciseLibraryRules.Clone(imported.Exercise);
                    old.Status=imported.Status;
                    old.ModifiedAtUtc=DateTimeOffset.UtcNow;
                }
                else Data.UserExercises.Add(new UserExerciseEntry
                {
                    Exercise=ExerciseLibraryRules.Clone(imported.Exercise),Status=imported.Status,
                    CreatedAtUtc=imported.CreatedAtUtc,ModifiedAtUtc=imported.ModifiedAtUtc
                });
            }
            if(mode=="replace" || mode=="merge")
                Data.DisabledBuiltInIds=package.DisabledBuiltInIds.ToList();
            else
                Data.DisabledBuiltInIds=Data.DisabledBuiltInIds.Union(package.DisabledBuiltInIds).ToList();
            Data.BuiltInContentOverrides.Clear();
        },affected);
        return(previous,Catalog.Exercises.Count);
    }

    /// <summary>Self-contained one-file export with built-in snapshot, statuses and custom poses.</summary>
    public Task<byte[]> ExportCatalogBytesAsync()
    {
        var package=new ExerciseLibraryPackage
        {
            BuiltInCatalogVersion=_baseCatalog.CatalogVersion,
            BuiltInSnapshot=_baseCatalog.Exercises,
            DisabledBuiltInIds=Data.DisabledBuiltInIds.ToList(),
            BuiltInContentOverrides=[],
            UserExercises=Data.UserExercises.Select(x=>new UserExerciseEntry
            {
                Exercise=ExerciseLibraryRules.Clone(x.Exercise),Status=x.Status,
                CreatedAtUtc=x.CreatedAtUtc,ModifiedAtUtc=x.ModifiedAtUtc
            }).ToList()
        };
        ExerciseLibraryRules.ValidateLibraryPackage(package,_baseCatalog);
        var json=JsonSerializer.Serialize(package,CatalogCodec.JsonOptions);
        return Task.FromResult(System.Text.Encoding.UTF8.GetBytes(json));
    }

    public async Task SaveAsync(bool doNotOverwriteBackup=false)
    {
        await _gate.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(Data, CatalogCodec.JsonOptions);
            await AtomicWriteAsync(UserPath, json, !doNotOverwriteBackup);
        }
        finally { _gate.Release(); }
    }

    private static async Task AtomicWriteAsync(string path, string content, bool backupExisting=true)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = path + ".tmp";
        await File.WriteAllTextAsync(temp, content);
        if (backupExisting && File.Exists(path)) File.Copy(path, path + ".bak", overwrite:true);
        File.Move(temp, path, overwrite:true);
    }
}
