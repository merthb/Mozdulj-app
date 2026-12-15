using Mozdulj.Maui.Services;
using Mozdulj.Core;
using Microsoft.Maui.Hosting;
using Microsoft.Extensions.DependencyInjection;
namespace Mozdulj.Maui;

public static class MauiProgram
{
    public static Microsoft.Maui.Hosting.MauiApp CreateMauiApp()
    {
        var builder = Microsoft.Maui.Hosting.MauiApp.CreateBuilder();
        builder.UseMauiApp<App>();
        builder.Services.AddSingleton<TimeProvider>(TimeProvider.System);
        builder.Services.AddSingleton<IAppStateStore,MauiAppStateStore>();
        builder.Services.AddSingleton<AppState>();
        return builder.Build();
    }
}
