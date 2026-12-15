namespace Mozdulj.Core;

/// <summary>Local exercise-day boundary, midnight by default. Historical dates are never rewritten.</summary>
public static class WorkoutDay
{
    public const int MaximumBoundaryMinutes=180;
    public static IEnumerable<int> BoundaryOptions()=>Enumerable.Range(0,MaximumBoundaryMinutes+1);
    public static bool ValidBoundary(int? minutes)=>minutes is null or >=0 and <=MaximumBoundaryMinutes;
    public static DateOnly FromLocal(DateTime localTime,int boundaryMinutes=0) =>
        DateOnly.FromDateTime(localTime.AddMinutes(-Math.Clamp(boundaryMinutes,0,MaximumBoundaryMinutes)));
    public static DateOnly For(LocalData data,DateTime localTime)
    {
        var day=FromLocal(localTime,data.Preferences.DayBoundaryMinutes??0);
        // Moving the cutoff later after today's plan already exists must not
        // reopen yesterday's plan or create a second daily reward period.
        var calendarDay=DateOnly.FromDateTime(localTime);
        return day<calendarDay && data.Plans.Any(p=>p.Date==calendarDay.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))
            ?calendarDay:day;
    }
    /// <summary>Resolves the exercise day using an injectable clock and its local time zone.</summary>
    public static DateOnly For(LocalData data, TimeProvider clock) =>
        For(data, clock.GetLocalNow().DateTime);

    public static DateOnly For(LocalData data) => For(data, TimeProvider.System);
    public static DateOnly Today => FromLocal(TimeProvider.System.GetLocalNow().DateTime);
    public static bool CanPlay(LocalData data,Workout workout,DateOnly day)
    {
        if(workout.Status is not (WorkoutStatuses.Planned or WorkoutStatuses.InProgress))return false;
        var key=day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        if(workout.Status==WorkoutStatuses.InProgress && !string.IsNullOrWhiteSpace(workout.StartedLocalDate) &&
            workout.StartedLocalDate!=key)return false;
        return data.Plans.Any(p=>p.Date==key && (p.Workouts.Any(w=>ReferenceEquals(w,workout)) ||
            ReferenceEquals(p.RecoveryWorkout,workout)));
    }
    /// <summary>Only a foreground session can cross the exercise-day boundary.
    /// A background pause or an explicit exit may resume on the original day only.
    /// A new player after process death is separately guarded by CanPlay.</summary>
    public static bool CanContinueOpenSession(DateOnly startedOn,DateOnly today,bool leftPlayer,
        bool backgrounded=false) =>
        startedOn==today || (!leftPlayer && !backgrounded);

    /// <summary>Only the current pending exercise of a live, same-day session may be resolved.</summary>
    public static bool CanResolveItem(LocalData data,Workout workout,WorkoutItem item,DateOnly day) =>
        CanPlay(data,workout,day) && workout.Status==WorkoutStatuses.InProgress &&
        workout.PlaybackPhase=="exercise" && item.Status==WorkoutItemStatuses.Pending &&
        workout.CurrentIndex>=0 && workout.CurrentIndex<workout.Items.Count &&
        ReferenceEquals(workout.Items[workout.CurrentIndex],item);
}
