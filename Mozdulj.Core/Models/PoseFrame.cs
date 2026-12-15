using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Stores named joint coordinates for a single pose frame.</summary>
public sealed class PoseFrame
{
    public string Label { get; set; } = "";
    /// <summary>Normalized XYZ coordinates (0..100 in XY; -20..20 in Z). 16 named joints.</summary>
    public Dictionary<string, PosePoint> Joints { get; set; } = new();
}
