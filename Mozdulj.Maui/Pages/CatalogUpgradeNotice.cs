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
                ? "Duplicate exercises have been consolidated and the 3D models improved. Personal edits to built-in exercises have been reset to the default content. Your own exercises, favourites, workout history and achievements are preserved."
                : "Az ismétlődő gyakorlatokat összevontuk, és javítottuk a 3D modelleket. Az alapgyakorlatokon végzett egyéni módosításaid visszaálltak a gyári állapotra. Saját gyakorlataid, kedvenceid, edzési előzményeid és eredményeid megmaradtak.",
            AppLocalization.Text("OK"));
        await state.AcknowledgeCatalogUpgradeAsync();
    }
}
