namespace Mozdulj.Core;

public static class ChallengePresentation
{
    private static readonly string[] MonthKeys = ["SettingsUi125", "SettingsUi126", "SettingsUi127", "SettingsUi128", "SettingsUi129", "SettingsUi130", "SettingsUi131", "SettingsUi132", "SettingsUi133", "SettingsUi134", "SettingsUi135", "SettingsUi136"];
    private static readonly Dictionary<string,(string Title,string Description)> BadgeKeys = new(StringComparer.Ordinal)
    {
        ["first-step"] = ("SettingsUi137", "SettingsUi138"),
        ["explorer"] = ("SettingsUi139", "SettingsUi140"),
        ["variety"] = ("SettingsUi141", "SettingsUi142"),
        ["regular"] = ("SettingsUi143", "SettingsUi144"),
        ["endurance"] = ("SettingsUi145", "SettingsUi146"),
        ["hundred"] = ("SettingsUi147", "SettingsUi148"),
        ["recovery"] = ("SettingsUi149", "SettingsUi150"),
        ["balance"] = ("SettingsUi151", "SettingsUi152"),
        ["first-workout"] = ("BadgeNew0Title","BadgeNew0Description"),
        ["ten-workout-days"] = ("BadgeNew1Title","BadgeNew1Description"),
        ["active-30"] = ("BadgeNew2Title","BadgeNew2Description"),
        ["active-60"] = ("BadgeNew3Title","BadgeNew3Description"),
        ["active-100"] = ("BadgeNew4Title","BadgeNew4Description"),
        ["weeks-4"] = ("BadgeNew5Title","BadgeNew5Description"),
        ["weeks-12"] = ("BadgeNew6Title","BadgeNew6Description"),
        ["explore-50"] = ("BadgeNew7Title","BadgeNew7Description"),
        ["explore-100"] = ("BadgeNew8Title","BadgeNew8Description"),
        ["all-durations"] = ("BadgeNew9Title","BadgeNew9Description"),
        ["recovery-15"] = ("BadgeNew10Title","BadgeNew10Description"),
        ["recovery-30"] = ("BadgeNew11Title","BadgeNew11Description"),
        ["balanced-weeks-5"] = ("BadgeNew12Title","BadgeNew12Description"),
    };
    public static string Month(int month) => month is >= 1 and <= 12 ? AppLocalization.Text(MonthKeys[month-1]) : Rewards.MonthlyTheme(month);
    public static string BadgeTitle(Achievement badge) => BadgeKeys.TryGetValue(badge.Id,out var keys) ? AppLocalization.Text(keys.Title) : badge.Title;
    public static string BadgeDescription(Achievement badge) => BadgeKeys.TryGetValue(badge.Id,out var keys) ? AppLocalization.Text(keys.Description) : badge.Description;
    public static string GoalTitle(MonthlyGoal goal) => !AppLocalization.IsEnglish ? goal.Title : goal.Kind switch
    {
        MonthlyChallengeKinds.ActiveDays => AppLocalization.Text("SettingsUi153"),
        MonthlyChallengeKinds.RegionExercises => AppLocalization.Format("SettingsUi154",RegionTaxonomy.AreaLabel(goal.TargetKey)),
        MonthlyChallengeKinds.EquipmentDays => AppLocalization.Format("SettingsUi155",PresentationText.Known(goal.TargetKey)),
        MonthlyChallengeKinds.CategoryDays => AppLocalization.Format("SettingsUi156",PresentationText.Known(goal.TargetKey)),
        _ => goal.Title
    };
    public static string GoalUnit(MonthlyGoal goal) => !AppLocalization.IsEnglish ? goal.Unit : goal.Kind switch
    {
        MonthlyChallengeKinds.ActiveDays => AppLocalization.Text("SettingsUi157"),
        MonthlyChallengeKinds.RegionExercises => AppLocalization.Text("SettingsUi158"),
        MonthlyChallengeKinds.EquipmentDays or MonthlyChallengeKinds.CategoryDays => AppLocalization.Text("SettingsUi159"),
        _ => goal.Unit
    };
}
