namespace Mozdulj.Core;

/// <summary>UI-thread lifetime guard for asynchronous draft polling. A result
/// captured before a visibility or command boundary must never be persisted.</summary>
public sealed class RigDraftPolling
{
    private long generation;
    private bool visible,inFlight,closed;
    public bool IsClosed=>closed;
    public bool CanPoll=>visible&&!closed;
    public void Appear(){if(!closed)visible=true;}
    public void Disappear(){visible=false;Invalidate();}
    public void Invalidate()=>generation++;
    public void Close(){closed=true;Disappear();}

    public bool TryBegin(out long token)
    {
        token=generation;
        if(!CanPoll||inFlight)return false;
        inFlight=true;
        return true;
    }
    public bool IsCurrent(long token)=>CanPoll&&inFlight&&token==generation;
    public void End()=>inFlight=false;
}
