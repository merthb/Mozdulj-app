namespace Mozdulj.Core;

public sealed class Rig3DArmControl
{
    /// <summary>Forward arm raise in radians, from arm-at-side position.</summary>
    public float Flexion { get; set; }
    /// <summary>Arm elevation out to the side, radians.</summary>
    public float Abduction { get; set; }
    public float ElbowFlexion { get; set; }
    public float WristFlexion { get; set; }
    /// <summary>Forearm pronation/supination; affects palm orientation, not elbow position.</summary>
    public float ForearmRotation { get; set; }
    /// <summary>Optional axial rotation of the anatomical hinge plane in radians.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float? AxialRotation { get; set; }
}
