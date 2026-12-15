namespace Mozdulj.Core;

/// <summary>
/// Offline three-dimensional articulated rig, independent of the legacy 2D landmarks.
/// JSON measurements are in metres and angles in radians. It is illustrative, not clinically certified.
/// </summary>
public sealed class Rig3DPose
{
    public int Version { get; set; } = 1;
    public string Preset { get; set; } = "stand";
    public string ReviewStatus { get; set; } = "illustrative";
    public string MovementId { get; set; } = "";
    public bool RequiresFineJoints { get; set; }
    public string EditorialNote { get; set; } = "";
    public List<Rig3DFrame> Frames { get; set; } = [];
    public Rig3DCamera Camera { get; set; } = new();
}
