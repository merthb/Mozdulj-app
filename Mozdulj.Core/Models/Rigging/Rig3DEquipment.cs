namespace Mozdulj.Core;

public sealed class Rig3DEquipment
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Id { get; set; }
    public string Type { get; set; } = "mat";
    public string Anchor { get; set; } = "feet";
    public float[]? Position { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float? Yaw { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? Locked { get; set; }
    /// <summary>Optional second world-space fixed-band endpoint.</summary>
    public float[]? PositionB { get; set; }
    /// <summary>Independent named attachment points, e.g. leftHand/rightAnkle.</summary>
    public string? AnchorA { get; set; }
    public string? AnchorB { get; set; }
    /// <summary>Optional third contact/guide point. The first two anchors remain independent grasp points.</summary>
    public string? AnchorC { get; set; }
    /// <summary>World-space position if AnchorC is fixed.</summary>
    public float[]? PositionC { get; set; }
    /// <summary>Optional second guide point; path order A, C, D, B.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? AnchorD { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float[]? PositionD { get; set; }
    /// <summary>auto, direct, front, back, left, right.</summary>
    public string Route { get; set; } = "auto";
}
