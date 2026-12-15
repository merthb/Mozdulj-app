using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class BackupRestoreTransactionTests
{
    [Fact]
    public async Task FailedWriteNeverPublishesCandidate()
    {
        var current=new LocalData();
        var candidate=new LocalData();
        var live=current;
        var catalog=new ExerciseCatalog();
        await Assert.ThrowsAsync<IOException>(()=>BackupRestoreTransaction.RunAsync(candidate,catalog,
            data=>{Assert.Same(candidate,data);Assert.Same(current,live);throw new IOException("injected");},
            (data,_)=>live=data));
        Assert.Same(current,live);
    }

    [Fact]
    public async Task InvalidCatalogNeverWritesOrPublishes()
    {
        var catalog=new ExerciseCatalog{Exercises=[new(){Id="user-collision"}]};
        var candidate=new LocalData{UserExercises=[new(){Exercise=new Exercise{Id="user-collision"},Status=LibraryStatuses.Active}]};
        await Assert.ThrowsAsync<InvalidDataException>(()=>BackupRestoreTransaction.RunAsync(candidate,catalog,
            _=>throw new InvalidOperationException("unexpected write"),
            (_,_)=>throw new InvalidOperationException("unexpected publish")));
    }

    [Fact]
    public async Task PublicationWaitsUntilPersistenceCompletes()
    {
        var candidate=new LocalData();
        var current=new LocalData();
        var live=current;
        var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var task=BackupRestoreTransaction.RunAsync(candidate,new ExerciseCatalog(),
            _=>release.Task,(data,_)=>live=data);
        Assert.Same(current,live);
        Assert.False(task.IsCompleted);
        release.SetResult();
        await task;
        Assert.Same(candidate,live);
    }

    [Theory]
    [InlineData(0,0)]
    [InlineData(2,2)]
    [InlineData(9,3)]
    public void FreshReinstallPreservesValidBackupFreezeInventory(int saved,int expected)
    {
        var current=new LocalData();
        var restored=new LocalData{RewardProgress=new(){AvailableFreezes=saved,LifetimeXp=1800,ProcessedFreezeMilestones=3}};
        BackupProgressMerge.Apply(restored,current,true);
        Assert.Equal(expected,restored.RewardProgress.AvailableFreezes);
        Assert.Equal(0,Rewards.ApplyXpMilestones(restored));
    }

    [Fact]
    public void ExistingProfileCannotRefundSpentFreezesThroughEmergencyRestore()
    {
        var current=new LocalData{OnboardingCompleted=true,RewardProgress=new(){AvailableFreezes=0,LifetimeXp=1800,ProcessedFreezeMilestones=3,ProtectedDates=["2026-12-10"]}};
        var restored=new LocalData{RewardProgress=new(){AvailableFreezes=2,LifetimeXp=1800,ProcessedFreezeMilestones=3}};
        BackupProgressMerge.Apply(restored,current,true);
        Assert.Equal(0,restored.RewardProgress.AvailableFreezes);
        Assert.Contains("2026-12-10",restored.RewardProgress.ProtectedDates);
        Assert.Equal(0,Rewards.ApplyXpMilestones(restored));
    }
}
