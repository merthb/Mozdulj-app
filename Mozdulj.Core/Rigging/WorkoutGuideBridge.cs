using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Defines the offline workout guide's C# to JavaScript wire contract.
/// Transport and WebView lifetime remain the presentation layer's responsibility.</summary>
public static class WorkoutGuideBridge
{
    public const string EnterMode = "window.setWorkoutGuideMode()";
    public const string Clear = "window.clearWorkoutGuide()";

    public static string Theme(bool dark,bool highContrast) =>
        "document.documentElement.classList.toggle('dark',"+Boolean(dark)+
        ");document.documentElement.classList.toggle('high-contrast',"+Boolean(highContrast)+")";

    public static string Language(string? language) =>
        "window.setRigLanguage('"+AppLanguage.Effective(language)+"')";

    public static string LoadRig(Rig3DPose rig) =>
        PayloadCommand("loadRigBase64",Rig3DMovement.ForDisplay(rig));

    public static string SetTiming(WorkoutGuideTiming timing) =>
        PayloadCommand("setWorkoutGuideBase64",timing);

    /// <summary>WebView platforms may return a JSON boolean or its quoted string representation.</summary>
    public static bool IsSuccess(string? value)
    {
        var trimmed=value?.Trim();
        return trimmed is "true" or "\"true\"";
    }

    private static string Boolean(bool value)=>value?"true":"false";

    private static string PayloadCommand<T>(string method,T value)
    {
        var payload=Convert.ToBase64String(JsonSerializer.SerializeToUtf8Bytes(value,CatalogCodec.JsonOptions));
        return "window."+method+"('"+payload+"')";
    }
}
