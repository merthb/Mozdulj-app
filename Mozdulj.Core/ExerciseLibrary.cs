using System.Text.Json;

namespace Mozdulj.Core;

/// <summary>Built-in definitions are read-only; legacy overlays are retained only for backup compatibility.</summary>
public static class LibraryStatuses
{
    public const string Draft = "draft";
    public const string Active = "active";
    public const string Disabled = "disabled";
    public const string Archived = "archived"; // soft-deleted, retained for history references
    public static bool IsValid(string status) => status is Draft or Active or Disabled or Archived;
}

public sealed class UserExerciseEntry
{
    public Exercise Exercise { get; set; } = new();
    public string Status { get; set; } = LibraryStatuses.Draft;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset ModifiedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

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

public sealed record LibraryValidationResult(IReadOnlyList<string> Errors)
{
    public bool IsValid => Errors.Count == 0;
}

public static class ExerciseLibraryRules
{
    public static readonly string[] Categories = ["mobilizálás", "erősítés", "nyújtás", "egyensúly", "relaxáció", "átmozgatás", "légzőgyakorlat"];
    public static readonly string[] Phases = ["warmup", "main", "cooldown"];
    public static readonly string[] Statuses = [LibraryStatuses.Draft, LibraryStatuses.Active, LibraryStatuses.Disabled, LibraryStatuses.Archived];

    /// <summary>Drafts may be incomplete. Always check before activating or importing active entries.</summary>
    public static LibraryValidationResult ValidateForActivation(Exercise? e)
    {
        var errors = new List<string>();
        if (e is null) return new([AppLocalization.Text("ExerciseMissing")]);
        if (e.Supersedes is not null) errors.Add("Built-in consolidation metadata is not allowed in custom exercises.");
        if (!ExerciseLanguage.HasName(e)) errors.Add(AppLocalization.Text("Validation045"));
        if (!Categories.Contains(e.Category)) errors.Add(AppLocalization.Text("Validation046"));
        if (e.Regions is null || e.Regions.Count == 0 || e.Regions.Any(string.IsNullOrWhiteSpace))
            errors.Add(AppLocalization.Text("Validation047"));
        if (!Phases.Contains(e.Phase)) errors.Add(AppLocalization.Text("Validation048"));
        if (e.Difficulty is < 1 or > 3) errors.Add(AppLocalization.Text("Validation049"));
        if(!ExerciseDemand.ValidCue(e.DemandCue))errors.Add(AppLocalization.Text("InvalidDemandCue"));
        if (e.EstimatedSeconds is < 5 or > 3600) errors.Add(AppLocalization.Text("Validation050"));
        if (e.Equipment is null || e.Equipment.Any(string.IsNullOrWhiteSpace))
            errors.Add(AppLocalization.Text("Validation051"));
        if (!ExerciseLanguage.HasInstructions(e))
            errors.Add(AppLocalization.Text("Validation052"));
        if (e.Measure == "time")
        {
            if (!TimedTargets.IsValid(e.TargetSeconds,e.TimeTargets)) errors.Add(AppLocalization.Text("TimeTargetsInvalid"));
            if (e.TimeTargets is not null && e.EstimatedSeconds < e.TargetSeconds.GetValueOrDefault()) errors.Add(AppLocalization.Text("TimeEstimateInvalid"));
            if (e.RepTargets is { Count: > 0 }) errors.Add(AppLocalization.Text("Validation054"));
        }
        else if (e.Measure == "reps")
        {
            if (e.TargetSeconds.HasValue || e.TimeTargets is not null) errors.Add(AppLocalization.Text("Validation055"));
            if (e.RepTargets is null || e.RepTargets.Count == 0 ||
                e.RepTargets.Any(r => r.Count is < 1 or > 200 || string.IsNullOrWhiteSpace(r.Label)))
                errors.Add(AppLocalization.Text("Validation056"));
        }
        else errors.Add(AppLocalization.Text("Validation057"));
        if (e.Pose?.Frames.Count == 0 && (e.Pose.Arrows.Count > 0 || e.Pose.Props.Count > 0))
            errors.Add(AppLocalization.Text("Validation058"));
        if (e.Pose?.Frames.Count > 0)
        {
            try { PoseValidator.Validate(e.Pose, e.Id); }
            catch (InvalidDataException ex) { errors.Add(AppLocalization.Text("Validation059") + ex.Message); }
        }
        if(e.Pose?.Rig3D is not null)
        {
            try { Rig3DValidator.Validate(e.Pose.Rig3D); }
            catch(InvalidDataException ex) { errors.Add(AppLocalization.Text("Validation060")+ex.Message); }
        }
        // No illustration is a valid choice. Its absence must NOT prevent activation.
        return new(errors);
    }

    public static Exercise Clone(Exercise value)
    {
        var clone=JsonSerializer.Deserialize<Exercise>(JsonSerializer.Serialize(value, CatalogCodec.JsonOptions), CatalogCodec.JsonOptions)
            ?? throw new InvalidDataException(AppLocalization.Text("Validation061"));
        Normalize(clone);
        return clone;
    }

    public static void Normalize(Exercise e)
    {
        e.Name ??= ""; e.Category ??= ""; e.Phase ??= "";
        e.Regions ??= []; e.RegionGroups = new Dictionary<string, string>(e.RegionGroups ?? new(), StringComparer.OrdinalIgnoreCase); e.Tags ??= []; e.Equipment ??= [];
        e.RepTargets ??= []; e.Summary ??= ""; e.StartingPosition ??= "";
        e.Steps ??= []; e.CommonMistakes ??= []; e.SafetyNote ??= "";
        e.Pose ??= new MotionPose();
        e.Pose.Frames ??= []; e.Pose.Arrows ??= []; e.Pose.Props ??= [];
    }

    public static ExerciseCatalog BuildEffectiveCatalog(ExerciseCatalog baseCatalog, LocalData local)
    {
        var builtInIds = baseCatalog.Exercises.Select(e => e.Id).ToHashSet(StringComparer.Ordinal);
        var custom = local.UserExercises.Where(x => x.Status == LibraryStatuses.Active)
            .Select(x => x.Exercise).ToList();
        if (custom.Any(x => builtInIds.Contains(x.Id)))
            throw new InvalidDataException(AppLocalization.Text("Validation062"));
        foreach (var item in custom)
        {
            Normalize(item);
            var checkedValue = ValidateForActivation(item);
            if (!checkedValue.IsValid) throw new InvalidDataException(AppLocalization.Text("Validation063") + item.Id);
        }
        // Legacy overlays must never affect the approved bundled catalog, even before migration.
        var overlays = baseCatalog.CatalogVersion >= CatalogArchiveMigration.ReadOnlyVersion
            ? new Dictionary<string,BuiltInContentOverride>(StringComparer.Ordinal)
            : local.BuiltInContentOverrides.ToDictionary(x=>x.ExerciseId,StringComparer.Ordinal);
        foreach(var edit in overlays.Values) BuiltInContentRules.Validate(edit,baseCatalog);
        var hidden = ExerciseConsolidation.HiddenIds(baseCatalog, local);
        return new ExerciseCatalog
        {
            SchemaVersion = baseCatalog.SchemaVersion,
            CatalogVersion = baseCatalog.CatalogVersion + local.LibraryRevision,
            Locale = baseCatalog.Locale, EditorialNote = baseCatalog.EditorialNote,
            Categories = baseCatalog.Categories.ToList(),
            Exercises = baseCatalog.Exercises.Where(e => !local.DisabledBuiltInIds.Contains(e.Id))
                .Select(e => ExerciseConsolidation.ForEffectiveCatalog(BuiltInContentRules.Apply(e,overlays.GetValueOrDefault(e.Id)), hidden))
                .Concat(custom).ToList()
        };
    }

    public static void ValidateLibraryPackage(ExerciseLibraryPackage p, ExerciseCatalog installedBase)
    {
        if (!((p.Format == "mozdulj.library.v1" && p.SchemaVersion == 1) ||
              (p.Format == "mozdulj.library.v2" && p.SchemaVersion == 2)))
            throw new InvalidDataException(AppLocalization.Text("Validation064"));
        if (p.UserExercises is null || p.DisabledBuiltInIds is null || p.BuiltInSnapshot is null)
            throw new InvalidDataException(AppLocalization.Text("Validation065"));
        var builtIds = installedBase.Exercises.Select(x => x.Id).ToHashSet(StringComparer.Ordinal);
        if (p.DisabledBuiltInIds.Distinct(StringComparer.Ordinal).Count() != p.DisabledBuiltInIds.Count ||
            p.DisabledBuiltInIds.Any(id => !builtIds.Contains(id)))
            throw new InvalidDataException(AppLocalization.Text("Validation066"));
        if (p.SchemaVersion == 2 && p.BuiltInContentOverrides is null)
            throw new InvalidDataException(AppLocalization.Text("Validation067"));
        if (p.SchemaVersion == 1 && p.BuiltInContentOverrides is {Count: > 0})
            throw new InvalidDataException(AppLocalization.Text("Validation068"));
        if (installedBase.CatalogVersion >= CatalogArchiveMigration.ReadOnlyVersion &&
            p.BuiltInContentOverrides is { Count: > 0 })
            throw new InvalidDataException(AppLocalization.IsEnglish ? "Built-in exercises are read-only." : "Az alapgyakorlatok nem szerkeszthetők.");
        var patchIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var patch in p.BuiltInContentOverrides ?? [])
        {
            if (!patchIds.Add(patch.ExerciseId))
                throw new InvalidDataException(AppLocalization.Text("Validation069"));
            BuiltInContentRules.Validate(patch,installedBase);
        }
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in p.UserExercises)
        {
            if (r.Exercise is null || !r.Exercise.Id.StartsWith("user-", StringComparison.Ordinal) ||
                builtIds.Contains(r.Exercise.Id) || !ids.Add(r.Exercise.Id) ||
                !LibraryStatuses.IsValid(r.Status))
                throw new InvalidDataException(AppLocalization.Text("Validation070"));
            Normalize(r.Exercise);
            if (r.Status == LibraryStatuses.Active)
            {
                var result = ValidateForActivation(r.Exercise);
                if (!result.IsValid) throw new InvalidDataException(r.Exercise.Name + ": " + string.Join(" ", result.Errors));
            }
            if (r.Exercise.Pose.Rig3D is not null) Rig3DValidator.Validate(r.Exercise.Pose.Rig3D);
            if (r.Exercise.Pose.Frames.Count > 0)
                PoseValidator.Validate(r.Exercise.Pose, r.Exercise.Id);
            else if (r.Exercise.Pose.Arrows.Count > 0 || r.Exercise.Pose.Props.Count > 0)
                throw new InvalidDataException(AppLocalization.Text("Validation058"));
        }
        // Imported BuiltInSnapshot is never applied to the installed catalog.
    }
}

/// <summary>Centralized editor math shared by MAUI tests. Normalized coordinates (0..100).</summary>
public static class PoseEditing
{
    private static readonly Dictionary<string, string[]> Children = new()
    {
        ["leftShoulder"] = ["leftElbow", "leftWrist"],
        ["rightShoulder"] = ["rightElbow", "rightWrist"],
        ["leftElbow"] = ["leftWrist"], ["rightElbow"] = ["rightWrist"],
        ["leftHip"] = ["leftKnee", "leftAnkle", "leftToe"],
        ["rightHip"] = ["rightKnee", "rightAnkle", "rightToe"],
        ["leftKnee"] = ["leftAnkle", "leftToe"],
        ["rightKnee"] = ["rightAnkle", "rightToe"],
        ["leftAnkle"] = ["leftToe"], ["rightAnkle"] = ["rightToe"],
        ["neck"] = ["head"]
    };
    public static void Move(PoseFrame frame, string joint, float x, float y, bool moveChildren)
    {
        if (!frame.Joints.TryGetValue(joint, out var old)) return;
        var affected = new List<string> { joint };
        if (moveChildren && Children.TryGetValue(joint, out var children))
            affected.AddRange(children);
        var points = affected.Where(frame.Joints.ContainsKey).Select(name=>frame.Joints[name]).ToArray();
        // Apply ONE common displacement to preserve the geometry of the moved limb.
        var minX = points.Min(p => p.X); var maxX = points.Max(p => p.X);
        var minY = points.Min(p => p.Y); var maxY = points.Max(p => p.Y);
        var deltaX = Math.Clamp(x-old.X, -minX, 100-maxX);
        var deltaY = Math.Clamp(y-old.Y, -minY, 100-maxY);
        foreach (var name in affected.Where(frame.Joints.ContainsKey))
        {
            var p = frame.Joints[name];
            frame.Joints[name] = new PosePoint(p.X+deltaX,p.Y+deltaY,p.Z);
        }
    }
}

public static class PoseFactory
{
    public static MotionPose Neutral()
    {
        var joints = new Dictionary<string, PosePoint>
        {
            ["head"] = new(50, 14, 0), ["neck"] = new(50, 25, 0),
            ["leftShoulder"] = new(39, 29, 0), ["rightShoulder"] = new(61, 29, 0),
            ["leftElbow"] = new(35, 47, 0), ["rightElbow"] = new(65, 47, 0),
            ["leftWrist"] = new(34, 64, 0), ["rightWrist"] = new(66, 64, 0),
            ["leftHip"] = new(44, 57, 0), ["rightHip"] = new(56, 57, 0),
            ["leftKnee"] = new(43, 74, 0), ["rightKnee"] = new(57, 74, 0),
            ["leftAnkle"] = new(42, 91, 0), ["rightAnkle"] = new(58, 91, 0),
            ["leftToe"] = new(33, 94, 0), ["rightToe"] = new(67, 94, 0)
        };
        return new MotionPose
        {
            SchemaVersion = 1, ReviewStatus = "illustrative", Source = "manual-editor",
            Frames = [new PoseFrame { Label = "Kiindulás", Joints = new(joints) },
                new PoseFrame { Label = "Véghelyzet", Joints = new(joints) }]
        };
    }
}
