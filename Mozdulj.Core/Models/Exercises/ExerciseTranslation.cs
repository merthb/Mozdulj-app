using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Optional second-language text. No translated values are used as identity or workout metadata.</summary>
public sealed class ExerciseTranslation
{
    public string Name { get; set; } = "";
    public string Summary { get; set; } = "";
    public string StartingPosition { get; set; } = "";
    public List<string> Steps { get; set; } = [];
    public List<string> CommonMistakes { get; set; } = [];
    public string SafetyNote { get; set; } = "";
    [JsonIgnore] public bool HasContent => !string.IsNullOrWhiteSpace(Summary) || (Steps?.Any(s=>!string.IsNullOrWhiteSpace(s)) ?? false);
    [JsonIgnore] public bool HasAny => !string.IsNullOrWhiteSpace(Name) || HasContent || !string.IsNullOrWhiteSpace(StartingPosition)
        || (CommonMistakes?.Count > 0) || !string.IsNullOrWhiteSpace(SafetyNote);
}
