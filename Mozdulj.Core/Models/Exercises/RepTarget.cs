using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Defines a repetition count and its direction code.</summary>
public sealed class RepTarget
{
    public string Code { get; set; } = "";
    public string Label { get; set; } = "";
    public int Count { get; set; }
}
