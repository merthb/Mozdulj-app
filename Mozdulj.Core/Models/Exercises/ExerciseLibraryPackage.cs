using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Export envelope. BuiltInSnapshot is informative ONLY; imports never replace built-in definitions.</summary>
public sealed class ExerciseLibraryPackage
{
    public string Format { get; set; } = "mozdulj.library.v2";
    public int SchemaVersion { get; set; } = 2;
    public DateTimeOffset ExportedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public int BuiltInCatalogVersion { get; set; }
    public List<Exercise> BuiltInSnapshot { get; set; } = [];
    public List<string> DisabledBuiltInIds { get; set; } = [];
    public List<BuiltInContentOverride> BuiltInContentOverrides { get; set; } = [];
    public List<UserExerciseEntry> UserExercises { get; set; } = [];
}
