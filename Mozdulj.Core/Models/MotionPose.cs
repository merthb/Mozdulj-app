using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Two or more locally rendered anatomical landmark frames. No remote images.</summary>
public sealed class MotionPose
{
    public int SchemaVersion { get; set; } = 1;
    public string TemplateId { get; set; } = "";
    /// <summary>illustrative / reviewed. Do not interpret an illustrative pose as clinically accurate.</summary>
    public string ReviewStatus { get; set; } = "illustrative";
    public string Source { get; set; } = "";
    public List<PoseFrame> Frames { get; set; } = [];
    public string View { get; set; } = "front";
    public List<MotionArrow> Arrows { get; set; } = [];
    /// <summary>Decorative equipment objects saved with the pose, rendered offline.</summary>
    public List<PoseProp> Props { get; set; } = [];
    /// <summary>New optional, genuinely 3D rig. Older poses remain readable but are no longer presented as accurate diagrams.</summary>
    public Rig3DPose? Rig3D { get; set; }
}
