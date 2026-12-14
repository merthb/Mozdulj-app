using Mozdulj.Core;
using Microsoft.Maui.Storage;

namespace Mozdulj.Maui.Pages;

internal static class FirstUseGuide
{
    private const string Key="first_use_guide_dismissed_v1";
    public static bool Dismissed=>Preferences.Default.Get(Key,false);
    public static void Dismiss()=>Preferences.Default.Set(Key,true);
    public static Border Create()=>UI.Card(
        UI.Label(AppLocalization.Text("GuideTitle"),18,true),
        UI.Label("1. "+AppLocalization.Text("GuideChoice"),14),
        UI.Label("2. "+AppLocalization.Text("GuideCustomize"),14),
        UI.Label("3. "+AppLocalization.Text("GuidePass"),14));
    public static Page CreatePage()
    {
        var page=new ContentPage();
        UI.Setup(page,AppLocalization.Text("GuideTitle"));
        page.Content=new ScrollView{Content=new VerticalStackLayout{Padding=new Thickness(18),Children={Create()}}};
        return page;
    }
}
