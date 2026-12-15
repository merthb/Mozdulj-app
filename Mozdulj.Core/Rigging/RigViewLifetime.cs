namespace Mozdulj.Core;

/// <summary>UI-thread generation tokens for a visible WebView document.
/// Requests may be queued by the presentation layer, but only the latest
/// visible request can publish its results.</summary>
public sealed class RigViewLifetime
{
    private long generation;
    private bool visible,documentReady,closed;
    public bool CanLoad=>visible&&documentReady&&!closed;
    public void Appear(){if(!closed)visible=true;}
    public void Disappear(){visible=false;generation++;}
    public void DocumentChanged(bool ready){documentReady=ready;generation++;}
    public void Close(){closed=true;Disappear();documentReady=false;}
    public bool TryRequest(out long token)
    {
        token=generation;
        if(!CanLoad)return false;
        token=++generation;
        return true;
    }
    public bool IsCurrent(long token)=>CanLoad&&token==generation;
}
