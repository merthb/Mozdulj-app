using System.Text.Json.Serialization;

namespace Mozdulj.Core;

/// <summary>Versioned offline catalog. Pose landmarks live IN the JSON; images are rendered locally.</summary>
public sealed class ExerciseCatalog
{
    public int SchemaVersion { get; set; } = 3;
    public int CatalogVersion { get; set; } = 4;
    public string Locale { get; set; } = "hu-HU";
    public string EditorialNote { get; set; } = "Szakmai felülvizsgálatot igénylő gyakorlatok és ábrák.";
    public List<string> Categories { get; set; } = [];
    /// <summary>On a newer bundled catalog release only, these built-in content patches are reset by id.</summary>
    public List<string> ResetContentOverridesOnUpgrade { get; set; } = [];
    public List<Exercise> Exercises { get; set; } = [];
}
