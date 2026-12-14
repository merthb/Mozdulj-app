using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

/// <summary>One validation path for starting from Today or the workout preview.</summary>
internal static class WorkoutStartFlow
{
    public static async Task StartAsync(Page page,AppState state,Workout workout,string? recoverySource=null)
    {
        if(!WorkoutDay.CanPlay(state.Data,workout,state.Today))
        {
            await page.DisplayAlertAsync(AppLocalization.Text("WorkoutDayEnded"),AppLocalization.Text("WorkoutDayEndedHint"),AppLocalization.Text("OK"));
            return;
        }
        if(workout.Kind=="recovery" ? !RecoveryRoutine.IsValid(workout) :
            workout.Status=="planned" && !WorkoutCoherence.IsReadyToStart(state.Catalog,workout))
        {
            await page.DisplayAlertAsync(AppLocalization.Text("WorkoutUi152"),
                AppLocalization.Text("WorkoutUi153"),AppLocalization.Text("OK"));
            return;
        }
        await OpenPlayerAsync(page,state,workout,recoverySource:recoverySource);
    }

    public static async Task OpenPlayerAsync(Page page,AppState state,Workout workout,bool replay=false,string? recoverySource=null)
    {
        if(!replay && !WorkoutDay.CanPlay(state.Data,workout,state.Today))
        {
            await page.DisplayAlertAsync(AppLocalization.Text("WorkoutDayEnded"),AppLocalization.Text("WorkoutDayEndedHint"),AppLocalization.Text("OK"));
            return;
        }
        var origin=page.Navigation;
        if(origin.ModalStack.Count>0)return;
        try
        {
            var player=new WorkoutPlayerPage(state,workout,replay,origin,recoverySource);
            await origin.PushModalAsync(player,animated:true);
        }
        catch(Exception ex)
        {
            await page.DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));
        }
    }
}
