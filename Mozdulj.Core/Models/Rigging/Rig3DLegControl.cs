namespace Mozdulj.Core;

public sealed class Rig3DLegControl
{
    public float Flexion { get; set; }
    public float Abduction { get; set; }
    public float KneeFlexion { get; set; }
    /// <summary>Optional axial rotation of the anatomical hinge plane in radians.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float? AxialRotation { get; set; }
}
