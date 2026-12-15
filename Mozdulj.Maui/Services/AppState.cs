using System.Text.Json;
using Mozdulj.Core;
using Microsoft.Maui.Storage;

namespace Mozdulj.Maui.Services;

public sealed class AppState
{
    private readonly SemaphoreSlim _gate = new(1,1);
    private readonly StateMutationGate _mutations = new();
    private readonly PlanGenerator _generator = new();
    private readonly WorkoutCustomization _customization = new();
    private string CatalogPath => Path.Combine(FileSystem.Current.AppDataDirectory, "exercises.catalog.json");
    private string UserPath => Path.Combine(FileSystem.Current.AppDataDirectory, "user-data.json");
    private ExerciseCatalog _baseCatalog = new();
    private Dictionary<string,Exercise> _archivedExercises = new(StringComparer.Ordinal);
    public ExerciseCatalog BuiltInCatalog => _baseCatalog;
    public ExerciseCatalog Catalog { get; private set; } = new();
    public IReadOnlyList<UserExerciseEntry> CustomExercises => Data.UserExercises;
    public IEnumerable<(Exercise Exercise, bool BuiltIn, string Status)> LibraryItems =>
        ExerciseLibraryProjection.Items(_baseCatalog, Data);
    public LocalData Data { get; private set; } = new();
    public UserPreferences Preferences => Data.Preferences;
    private readonly TimeProvider _clock;

    public AppState() : this(TimeProvider.System) { }

    public AppState(TimeProvider clock)
    {
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
    }

    public DateOnly Today => WorkoutDay.For(Data, _clock);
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
        var active = await LocalCatalogStore.LoadAsync(CatalogPath, bundledJson, bundledVersion);
        bool readFromBackup = false;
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
        (Data, readFromBackup) = await LocalUserStore.LoadAsync(UserPath, Data);
        (Data, Catalog, var needsInitialSave) = UserStartupMigration.Apply(Data, _baseCatalog, bundledVersion,
            File.Exists(UserPath), readFromBackup);
        if (needsInitialSave) await SaveAsync(readFromBackup);
#if ANDROID
        await Microsoft.Maui.ApplicationModel.MainThread.InvokeOnMainThreadAsync(() =>
            Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.Schedule(Preferences));
#endif
    }

    public Task SetNicknameAsync(string? value) =>
        _mutations.RunAsync(async () =>
        {
            var previous=Data.Preferences.Nickname;
            Data.Preferences.Nickname=ProfileNickname.Normalize(value);
            try { await SaveAsync(); }
            catch { Data.Preferences.Nickname=previous; throw; }
        });

    public Task SetApplicationLanguageAsync(string language) =>
        _mutations.RunAsync(async () =>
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
        });

    private void RequireSetup()
    {
        if (!Data.OnboardingCompleted)
            throw new InvalidOperationException(AppLocalization.Text("Validation005"));
    }

    /// <summary>Only an explicit first-run Save unlocks the daily plan and monthly goals.</summary>
    public Task CompleteInitialSetupAsync(UserPreferences chosen) =>
        _mutations.RunAsync(async () =>
        {
            var previousPreferences = Data.Preferences;
            Data.Preferences = ProfileSetup.CreatePreferences(Data, Catalog, chosen);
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
        });

    public Task<MonthlyChallengeSet> GetMonthlyChallengesAsync() => _mutations.RunAsync(GetMonthlyChallengesCoreAsync);

    private async Task<MonthlyChallengeSet> GetMonthlyChallengesCoreAsync()
    {
        RequireSetup();
        var today = Today;
        bool already = Data.MonthlyChallenges.Any(x => x.Year==today.Year && x.Month==today.Month);
        var set = MonthlyChallengePlanner.EnsureMonth(Data,Catalog,today);
        bool awarded = MonthlyChallengePlanner.UpdateAwards(Data,Catalog,set);
        if (!already || awarded) await SaveAsync();
        return set;
    }

    public Task<DailyPlan> GetTodayAsync() =>
        _mutations.RunAsync(async () =>
        {
            RequireSetup();
            var today = Today;
            await GetMonthlyChallengesCoreAsync();
            // Process only *elapsed* missed days; never take XP away.
            if (Rewards.ProtectMissedDays(Data, today) > 0)
                await SaveAsync();
            return await DailyPlanProvider.GetAsync(Data, Catalog, today, _generator, () => SaveAsync());
        });


    /// <summary>
    /// Regenerate today's offers ONLY after an explicit profile confirmation. Already
    /// started/completed workouts and their completion records are never touched.
    /// </summary>
    public Task<int> ApplySettingsToUnstartedTodayAsync() =>
        _mutations.RunAsync(async () =>
        {
            var date=Today;
            var rebuilt = ProfilePlanRefresh.Rebuild(Data, Catalog, date, _generator);
            if (rebuilt > 0) await SaveAsync();
            return rebuilt;
        });

    /// <summary>Transactional profile update. Today's unstarted workouts and the
    /// current month's challenge set are changed only if the user opted in.</summary>
    public Task<(int RebuiltWorkouts, bool RebuiltMonth)> UpdatePreferencesAsync(
        UserPreferences chosen, bool? applyToday, bool replaceCurrentMonth) =>
        _mutations.RunAsync(async () =>
        {
            RequireSetup();
            ProfileUpdate.Validate(chosen);
            var oldJson=JsonSerializer.Serialize(Data,CatalogCodec.JsonOptions);
            var day=Today;
            int rebuilt=0;
            try
            {
                rebuilt = ProfileUpdate.Apply(Data, Catalog, chosen, applyToday, replaceCurrentMonth, day, _generator);
                await SaveAsync();
                return (rebuilt,replaceCurrentMonth);
            }
            catch
            {
                Data=JsonSerializer.Deserialize<LocalData>(oldJson,CatalogCodec.JsonOptions)!;
                throw;
            }
        });

    /// <summary>Keep today's saved time/difficulty/equipment snapshot when the user
    /// declined applying new profile settings to today's already offered plans.</summary>
    public UserPreferences PreferencesForWorkout(Workout workout) =>
        WorkoutPreferenceSnapshot.Resolve(Data, workout, Today);

    public int MaximumMandatoryExercisesFor(Workout workout) =>
        WorkoutPreferenceSnapshot.MaximumMandatoryExercisesFor(Data, workout, Today);

    public IReadOnlyList<Exercise> EligibleMandatoryExercises(Workout workout) =>
        WorkoutPreferenceSnapshot.EligibleMandatoryExercises(Data, Catalog, workout, Today);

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

    public Task RecomposeWorkoutWithFocusAsync(Workout workout,IReadOnlyList<string> focus) =>
        _mutations.RunAsync(async () =>
        {
            var day=Today;
            var plan=Data.Plans.FirstOrDefault(p=>p.Date==day.ToString("yyyy-MM-dd"));
            if(plan is null || !plan.Workouts.Contains(workout))
                throw new InvalidOperationException(AppLocalization.Text("Validation011"));
            var revised=_generator.RecomposeWithFocus(Catalog,PreferencesForWorkout(workout),workout,focus,
                EffectiveFavoriteIds,Data.Completions,day);
            await WorkoutEditTransaction.RunAsync(workout, () =>
            {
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
            }, () => SaveAsync());
        });

    public Task RecomposeWorkoutWithRequiredAsync(Workout workout, IReadOnlyCollection<string> ids) =>
        _mutations.RunAsync(async () =>
        {
            var today=Today;
            var plan=Data.Plans.FirstOrDefault(p=>p.Date==today.ToString("yyyy-MM-dd"));
            if(plan is null || !plan.Workouts.Contains(workout))
                throw new InvalidOperationException(AppLocalization.Text("Validation011"));
            var revised=_generator.RecomposeWithRequired(Catalog, PreferencesForWorkout(workout), workout, ids,
                EffectiveFavoriteIds, Data.Completions,today);
            await WorkoutEditTransaction.RunAsync(workout, () =>
            {
                workout.Items=revised.Items;
                workout.PlanningNote=revised.PlanningNote;
                workout.TargetMinutes=revised.TargetMinutes;
                workout.MaximumDifficulty=revised.MaximumDifficulty;
                workout.TransitionSeconds=revised.TransitionSeconds;
                workout.AvailableEquipmentAtGeneration=revised.AvailableEquipmentAtGeneration;
                workout.CurrentIndex=0;
                workout.RemainingSeconds=0;
                workout.ManuallyRemovedCount=0;
            }, () => SaveAsync());
        });

    public Exercise? FindExercise(string id) => Catalog.Exercises.FirstOrDefault(e => e.Id == id);

    // Only saved workout playback/history may resolve frozen definitions. Never expose them to the library/editor.
    public Exercise? FindWorkoutExercise(string id) => FindExercise(id) ??
        _baseCatalog.Exercises.FirstOrDefault(e=>e.Id==id) ??
        Data.UserExercises.FirstOrDefault(e=>e.Exercise.Id==id)?.Exercise ??
        _archivedExercises.GetValueOrDefault(id);

    public Task AcknowledgeCatalogUpgradeAsync() =>
        _mutations.RunAsync(async () =>
        {
            if(Data.CatalogUpgradeNoticePending!=true) return;
            Data.CatalogUpgradeNoticePending=null;
            try { await SaveAsync(); }
            catch { Data.CatalogUpgradeNoticePending=true; throw; }
        });

    public IReadOnlyList<Exercise> GetReplacementCandidates(Workout workout, WorkoutItem item) =>
        _customization.Alternatives(Catalog, PreferencesForWorkout(workout), workout, item, EffectiveFavoriteIds);

    public Task ReplaceWorkoutItemAsync(Workout workout, WorkoutItem item, string newExerciseId) =>
        _mutations.RunAsync(async () =>
        {
            var replacement = FindExercise(newExerciseId)
                ?? throw new InvalidOperationException(AppLocalization.Text("Validation012"));
            await WorkoutEditTransaction.RunAsync(workout, () =>
                _customization.Replace(Catalog, PreferencesForWorkout(workout), workout, item, replacement, EffectiveFavoriteIds),
                () => SaveAsync());
        });

    public Task MoveWorkoutItemAsync(Workout workout, string itemId, string beforeId) =>
        _mutations.RunAsync(async () =>
        {
            await WorkoutEditTransaction.RunAsync(workout, () => WorkoutPlanEditing.MoveBefore(Catalog,workout,itemId,beforeId),
                () => SaveAsync());
        });

    public Task<int> RemoveWorkoutItemAsync(Workout workout,WorkoutItem item) =>
        _mutations.RunAsync(async () =>
        {
            return await WorkoutEditTransaction.RunAsync(workout, () => WorkoutPlanEditing.Remove(Catalog,workout,item),
                () => SaveAsync());
        });

    public bool IsFavorite(string id) => EffectiveFavoriteIds.Contains(id);

    public Task ToggleFavoriteAsync(string id) =>
        _mutations.RunAsync(async () =>
        {
            var previous = Data.FavoriteIds.ToList();
            try
            {
                ExerciseConsolidation.ToggleFavorite(Catalog,Data.FavoriteIds,id);
                await SaveAsync();
            }
            catch { Data.FavoriteIds = previous; throw; }
        });

    public Task<int> CompleteItemAsync(Workout workout, WorkoutItem item, bool finalize=false, DateOnly? sessionDay=null,
        Func<bool>? canCommit=null) =>
        _mutations.RunAsync(async () =>
        {
            if(canCommit is not null && !canCommit())throw new OperationCanceledException();
            // An open player passes its original exercise day, even after midnight.
            var day=sessionDay??Today;
            return await WorkoutItemCompletion.CompleteAsync(Data, Catalog, workout, item, finalize, day,
                FindWorkoutExercise, () => SaveAsync());
        });

    public Task<bool> SkipWorkoutItemAsync(Workout workout,WorkoutItem item,DateOnly? sessionDay=null) =>
        _mutations.RunAsync(() =>
        {
            var day=sessionDay??Today;
            if(!WorkoutDay.CanResolveItem(Data,workout,item,day))return Task.FromResult(false);
            return PassRewards.SpendAndSaveAsync(Data,workout,item,last=>last?FinishWorkoutOnDayAsync(workout,day):SaveAsync());
        });

    public Task FinishWorkoutAsync(Workout workout,DateOnly? sessionDay=null) =>
        _mutations.RunAsync(() =>
        {
            var day=sessionDay??Today;
            return WorkoutProgressTransaction.RunAsync(Data,workout,null,()=>FinishWorkoutOnDayAsync(workout,day));
        });

    private async Task FinishWorkoutOnDayAsync(Workout workout, DateOnly finishedOn)
    {
        WorkoutCompletion.Finish(Data, Catalog, workout, finishedOn);
        await SaveAsync();
    }

    /// <summary>Creates the day's recovery workout only when requested, then keeps its
    /// progress and timer in the same persisted daily plan as the regular sessions.</summary>
    public Task<Workout> GetRecoveryWorkoutAsync(string? recoverySource=null) =>
        _mutations.RunAsync(async () =>
        {
            RequireSetup();
            var day = Today;
            return await RecoveryWorkoutProvider.GetAsync(Data, Catalog, day, recoverySource, () => SaveAsync());
        });

    /// <summary>Writes library changes to user-data.json. Built-in definitions remain immutable.</summary>
    private async Task ChangeLibraryAsync(Action action, IReadOnlyCollection<string> affectedIds, bool rebuildPlans=true)
    {
        var previousCatalog=Catalog;
        var day=Today;
        try
        {
            await LibraryChangeTransaction.RunAsync(Data,day,() =>
            {
                action();
                Data.LibraryRevision++;
                Catalog=ExerciseLibraryRules.BuildEffectiveCatalog(_baseCatalog,Data);
                LibraryPlanRefresh.RebuildAffected(Data,Catalog,day,affectedIds,rebuildPlans,_generator);
                return true;
            },()=>SaveAsync());
        }
        catch
        {
            Catalog=previousCatalog;
            throw;
        }
    }

    /// <summary>
    /// Saves only the 3D pose, preserving all existing text, metadata and the
    /// current status. Used when editing directly from the catalog 3D viewer.
    /// </summary>
    public Task SaveExercisePoseAsync(string exerciseId, MotionPose pose) =>
        _mutations.RunAsync(async () =>
        {
            RequireEditableExerciseId(exerciseId);

            var existing = Data.UserExercises.FirstOrDefault(x =>
                x.Exercise.Id == exerciseId && x.Status != LibraryStatuses.Archived)
                ?? throw new InvalidOperationException(AppLocalization.Text("Validation016"));
            var draft = ExerciseLibraryRules.Clone(existing.Exercise);
            draft.Pose = BuiltInContentRules.ClonePose(pose);
            CustomExerciseEditing.ValidateDraft(_baseCatalog, draft, existing.Status);
            await ChangeLibraryAsync(() => CustomExerciseEditing.Save(Data, draft, existing.Status), [draft.Id]);
        });

    /// <summary>Export backup with authenticated progression. The integrity key never leaves the device.</summary>
    public Task<byte[]> ExportUserBackupAsync() =>
        _mutations.RunAsync(async () =>
        {
            var key=await BackupKeyStore.GetAsync();
            return LocalBackupCodec.Export(Data,key);
        });

    // Transient import feedback, intentionally excluded from user-data and backup schemas.
    public AudioRestoreCheck? LastAudioRestoreCheck { get; private set; }

    public Task RestoreUserBackupAsync(Stream stream, bool recoveryAfterReinstall = false) =>
        _mutations.RunAsync(async () =>
        {
            var json = await BackupStreamReader.ReadAsync(stream);
            // Never silently skip the per-installation HMAC. A lost key after an
            // uninstall requires explicit emergency recovery confirmation in the UI.
            var restored = recoveryAfterReinstall
                ? LocalBackupCodec.RecoverAfterReinstall(json, _baseCatalog)
                : LocalBackupCodec.Import(json, _baseCatalog, await BackupKeyStore.GetAsync());
            foreach(var entry in restored.UserExercises)
                RequireEditableExerciseId(entry.Exercise.Id);
            BackupProgressMerge.Apply(restored, Data, recoveryAfterReinstall);
            // Signature and catalog validation must finish before interpreting filesystem references.
            // Save the report only after a successful transaction.
            var audioCheck = RelaxationAudioReferences.Reconcile(
                restored.Preferences, FileSystem.Current.AppDataDirectory);
            if(Data.CatalogUpgradeNoticePending==true) restored.CatalogUpgradeNoticePending=true;
            // Keep the live profile and effective catalog intact until the candidate
            // has been validated and written. Hold the file gate through publication.
            await _gate.WaitAsync();
            try
            {
                await BackupRestoreTransaction.RunAsync(restored,_baseCatalog,
                    candidate=>AtomicFileStore.WriteAsync(UserPath,
                        JsonSerializer.Serialize(candidate,CatalogCodec.JsonOptions)),
                    (candidate,catalog)=>{Data=candidate;Catalog=catalog;});
            }
            finally { _gate.Release(); }

            // Persistence is the commit boundary. A platform-side failure must not
            // restore stale in-memory data after the new data has been written.
            LastAudioRestoreCheck = audioCheck;
            AppLocalization.Apply(Data.ApplicationLanguage);
    #if ANDROID
            Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.Schedule(Preferences);
    #endif
        });

    public Task SetBuiltInEnabledAsync(string id, bool enabled) =>
        _mutations.RunAsync(() =>
        {
            ExerciseLibraryStatus.ValidateBuiltIn(_baseCatalog, id);
            return ChangeLibraryAsync(() => ExerciseLibraryStatus.SetBuiltIn(Data, id, enabled), [id]);
        });

    public Task SaveCustomExerciseAsync(Exercise draft, string status) =>
        _mutations.RunAsync(async () =>
        {
            RequireEditableExerciseId(draft.Id);
            var prepared=CustomExerciseEditing.PrepareDraft(_baseCatalog,draft,status);
            await ChangeLibraryAsync(() => CustomExerciseEditing.Save(Data, prepared, status), [prepared.Id]);
        });

    // Archived bundled IDs may also have a user- prefix. Never use the prefix
    // alone as proof that an exercise belongs to the editable user library.
    private void RequireEditableExerciseId(string id)
    {
        if(_archivedExercises.ContainsKey(id))
            throw new InvalidOperationException(AppLocalization.IsEnglish ? "Built-in exercises are read-only." : "Az alapgyakorlatok nem szerkeszthetők.");
        CustomExerciseEditing.RequireCustomId(_baseCatalog,id);
    }

    public bool CanEditCustomExercise(string id) =>
        !_archivedExercises.ContainsKey(id) &&
        !_baseCatalog.Exercises.Any(e=>e.Id==id || (e.Supersedes?.Contains(id)??false)) &&
        id.StartsWith("user-",StringComparison.Ordinal) &&
        Data.UserExercises.Any(x=>x.Exercise.Id==id && x.Status!=LibraryStatuses.Archived);

    public Task ArchiveCustomExerciseAsync(string id) =>
        _mutations.RunAsync(() =>
        {
            RequireEditableExerciseId(id);
            var record = ExerciseLibraryStatus.FindArchivable(Data, id);
            return ChangeLibraryAsync(() => ExerciseLibraryStatus.Archive(Data, record, id), [id]);
        });

    public Task SetCustomEnabledAsync(string id, bool enabled) =>
        _mutations.RunAsync(() =>
        {
            RequireEditableExerciseId(id);
            var record = ExerciseLibraryStatus.FindToggleable(Data, id, enabled);
            return ChangeLibraryAsync(() => ExerciseLibraryStatus.SetCustom(record, enabled), [id]);
        });

    /// <summary>Imports library envelope. append skips conflicts; merge updates own IDs;
    /// replace archives local own items, then imports the new ones. Never replaces built-ins.</summary>
    public Task<(int previous,int current)> ImportCatalogAsync(Stream input,string mode="merge") =>
        _mutations.RunAsync(async () =>
        {
            var (package, discardedLegacyOverrides) = await ExerciseLibraryImport.ReadAsync(input, _baseCatalog, Data, mode);
            foreach(var entry in package.UserExercises)
                RequireEditableExerciseId(entry.Exercise.Id);
            var previous=Catalog.Exercises.Count;
            var affected=Data.UserExercises.Select(e=>e.Exercise.Id)
                .Concat(package.UserExercises.Select(x=>x.Exercise.Id))
                .Concat(Data.DisabledBuiltInIds).Concat(package.DisabledBuiltInIds).ToHashSet(StringComparer.Ordinal);
            await ChangeLibraryAsync(() =>
            {
                ExerciseLibraryImport.Apply(Data, package, mode, discardedLegacyOverrides);
            },affected);
            return(previous,Catalog.Exercises.Count);
        });

    /// <summary>Self-contained one-file export with built-in snapshot, statuses and custom poses.</summary>
    public Task<byte[]> ExportCatalogBytesAsync() =>
        _mutations.RunAsync(() => Task.FromResult(ExerciseLibraryProjection.Export(_baseCatalog,Data)));

    /// <summary>Serialize player checkpoints with domain mutations, not only file writes.
    /// Domain operations already inside the mutation gate must use SaveAsync directly.</summary>
    public Task SavePlaybackCheckpointAsync() => _mutations.RunAsync(() => SaveAsync());

    public Task RestartRecoveryAsync(Workout workout) =>
        _mutations.RunAsync(() => RecoveryRoutine.RestartAndSaveAsync(workout, () => SaveAsync()));

    /// <summary>Persist countdown transitions within the same gate as rewards and other mutations.</summary>
    public Task<bool> AdvancePlaybackCountdownAsync(Workout workout) =>
        _mutations.RunAsync<bool>(() => WorkoutPlayback.AdvanceCountdownAsync(workout, () => SaveAsync()));

    public async Task SaveAsync(bool doNotOverwriteBackup=false)
    {
        await _gate.WaitAsync();
        try
        {
            var json = JsonSerializer.Serialize(Data, CatalogCodec.JsonOptions);
            await AtomicFileStore.WriteAsync(UserPath, json, !doNotOverwriteBackup);
        }
        finally { _gate.Release(); }
    }
}
