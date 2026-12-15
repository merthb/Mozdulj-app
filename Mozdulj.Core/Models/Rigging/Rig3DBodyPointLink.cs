namespace Mozdulj.Core;

public sealed class Rig3DBodyPointLink
{
    public string Leader { get; set; } = "";
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Mode { get; set; }
    public float[]? Offset { get; set; }
}
