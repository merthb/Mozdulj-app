using System.Globalization;
using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Wire contract for the standalone offline 3D editor. Unlike the workout
/// guide, loading for editing preserves authored phases exactly.</summary>
public static class RigEditorBridge
{
    public const string CaptureDraft="window.captureRigDraftBase64()";
    public const string Review="window.reviewRigBase64()";
    public const string Export="window.exportRigBase64()";
    public const string Health="window.getRigHealth()";
    public const string ResetHistory="window.resetRigHistory()";
    public const string MarkBaseline="window.markRigDraftBaseline()";
    public const string ReadOnly="window.setReadOnlyMode()";
    public const string Release="window.releaseRigView?.()";

    public static string LoadRig(Rig3DPose rig)=>"window.loadRigBase64('"+Encode(rig)+"')";
    public static string LoadPreset(string preset)=>"window.loadRigPreset("+JsonSerializer.Serialize(preset)+")";
    public static string RestoreDraft(Rig3DPose rig,int frameIndex)
    {
        if(rig.Frames.Count==0)throw new InvalidDataException("Missing rig frames.");
        return "window.restoreRigDraftBase64('"+Encode(rig)+"',"+
            Math.Clamp(frameIndex,0,rig.Frames.Count-1).ToString(CultureInfo.InvariantCulture)+")";
    }

    private static string Encode(Rig3DPose rig)=>
        Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(rig,CatalogCodec.JsonOptions));

    private static string Unwrap(string? response)
    {
        var value=response?.Trim();
        if(string.IsNullOrEmpty(value))throw new InvalidDataException("Empty WebView response.");
        if(value.StartsWith('"'))
            return JsonSerializer.Deserialize<string>(value)??throw new InvalidDataException("Empty WebView response.");
        return value;
    }

    public static byte[] DecodePayload(string? response)
    {
        var value=Unwrap(response);
        if(value.Length==0||value.Length>((long)CatalogCodec.MaximumCatalogBytes+2)/3*4)
            throw new InvalidDataException("Invalid WebView payload size.");
        var bytes=Convert.FromBase64String(value);
        if(bytes.Length==0||bytes.Length>CatalogCodec.MaximumCatalogBytes)
            throw new InvalidDataException("Invalid WebView payload size.");
        return bytes;
    }

    public static bool HasWebGl(string? response)
    {
        try
        {
            using var json=JsonDocument.Parse(Unwrap(response));
            return json.RootElement.ValueKind==JsonValueKind.Object &&
                json.RootElement.TryGetProperty("webgl",out var webgl)&&webgl.ValueKind==JsonValueKind.True;
        }
        catch(JsonException){return false;}
        catch(InvalidDataException){return false;}
    }
}
