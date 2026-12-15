using System.Text.Json;
using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class AppStateInitializationTests
{
    private static TimeProvider Clock(int hour=3)=>new FixedClock(new DateTimeOffset(2027,1,1,hour,0,0,TimeSpan.Zero));

    [Fact]
    public async Task FirstLaunchPersistsBeforeReturningWithoutCreatingDailyGoals()
    {
        var store=new MemoryStore();
        var result=await AppStateInitialization.LoadAsync(store,Clock());
        Assert.False(result.Data.OnboardingCompleted);
        Assert.Empty(result.Data.Plans);
        Assert.Empty(result.Data.MonthlyChallenges);
        Assert.Equal(1,store.Writes);
        Assert.Equal(result.Data.Preferences.UserId,store.Saved!.Preferences.UserId);
        Assert.NotSame(result.Data,store.Saved);
    }

    [Fact]
    public async Task FailedInitialWriteDoesNotReturnCandidateAndCanRetry()
    {
        var store=new MemoryStore{FailWrites=true};
        await Assert.ThrowsAsync<IOException>(()=>AppStateInitialization.LoadAsync(store,Clock()));
        Assert.Null(store.Saved);
        store.FailWrites=false;
        var result=await AppStateInitialization.LoadAsync(store,Clock());
        Assert.Equal(result.Data.Preferences.UserId,store.Saved!.Preferences.UserId);
        Assert.Equal(1,store.Writes);
    }

    [Fact]
    public async Task BackupRecoveryPreservesRecoveryCopy()
    {
        var store=new MemoryStore{Saved=new LocalData(),Recovered=true};
        await AppStateInitialization.LoadAsync(store,Clock());
        Assert.True(store.PreservedRecoveryCopy);
        Assert.Equal(1,store.Writes);
    }

    [Theory]
    [InlineData(2,2026,12)]
    [InlineData(3,2027,1)]
    public async Task StartupMonthlyGoalsUseInjectedDayBoundary(int hour,int year,int month)
    {
        var data=new LocalData{OnboardingCompleted=true,ApplicationLanguage="hu"};
        data.Preferences.DayBoundaryMinutes=180;
        var store=new MemoryStore{Saved=data};
        var result=await AppStateInitialization.LoadAsync(store,Clock(hour));
        var goals=Assert.Single(result.Data.MonthlyChallenges);
        Assert.Equal(year,goals.Year);
        Assert.Equal(month,goals.Month);
        Assert.Empty(result.Data.Plans);
    }

    [Fact]
    public async Task UnchangedWarmLaunchDoesNotRewriteUserData()
    {
        var store=new MemoryStore();
        await AppStateInitialization.LoadAsync(store,Clock());
        await AppStateInitialization.LoadAsync(store,Clock());
        Assert.Equal(1,store.Writes);
    }

    [Fact]
    public async Task MilestoneRepairIsPersistedEvenWithoutNewBadges()
    {
        var store=new MemoryStore();
        await AppStateInitialization.LoadAsync(store,Clock());
        store.Saved!.RewardProgress.LifetimeXp=1800;
        store.Saved.RewardProgress.ProcessedFreezeMilestones=0;
        await AppStateInitialization.LoadAsync(store,Clock());
        Assert.True(store.Saved.RewardProgress.ProcessedFreezeMilestones>0);
        Assert.Equal(2,store.Writes);
        await AppStateInitialization.LoadAsync(store,Clock());
        Assert.Equal(2,store.Writes);
    }

    private sealed class FixedClock(DateTimeOffset now):TimeProvider
    {
        public override DateTimeOffset GetUtcNow()=>now;
        public override TimeZoneInfo LocalTimeZone=>TimeZoneInfo.Utc;
    }

    private sealed class MemoryStore:IAppStateStore
    {
        public LocalData? Saved{get;set;}
        public bool Recovered{get;set;}
        public bool FailWrites{get;set;}
        public bool PreservedRecoveryCopy{get;private set;}
        public int Writes{get;private set;}
        public bool UserFileExists=>Saved is not null;
        public Task<string> ReadBundledCatalogAsync()=>Task.FromResult("{\"catalogVersion\":1}");
        public Task<string> ReadBundledArchiveAsync()=>throw new InvalidOperationException("Unexpected archive read.");
        public Task<ExerciseCatalog> LoadCatalogAsync(string json,int version)=>Task.FromResult(new ExerciseCatalog{CatalogVersion=version});
        public Task<(LocalData Data,bool ReadFromBackup)> LoadUserAsync(LocalData fallback)=>
            Task.FromResult((Saved is null?fallback:Copy(Saved),Recovered));
        public Task SaveUserAsync(LocalData data,bool preserveRecoveryCopy=false)
        {
            if(FailWrites)throw new IOException("injected write failure");
            Saved=Copy(data);
            PreservedRecoveryCopy=preserveRecoveryCopy;
            Writes++;
            return Task.CompletedTask;
        }
        public Task<byte[]> GetBackupKeyAsync()=>Task.FromResult(new byte[32]);
        public AudioRestoreCheck ReconcileAudio(UserPreferences preferences)=>new(0,0,[]);
        private static LocalData Copy(LocalData data)=>JsonSerializer.Deserialize<LocalData>(
            JsonSerializer.Serialize(data,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
    }
}
