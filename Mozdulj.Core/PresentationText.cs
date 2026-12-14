namespace Mozdulj.Core;

/// <summary>Translate known stored labels only at presentation boundaries. Unknown user text is unchanged.</summary>
public static class PresentationText
{
    private static readonly Dictionary<string,string> Keys = new(StringComparer.OrdinalIgnoreCase)
    {
        ["mobilizálás"] = "WorkoutUi201",
        ["erősítés"] = "WorkoutUi202",
        ["nyújtás"] = "WorkoutUi203",
        ["egyensúly"] = "WorkoutUi204",
        ["relaxáció"] = "WorkoutUi205",
        ["átmozgatás"] = "WorkoutUi206",
        ["légzőgyakorlat"] = "WorkoutUi207",
        ["gumiszalag"] = "WorkoutUi208",
        ["miniband"] = "WorkoutUi209",
        ["jógapánt"] = "WorkoutUi210",
        ["SMR-henger"] = "WorkoutUi211",
        ["kézisúlyzó"] = "WorkoutUi212",
        ["jógamatrac"] = "WorkoutUi213",
        ["szék"] = "WorkoutUi214",
        ["fal"] = "WorkoutUi215",
        ["fitball"] = "WorkoutUi216",
        ["jógablokk"] = "WorkoutUi217",
        ["egyensúlypárna"] = "WorkoutUi218",
        ["fellépő"] = "WorkoutUi219",
        ["lépcső"] = "EquipmentStairs",
        ["masszázslabda"] = "EquipmentMassageBall",
        ["ismétlés"] = "WorkoutUi220",
        ["előre"] = "WorkoutUi221",
        ["hátra"] = "WorkoutUi222",
        ["oldalanként"] = "WorkoutUi223",
        ["bal"] = "WorkoutUi224",
        ["jobb"] = "WorkoutUi225",
        ["balra"] = "WorkoutUi226",
        ["jobbra"] = "WorkoutUi227",
        ["Kímélő aktiválás"] = "WorkoutUi228",
        ["Átmozgatás, kontroll és könnyű aktív feladatok"] = "WorkoutUi229",
        ["Erő és stabilitás"] = "WorkoutUi230",
        ["Célzott, kontrollált izomaktiválás és stabilitás"] = "WorkoutUi231",
        ["Egyensúly és testtudat"] = "WorkoutUi232",
        ["Tudatos, változatos mozdulatok és levezetés"] = "WorkoutUi233",
        ["10 perc teljes testes relaxáció"] = "WorkoutUi234",
        ["Tíz perc nyugalom, egyetlen megszakítás nélküli szakaszban."] = "WorkoutUi235",
        ["A relaxáció nem szüneteltethető. Idő előtti kilépéskor elölről indul."] = "WorkoutUi236",
        ["Teljes test és elme ellazítása"] = "WorkoutUi237",
        ["Rövidebb, összeillő program: a beállított időhöz kevés megfelelő gyakorlat érhető el."] = "WorkoutUi238",
        ["Feküdj le vagy ülj megtámasztva. Engedd el fokozatosan az izmaid feszülését, és lélegezz természetesen. Ha elkalandozik a figyelmed, finoman térj vissza a légzésedhez."] = "WorkoutUi239",
    };
    private const string LegacyPlanNote = "Régi, testtájilag nem illeszkedő terv biztonsági frissítése.";

    public static string Known(string value)
    {
        if (Keys.TryGetValue(value,out var key))
        {
            // Categories and equipment are standalone UI labels. Keep stored keys
            // and user-defined values unchanged; preserve acronyms such as SMR.
            if (IsCategoryOrEquipmentKey(key))
            {
                var label=AppLocalization.Text(key);
                return label.Length == 0 ? label : char.ToUpper(label[0],AppLocalization.Culture)+label[1..];
            }
            if (AppLocalization.IsEnglish) return AppLocalization.Text(key);
        }
        if(!AppLocalization.IsEnglish)return value;
        if(value.EndsWith(LegacyPlanNote,StringComparison.Ordinal))
        {
            var prefix=value[..^LegacyPlanNote.Length].Trim();
            return (Known(prefix)+" "+AppLocalization.Text("PlanLegacyRefresh")).Trim();
        }
        return value;
    }

    private static bool IsCategoryOrEquipmentKey(string key) =>
        key is "WorkoutUi201" or "WorkoutUi202" or "WorkoutUi203" or "WorkoutUi204" or
        "WorkoutUi205" or "WorkoutUi206" or "WorkoutUi207" or "WorkoutUi208" or "WorkoutUi209" or
        "WorkoutUi210" or "WorkoutUi211" or "WorkoutUi212" or "WorkoutUi213" or "WorkoutUi214" or
        "WorkoutUi215" or "WorkoutUi216" or "WorkoutUi217" or "WorkoutUi218" or "WorkoutUi219" or
        "EquipmentStairs" or "EquipmentMassageBall";

    // Convert display labels back to the stable Hungarian equipment values used by planning.
    public static string EquipmentStorageValue(string value)
    {
        foreach(var pair in Keys.Where(p=>p.Value is "WorkoutUi208" or "WorkoutUi209" or "WorkoutUi210" or "WorkoutUi211" or "WorkoutUi212" or "WorkoutUi213" or "WorkoutUi214" or "WorkoutUi215" or "WorkoutUi216" or "WorkoutUi217" or "WorkoutUi218" or "WorkoutUi219" or "EquipmentStairs" or "EquipmentMassageBall"))
            if(string.Equals(value,pair.Key,StringComparison.OrdinalIgnoreCase) ||
               string.Equals(value,AppLocalization.TextFor("en",pair.Value),StringComparison.OrdinalIgnoreCase))return pair.Key;
        return value;
    }
}
