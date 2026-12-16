using Mozdulj.Core;
using System.Text.Json;

internal static class WorkoutDayRegression
{
    public static void Run()
    {
        var options=WorkoutDay.BoundaryOptions().ToArray();
        Require(options.Length==181 && options.First()==0 && options.Last()==180 &&
            options.All(x=>WorkoutDay.ValidBoundary(x)),"UI choices include every minute from 00:00 to 03:00 only.");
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
        ResolveOnlyCurrentExerciseOnItsOwnDay();
        OpenSessionRetainsStartDay();
        RestoreDoesNotShareLivePlans();
        Console.WriteLine("PASS configurable exercise day and same-day-only playback");
    }
    static void ResolveOnlyCurrentExerciseOnItsOwnDay()
    {
        var before=new DateTime(2026,12,31,23,59,59);
        var item=new WorkoutItem{Id="last",Status="pending"};
        var other=new WorkoutItem{Id="other",Status="pending"};
        var workout=new Workout{Status="in_progress",StartedLocalDate="2026-12-31",
            PlaybackPhase="exercise",CurrentIndex=1,Items=[other,item]};
        var data=new LocalData();
        data.Plans.Add(new DailyPlan{Date="2026-12-31",Workouts=[workout]});
        var day=WorkoutDay.For(data,before);
        Require(WorkoutDay.CanResolveItem(data,workout,item,day),"Current exercise is resolvable before cutoff.");
        Require(!WorkoutDay.CanResolveItem(data,workout,other,day),"Cannot resolve a different item.");
        Require(!WorkoutDay.CanResolveItem(data,workout,new WorkoutItem{Id=item.Id},day),"Cannot resolve detached item.");
        Require(!WorkoutDay.CanResolveItem(data,workout,item,WorkoutDay.For(data,before.AddSeconds(1))),
            "Previous-day item cannot receive new-year credit.");
        data.Preferences.DayBoundaryMinutes=90;
        Require(WorkoutDay.CanResolveItem(data,workout,item,WorkoutDay.For(data,before.AddMinutes(90))),
            "Custom cutoff retains previous exercise day until 01:30.");
        Require(!WorkoutDay.CanResolveItem(data,workout,item,WorkoutDay.For(data,before.AddMinutes(90).AddSeconds(1))),
            "Custom cutoff blocks previous-day resolution at 01:30.");
        workout.CurrentIndex=-1;
        Require(!WorkoutDay.CanResolveItem(data,workout,item,day),"Invalid cursor cannot receive credit.");
        workout.CurrentIndex=1;
        workout.PlaybackPhase="transition";
        Require(!WorkoutDay.CanResolveItem(data,workout,item,day),"Transition cannot credit a pending exercise.");
        workout.PlaybackPhase="exercise";
        item.Status="completed";
        Require(!WorkoutDay.CanResolveItem(data,workout,item,day),"Already completed item cannot be credited again.");
        item.Status="pending";
        workout.Status="partial";
        Require(!WorkoutDay.CanResolveItem(data,workout,item,day),"Finalized workout cannot receive further credit.");
    }
    static void OpenSessionRetainsStartDay()
    {
        foreach(var boundary in new[]{0,90,180})
        {
            var data=new LocalData();
            data.Preferences.DayBoundaryMinutes=boundary;
            var cutoff=new DateTime(2027,1,1).AddMinutes(boundary);
            var startedOn=WorkoutDay.For(data,cutoff.AddSeconds(-1));
            var item=new WorkoutItem{Id="crossing",Status="pending"};
            var workout=new Workout{Status="in_progress",StartedLocalDate=startedOn.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture),
                PlaybackPhase="exercise",CurrentIndex=0,Items=[item]};
            data.Plans.Add(new DailyPlan{Date=workout.StartedLocalDate,Workouts=[workout]});
            var today=WorkoutDay.For(data,cutoff.AddMinutes(15));
            Require(today==new DateOnly(2027,1,1) && startedOn==new DateOnly(2026,12,31),
                "Session crosses calendar and reward month boundary.");
            Require(WorkoutDay.CanContinueOpenSession(startedOn,today,false),
                "Open player continues without a deadline.");
            Require(WorkoutDay.CanResolveItem(data,workout,item,startedOn),
                "Completion is valid for original exercise day.");
            Require(!WorkoutDay.CanResolveItem(data,workout,item,today),
                "Completion must not consume the next day's XP allowance.");
            Require(!WorkoutDay.CanContinueOpenSession(startedOn,today,leftPlayer:false,backgrounded:true),
                "Background-paused session cannot resume on the next exercise day.");
            Require(WorkoutDay.CanContinueOpenSession(startedOn,startedOn,leftPlayer:false,backgrounded:true),
                "Background-paused standard session can resume on the original exercise day.");
            var evening=WorkoutDay.For(data,new DateTime(2026,12,31,22,56,0));
            var morning=WorkoutDay.For(data,new DateTime(2027,1,1,8,0,0));
            Require(!WorkoutDay.CanContinueOpenSession(evening,morning,leftPlayer:false,backgrounded:true),
                "An overnight background pause cannot carry yesterday's exercise into the morning.");
            Require(!WorkoutDay.CanContinueOpenSession(startedOn,today,leftPlayer:true),
                "Explicitly left player cannot resume on the next day.");
            var restored=JsonSerializer.Deserialize<LocalData>(JsonSerializer.Serialize(data,CatalogCodec.JsonOptions),CatalogCodec.JsonOptions)!;
            var savedWorkout=restored.Plans.Single().Workouts.Single();
            Require(WorkoutDay.CanPlay(restored,savedWorkout,startedOn),
                "Process restart on original exercise day can reopen saved standard progress.");
            Require(!WorkoutDay.CanPlay(restored,savedWorkout,today),
                "Process restart on a new exercise day cannot reopen saved standard progress.");
            Require(!WorkoutDay.CanPlay(data,workout,today),
                "Old offer cannot be reopened.");
            Require(WorkoutDay.CanContinueOpenSession(startedOn,startedOn,true),
                "Same-day interruption may resume standard workout.");
        }
    }
    static void RestoreDoesNotShareLivePlans()
    {
        var current=new LocalData();
        var liveWorkout=new Workout{Id="live-workout",Status="in_progress"};
        var liveRecovery=new Workout{Id="live-recovery",Status="planned"};
        current.Plans.Add(new DailyPlan{Date="2026-12-14",Workouts=[liveWorkout],RecoveryWorkout=liveRecovery});
        current.Plans.Add(new DailyPlan{Date="2026-12-15",Workouts=[new Workout{Id="next",Status="planned"}]});
        var restored=new LocalData();
        restored.Plans.Add(new DailyPlan{Date="2026-12-14"});
        WorkoutHistoryMerge.Merge(restored,current);
        restored.Plans[0].Workouts[0].Status="cancelled";
        restored.Plans[0].RecoveryWorkout!.Status="completed";
        restored.Plans[1].Workouts[0].Status="cancelled";
        Require(liveWorkout.Status=="in_progress","Adopted slot must not mutate live workout.");
        Require(liveRecovery.Status=="planned","Adopted recovery must not mutate live workout.");
        Require(current.Plans[1].Workouts[0].Status=="planned","Adopted day must not mutate live plan.");
    }
    static void Require(bool ok,string message){if(!ok)throw new InvalidOperationException(message);}
}
