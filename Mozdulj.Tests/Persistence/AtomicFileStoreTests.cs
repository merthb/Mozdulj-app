using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Persistence;

public sealed class AtomicFileStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "mozdulj-tests", Guid.NewGuid().ToString("N"));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReplacementPreservesBackupWhenRequested(bool backup)
    {
        var path = Path.Combine(directory, "user.json");
        await AtomicFileStore.WriteAsync(path, "first", backup);
        await AtomicFileStore.WriteAsync(path, "second", backup);
        Assert.Equal("second", await File.ReadAllTextAsync(path));
        Assert.Equal(backup, File.Exists(path + ".bak"));
        if (backup) Assert.Equal("first", await File.ReadAllTextAsync(path + ".bak"));
        Assert.False(File.Exists(path + ".tmp"));
    }

    [Fact]
    public async Task FailedTemporaryWriteLeavesOriginalIntact()
    {
        var path = Path.Combine(directory, "user.json");
        await AtomicFileStore.WriteAsync(path, "original");
        Directory.CreateDirectory(path + ".tmp");
        var error = await Record.ExceptionAsync(() => AtomicFileStore.WriteAsync(path, "replacement"));
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Equal("original", await File.ReadAllTextAsync(path));
    }

    [Fact]
    public async Task FailedBackupStagingPreservesPrimaryAndPreviousRecoveryCopy()
    {
        var path=Path.Combine(directory,"user.json");
        await AtomicFileStore.WriteAsync(path,"first");
        await AtomicFileStore.WriteAsync(path,"second");
        Directory.CreateDirectory(path+".bak.tmp");
        var error=await Record.ExceptionAsync(()=>AtomicFileStore.WriteAsync(path,"third"));
        Assert.True(error is IOException or UnauthorizedAccessException);
        Assert.Equal("second",await File.ReadAllTextAsync(path));
        Assert.Equal("first",await File.ReadAllTextAsync(path+".bak"));
        Assert.False(File.Exists(path+".tmp"));
        Directory.Delete(path+".bak.tmp");
        await AtomicFileStore.WriteAsync(path,"third");
        Assert.Equal("third",await File.ReadAllTextAsync(path));
        Assert.Equal("second",await File.ReadAllTextAsync(path+".bak"));
        Assert.False(File.Exists(path+".bak.tmp"));
    }

    [Fact]
    public async Task RecoveryWriteDoesNotReplaceExistingBackup()
    {
        var path=Path.Combine(directory,"user.json");
        await AtomicFileStore.WriteAsync(path,"valid");
        await AtomicFileStore.WriteAsync(path,"damaged");
        await AtomicFileStore.WriteAsync(path,"recovered",backupExisting:false);
        Assert.Equal("recovered",await File.ReadAllTextAsync(path));
        Assert.Equal("valid",await File.ReadAllTextAsync(path+".bak"));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true);
    }
}
