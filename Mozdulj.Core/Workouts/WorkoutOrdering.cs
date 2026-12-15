namespace Mozdulj.Core;

/// <summary>Deterministic, conservative ordering of newly generated phases.
/// Does not select, remove or modify any exercise, or change user-edited plans.
/// Cost is a convenience heuristic, not a medical assessment.</summary>
public static class WorkoutOrdering
{
    public static string Position(Exercise e)
    {
        // The approved Hungarian starting position takes precedence over rig presets:
        // some exercises reuse a rig whose default preset differs from the setup.
        var text=e.StartingPosition.Trim().ToLowerInvariant();
        if(text.StartsWith("feküdj hanyatt", StringComparison.Ordinal) || text.StartsWith("hanyatt fekve", StringComparison.Ordinal))return "supine";
        if(text.StartsWith("feküdj hasra", StringComparison.Ordinal) || text.StartsWith("hason fekve", StringComparison.Ordinal))return "prone";
        if(text.StartsWith("feküdj az oldal", StringComparison.Ordinal) || text.StartsWith("feküdj a jobb oldal", StringComparison.Ordinal) ||
           text.StartsWith("feküdj a bal oldal", StringComparison.Ordinal))return "side";
        if(text.StartsWith("állj", StringComparison.Ordinal) || text.StartsWith("állva", StringComparison.Ordinal))return "standing";
        if(text.StartsWith("térdelj", StringComparison.Ordinal) || text.StartsWith("ereszkedj négykéz", StringComparison.Ordinal) ||
           text.StartsWith("helyezkedj négykéz", StringComparison.Ordinal))return "kneeling";
        var first=text.Split('.',2)[0];
        if(text.StartsWith("ülj", StringComparison.Ordinal) && first.Contains("fitball"))return "ball";
        if(text.StartsWith("ülj", StringComparison.Ordinal) && (first.Contains("szék") || first.Contains("ülőlap")))return "chair";
        return e.Pose?.Rig3D?.Preset?.ToLowerInvariant() switch
        {
            "stand" or "hinge" or "balance" or "lunge"=>"standing",
            "chair"=>"chair",
            "ballseat"=>"ball",
            "crosslegged" or "boat"=>"seated",
            "catcow" or "tabletop" or "child" or "kneel" or "plank"=>"kneeling",
            "supine" or "bridge" or "reclinedbutterfly" or "legs-wall"=>"supine",
            "prone"=>"prone",
            "side" or "sideplank"=>"side",
            _=>"unknown"
        };
    }

    private static bool Upright(string position) => position is "standing" or "chair" or "ball";
    public static int TransitionCost(Exercise a,Exercise b)
    {
        var p=Position(a);var q=Position(b);
        int posture=p==q || p=="unknown" || q=="unknown"?0:
            Upright(p)!=Upright(q)?8:3;
        var equipment=a.Equipment.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var other=b.Equipment.ToHashSet(StringComparer.OrdinalIgnoreCase);
        int setup=equipment.Except(other).Count()+other.Except(equipment).Count();
        return posture+2*setup;
    }
    public static int Cost(IReadOnlyList<Exercise> sequence)
    {
        int cost=0;
        for(var i=1;i<sequence.Count;i++)cost+=TransitionCost(sequence[i-1],sequence[i]);
        return cost;
    }

    public static List<Exercise> Optimize(IReadOnlyList<Exercise> sequence)
    {
        var result=sequence.ToList();
        var cost=Cost(result);
        // Best-improvement local search, strictly decreasing cost. A reversal
        // inside one contiguous phase keeps every phase boundary intact.
        // Equal-cost moves are never made, preserving the original order on ties.
        for(int pass=0;pass<24;pass++)
        {
            int best=cost,left=-1,right=-1;
            for(var i=0;i<result.Count;i++)
                for(var j=i+1;j<result.Count && result[j].Phase==result[i].Phase;j++)
                {
                    result.Reverse(i,j-i+1);
                    var candidate=Cost(result);
                    result.Reverse(i,j-i+1);
                    if(candidate<best){best=candidate;left=i;right=j;}
                }
            if(left<0)break;
            result.Reverse(left,right-left+1);
            cost=best;
        }
        return result;
    }
}
