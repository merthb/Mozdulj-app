using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

internal static class CatalogUpgradeNotice
{
    public static async Task ShowAsync(Page page,AppState state)
    {
        if(state.Data.CatalogUpgradeNoticePending!=true) return;
        await page.DisplayAlertAsync(
            AppLocalization.IsEnglish ? "Your exercise library has been updated!" : "Megújult a gyakorlattár!",
            AppLocalization.IsEnglish
                ? "Duplicate exercises have been consolidated and the 3D models improved. Built-in exercises are now read-only; previous personal edits have been reset to the approved default content. Your own exercises, favourites, workout history and achievements are preserved."
                : "Az ismétlődő gyakorlatokat összevontuk, és javítottuk a 3D modelleket. Az alapgyakorlatok mostantól nem szerkeszthetők; a korábbi egyéni módosításokat visszaállítottuk a jóváhagyott gyári tartalomra. Saját gyakorlataid, kedvenceid, edzési előzményeid és eredményeid megmaradtak.",
            AppLocalization.Text("OK"));
        await state.AcknowledgeCatalogUpgradeAsync();
    }
}
