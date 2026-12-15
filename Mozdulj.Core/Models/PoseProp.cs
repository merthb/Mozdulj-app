using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Equipment geometry independent of raster assets; all coordinates normalized.</summary>
public sealed class PoseProp
{
    public int FrameIndex { get; set; }
    public string Kind { get; set; } = "jógamatrac";
    public float X { get; set; } = 50;
    public float Y { get; set; } = 75;
    public float Rotation { get; set; }
    public float Scale { get; set; } = 1;
    public string? AnchorA { get; set; }
    public string? AnchorB { get; set; }
}
