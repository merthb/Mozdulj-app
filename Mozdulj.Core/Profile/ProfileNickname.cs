namespace Mozdulj.Core;

public static class ProfileNickname
{
    public static string? Normalize(string? value)
    {
        var clean=value?.Trim();
        if (string.IsNullOrWhiteSpace(clean)) return null;
        return clean.Length > 40 ? clean[..40] : clean;
    }

    public static string Greeting(string? nickname)
        => Normalize(nickname) is { } name ? AppLocalization.Format("TodayGreetingNickname",name) : AppLocalization.Text("TodayGreeting");

    public static string Reminder(string? language,string? nickname)
        => Normalize(nickname) is { } name
            ? string.Format(System.Globalization.CultureInfo.CurrentCulture,AppLocalization.TextFor(language,"ReminderNickname"),name)
            : AppLocalization.TextFor(language,"SettingsUi101");
}
