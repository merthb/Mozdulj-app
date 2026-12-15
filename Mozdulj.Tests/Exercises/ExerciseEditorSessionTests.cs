using Mozdulj.Core;
using Xunit;

namespace Mozdulj.Tests.Exercises;

public sealed class ExerciseEditorSessionTests
{
    private static ExerciseEditorSession Create()
    {
        var session=new ExerciseEditorSession();
        session.Initialize("original");
        return session;
    }
    [Fact]
    public void DirtyStateTracksRevertedForm()
    {
        var s=Create();
        Assert.False(s.HasChanges("original"));
        Assert.True(s.HasChanges("modified"));
        Assert.False(s.HasChanges("original"));
        Assert.False(s.WasCommitted("original",LibraryStatuses.Active));
    }
    [Fact]
    public void SaveBlocksCompetingOperations()
    {
        var s=Create();
        Assert.True(s.TryBeginSave());
        Assert.False(s.TryBeginSave());
        Assert.False(s.TryBeginLeave());
        Assert.False(s.TryBeginRigNavigation());
        s.EndSave();
        Assert.True(s.TryBeginLeave());
    }
    [Fact]
    public void SaveFromLeaveRequiresLeaveOperation()
    {
        var s=Create();
        Assert.False(s.TryBeginSave(true));
        Assert.True(s.TryBeginLeave());
        Assert.False(s.TryBeginSave());
        Assert.True(s.TryBeginSave(true));
        s.EndSave();
        Assert.True(s.IsBusy);
        s.EndLeave();
        Assert.False(s.IsBusy);
    }
    [Fact]
    public void RigNavigationBlocksSaveAndLeave()
    {
        var s=Create();
        Assert.True(s.TryBeginRigNavigation());
        Assert.False(s.TryBeginRigNavigation());
        Assert.False(s.TryBeginSave());
        Assert.False(s.TryBeginLeave());
        s.EndRigNavigation();
        Assert.True(s.TryBeginSave());
    }
    [Fact]
    public void FailedPersistenceKeepsUnsavedChanges()
    {
        var s=Create();
        s.TryBeginSave();
        s.EndSave();
        Assert.True(s.HasChanges("modified"));
        Assert.False(s.WasCommitted("modified",LibraryStatuses.Draft));
        Assert.True(s.TryBeginSave());
    }
    [Fact]
    public void SuccessfulCommitSurvivesNavigationFailure()
    {
        var s=Create();
        s.TryBeginSave();
        s.MarkCommitted("modified",LibraryStatuses.Draft);
        s.EndSave();
        Assert.False(s.HasChanges("modified"));
        Assert.True(s.WasCommitted("modified",LibraryStatuses.Draft));
        Assert.False(s.WasCommitted("modified",LibraryStatuses.Active));
        Assert.True(s.HasChanges("new edits"));
        Assert.False(s.WasCommitted("new edits",LibraryStatuses.Draft));
    }
    [Fact]
    public void CommitRequiresActiveSave()
    {
        var s=Create();
        Assert.Throws<InvalidOperationException>(()=>s.MarkCommitted("modified",LibraryStatuses.Active));
        Assert.True(s.HasChanges("modified"));
    }
}
