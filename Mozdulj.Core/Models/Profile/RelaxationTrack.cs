using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Identifies a locally stored relaxation audio track.</summary>
public sealed class RelaxationTrack
{
    public string FileName { get; set; } = "";
    public string DisplayName { get; set; } = "";
}
