using Mozdulj.Core;
using System.Text.Json;

internal static class WorkoutDayRegression
{
    public static void Run()
    {
        var midnight=new DateTime(2026,12,15,0,0,0);
        var d=new LocalData();
        var previous=new Workout{Status="in_progress",StartedLocalDate="2026-12-14"};
        d.Plans.Add(new DailyPlan{Date="2026-12-14",Workouts=[previous]});
        Require(WorkoutDay.For(d,midnight)==new DateOnly(2026,12,15),"Midnight default.");
        Require(!WorkoutDay.CanPlay(d,previous,WorkoutDay.For(d,midnight)),"Old sessions cannot resume.");
        d.Preferences.DayBoundaryMinutes=180;
        Require(WorkoutDay.For(d,midnight.AddHours(3).AddSeconds(-1))==new DateOnly(2026,12,14),"03:00 cutoff.");
        Require(WorkoutDay.CanPlay(d,previous,WorkoutDay.For(d,midnight)),"Same exercise day can resume.");
        Require(!WorkoutDay.CanPlay(d,previous,WorkoutDay.For(d,midnight.AddHours(3))),"Cutoff blocks resume.");
        d.Plans.Add(new DailyPlan{Date="2026-12-15",Workouts=[new Workout()]});
        Require(WorkoutDay.For(d,midnight.AddHours(1))==new DateOnly(2026,12,15),"Changing cutoff cannot rewind an opened day.");
        Require(!WorkoutDay.ValidBoundary(-1)&&!WorkoutDay.ValidBoundary(181)&&WorkoutDay.ValidBoundary(0)&&WorkoutDay.ValidBoundary(180),"Boundary validation.");
        var copy=JsonSerializer.Deserialize<LocalData>(JsonSerializer.Serialize(d,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
        Require(copy.Preferences.DayBoundaryMinutes==180,"Backup roundtrip.");
        Console.WriteLine("PASS configurable exercise day and same-day-only playback");
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
