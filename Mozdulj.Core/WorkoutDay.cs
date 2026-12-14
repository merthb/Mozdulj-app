namespace Mozdulj.Core;

/// <summary>Local exercise-day boundary, midnight by default. Historical dates are never rewritten.</summary>
public static class WorkoutDay
{
    public const int MaximumBoundaryMinutes=180;
    public static bool ValidBoundary(int? minutes)=>minutes is null or >=0 and <=MaximumBoundaryMinutes;
    public static DateOnly FromLocal(DateTime localTime,int boundaryMinutes=0) =>
        DateOnly.FromDateTime(localTime.AddMinutes(-Math.Clamp(boundaryMinutes,0,MaximumBoundaryMinutes)));
    public static DateOnly For(LocalData data,DateTime localTime)
    {
        var day=FromLocal(localTime,data.Preferences.DayBoundaryMinutes??0);
        // Moving the cutoff later after today's plan already exists must not
        // reopen yesterday's plan or create a second daily reward period.
        var calendarDay=DateOnly.FromDateTime(localTime);
        return day<calendarDay && data.Plans.Any(p=>p.Date==calendarDay.ToString("yyyy-MM-dd"))
            ?calendarDay:day;
    }
    public static DateOnly For(LocalData data)=>For(data,DateTime.Now);
    public static DateOnly Today => FromLocal(DateTime.Now);
    public static bool CanPlay(LocalData data,Workout workout,DateOnly day)
    {
        if(workout.Status is not ("planned" or "in_progress"))return false;
        var key=day.ToString("yyyy-MM-dd");
        if(workout.Status=="in_progress" && !string.IsNullOrWhiteSpace(workout.StartedLocalDate) &&
            workout.StartedLocalDate!=key)return false;
        return data.Plans.Any(p=>p.Date==key && (p.Workouts.Any(w=>ReferenceEquals(w,workout)) ||
            ReferenceEquals(p.RecoveryWorkout,workout)));
    }
}
