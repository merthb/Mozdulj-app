namespace Mozdulj.Core;

/// <summary>First editorial pass on approved v66 movements. This is a relative
/// planning cue, never a difficulty limit, a diagnosis or a safety certification.
/// Catalog descriptions and stored identifiers remain untouched.</summary>
public static class ExerciseDemand
{
    private static readonly Dictionary<string,string> Reasons=new(StringComparer.Ordinal)
    {
        ["kar-lab-nyujtas-negykezlab"]="DemandControl",
        ["dead-bug-kar-lab-valtassal"]="DemandControl",
        ["alkartamasz-terden"]="DemandStrength",
        ["oldalso-alkartamasz-terden"]="DemandStrength",
        ["fitballos-terdnyujtas-ulve"]="DemandControl",
        ["gumiszalagos-torzsellenallas"]="DemandControl",
        ["bird-dog-tartas"]="DemandControl",
        ["csipoemeles-labbal-szeken"]="DemandStrength",
        ["oldalso-fellepes"]="DemandControl",
        ["utkatasana"]="DemandStrength",
        ["utkata-konasana"]="DemandStrength",
        ["ardha-chandrasana-fal"]="DemandControl",
        ["virabhadrasana-iii-fal"]="DemandControl",
        ["purvottanasana-keszul"]="DemandStrength",
        ["ardha-pincha-mayurasana"]="DemandStrength",
        ["user-yoga-madar-kutya-ellentetes-kar-lab"]="DemandControl",
        ["user-yoga-szektartas-enyhe-valtott-karemellessel"]="DemandControl",
        ["user-yoga-istennopoz-rovid-tartassal"]="DemandStrength",
        ["user-yoga-planktartas-terdtamasszal"]="DemandStrength",
        ["user-yoga-magas-plank-rovid-ideig"]="DemandStrength",
        ["user-yoga-delfinpoz-alkaros-tamaszban"]="DemandStrength",
        ["user-yoga-hatso-asztaltartas-hajlitott-terddel"]="DemandStrength",
        ["user-yoga-csonaktartas-egyik-lab-emelesevel"]="DemandControl",
        ["user-yoga-fapoz-ketoldali"]="DemandControl",
        ["user-yoga-repulo-harcos-fal-mellett"]="DemandControl",
        ["user-yoga-magas-kitores-ketoldali"]="DemandStrength",
        ["user-yoga-oldalso-plank-ketoldali-terdtamasszal"]="DemandStrength",
        ["parivrtta-utkatasana"]="DemandControl",
        ["user-yoga-haromszogpoz-ketoldali"]="DemandControl",
    };
    public static bool IsDemanding(string id)=>Reasons.ContainsKey(id);
    public static string Label(string id)=>Reasons.TryGetValue(id,out var reason)
        ? AppLocalization.Text(reason) : "";
}
