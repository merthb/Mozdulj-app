using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Represents a normalized three-dimensional landmark coordinate.</summary>
public sealed record PosePoint(float X, float Y, float Z);
