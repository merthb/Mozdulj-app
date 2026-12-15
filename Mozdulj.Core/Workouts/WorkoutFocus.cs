namespace Mozdulj.Core;

/// <summary>Stable anatomical focus keys. The head is separately selectable within the existing neck taxonomy.</summary>
public static class WorkoutFocus
{
    public static readonly int[] Durations = [10,15,20];
    public static int PreferredMinutes(int legacy) => Durations.OrderBy(x=>Math.Abs((long)x-legacy)).First();
    public static int MinutesForSlot(int slot) => Durations[Math.Clamp(slot-1,0,2)];
    public static IReadOnlyList<string> Areas { get; } =
        RegionTaxonomy.Areas.Select(x=>x.Id).Where(x=>x!="full_body").Prepend("fej").ToArray();
    private static readonly (string A,string B)[] Neighbors =
    [
        ("fej","neck"),("neck","shoulder"),("shoulder","arm"),("arm","wrist_hand"),
        ("shoulder","back"),("shoulder","chest"),("chest","back"),("chest","abdomen"),
        ("back","lower_back"),("abdomen","lower_back"),("abdomen","pelvis_hip"),
        ("lower_back","pelvis_hip"),("pelvis_hip","glutes"),("pelvis_hip","thigh"),
        ("glutes","thigh"),("thigh","knee"),("knee","calf"),("calf","ankle_foot")
    ];
    public static IReadOnlyList<string> Related(string area) => Neighbors
        .Where(x=>x.A==area || x.B==area).Select(x=>x.A==area?x.B:x.A).ToArray();
    public static string Label(string area) => area=="fej" ? RegionTaxonomy.DetailLabel("fej") : RegionTaxonomy.AreaLabel(area);
    public static bool Matches(Exercise e,string area) => area switch
    {
        "fej" => e.Regions.Any(x=>x.Equals("fej",StringComparison.OrdinalIgnoreCase)||x.Equals("állkapocs",StringComparison.OrdinalIgnoreCase))
            || e.Id is "allbehuzas-ulve" or "fejforditas-jobbra-balra" or "oldalso-nyakdontes",
        "neck" => e.Regions.Contains("nyak",StringComparer.OrdinalIgnoreCase),
        _ => RegionTaxonomy.Matches(e,area)
    };
    public static bool Valid(IReadOnlyList<string> focus) => focus.Count is >=1 and <=3 &&
        focus.Distinct().Count()==focus.Count && focus.All(Areas.Contains) &&
        focus.Skip(1).All(Related(focus[0]).Contains);
    public static bool Includes(Exercise exercise,IReadOnlyCollection<string> focus) =>
        focus.Any(x=>Matches(exercise,x));
    public static bool CoversFocus(ExerciseCatalog catalog,IEnumerable<WorkoutItem> items,IReadOnlyList<string> focus)
    {
        if(focus.Count==0)return true;
        var entries=items.Select(i=>(Item:i,Exercise:catalog.Exercises.FirstOrDefault(e=>e.Id==i.ExerciseId))).ToList();
        return entries.Any(x=>x.Item.Phase=="main" && x.Exercise is not null && Matches(x.Exercise,focus[0]))
            && focus.All(a=>entries.Any(x=>x.Exercise is not null && Matches(x.Exercise,a)));
    }
    public static string Display(Workout workout) => string.Join(" · ",(workout.FocusAreaIds??[]).Select(Label));

    // Explicit focus is preserved; only relevant, available exercises participate.
    public static List<Exercise> Filter(IEnumerable<Exercise> exercises,IReadOnlyCollection<string> focus) =>
        exercises.Where(e=>Includes(e,focus)).ToList();
}
