using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Describes a directional annotation associated with a pose frame.</summary>
public sealed class MotionArrow
{
    public int FrameIndex { get; set; }
    public string Type { get; set; } = "line"; // line / curve / rotation
    public float StartX { get; set; }
    public float StartY { get; set; }
    public float EndX { get; set; }
    public float EndY { get; set; }
}
