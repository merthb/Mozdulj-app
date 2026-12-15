namespace Mozdulj.Core;

/// <summary>Transient form command and commit state, owned by one editor on its UI thread.</summary>
public sealed class ExerciseEditorSession
{
    private string? baseline;
    private string? committedStatus;
    private bool saving,leaving,openingRig;
    public bool IsBusy => saving || leaving || openingRig;

    public void Initialize(string signature)
    {
        if(baseline is not null)throw new InvalidOperationException("Editor already initialized.");
        baseline=signature;
    }
    public bool HasChanges(string signature) => !string.Equals(baseline,signature,StringComparison.Ordinal);
    public bool TryBeginSave(bool fromLeave=false)
    {
        if(saving || openingRig || leaving!=fromLeave)return false;
        saving=true;
        return true;
    }
    public void EndSave()=>saving=false;
    public bool TryBeginLeave()
    {
        if(IsBusy)return false;
        leaving=true;
        return true;
    }
    public void EndLeave()=>leaving=false;
    public bool TryBeginRigNavigation()
    {
        if(IsBusy)return false;
        openingRig=true;
        return true;
    }
    public void EndRigNavigation()=>openingRig=false;
    public bool WasCommitted(string signature,string status) =>
        committedStatus==status && !HasChanges(signature);

    /// <summary>Record durable persistence before attempting to close the form.</summary>
    public void MarkCommitted(string signature,string status)
    {
        if(!saving)throw new InvalidOperationException("No save is in progress.");
        baseline=signature;
        committedStatus=status;
    }
}
