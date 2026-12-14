using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

/// <summary>One validation path for starting from Today or the workout preview.</summary>
internal static class WorkoutStartFlow
{
    public static async Task StartAsync(Page page,AppState state,Workout workout)
    {
        if(workout.Status is not ("planned" or "in_progress"))return;
        if(workout.Kind=="recovery" ? !RecoveryRoutine.IsValid(workout) :
            !WorkoutCoherence.IsReadyToStart(state.Catalog,workout))
        {
            await page.DisplayAlertAsync(AppLocalization.Text("WorkoutUi152"),
                AppLocalization.Text("WorkoutUi153"),AppLocalization.Text("OK"));
            return;
        }
        await OpenPlayerAsync(page,state,workout);
    }

    public static async Task OpenPlayerAsync(Page page,AppState state,Workout workout,bool replay=false)
    {
        var origin=page.Navigation;
        if(origin.ModalStack.Count>0)return;
        var player=new WorkoutPlayerPage(state,workout,replay,origin);
        await origin.PushModalAsync(player,animated:true);
    }
}
