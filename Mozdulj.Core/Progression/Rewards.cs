namespace Mozdulj.Core;

/// <summary>
/// XP is a lifetime, monotonically increasing score. Only consumable freeze *tokens*
/// are used when protecting a missed day; XP and level NEVER decrease.
/// </summary>
public static class Rewards
{
    public const int FirstLevelCost = 750;
    public const int LevelCostStep = 250;
    public const int FirstFreezeCost = 500;
    public const int FreezeCostStep = 100;
    public const int MaximumFreezeInventory = 3;
    public static readonly int[] MonthlyThresholds = [4, 8, 15];
    public static string MonthlyTheme(int month) => month switch
    {
        1 => "Januári újrakezdés", 2 => "Februári lendület", 3 => "Tavaszváró mozdulatok",
        4 => "Áprilisi ébredés", 5 => "Májusi egyensúly", 6 => "Nyári lendület",
        7 => "Júliusi kitartás", 8 => "Augusztusi felfedező", 9 => "Őszi újrakezdés",
        10 => "Októberi harmónia", 11 => "Novemberi Mozduló", 12 => "Decemberi nyugalom",
        _ => "Havi mozgáskihívás"
    };

    public static readonly Achievement[] Achievements =
    [
        new("first-step", "🌱", "Első mozdulat", "Teljesíts egy gyakorlatot."),
        new("explorer", "🧭", "Felfedező", "Próbálj ki 10 különböző gyakorlatot."),
        new("variety", "🎨", "Sokszínű", "Próbálj ki 30 különböző gyakorlatot."),
        new("regular", "📅", "Szokásépítő", "Mozogj 15 különböző napon."),
        new("endurance", "🔥", "Kitartó", "Érj el 7 aktív napból álló sorozatot."),
        new("hundred", "🏅", "Száz mozdulat", "Teljesíts 100 gyakorlatot."),
        new("recovery", "🌿", "A pihenés mestere", "Fejezz be egy teljes regeneráló relaxációt."),
        new("balance", "⚖️", "Egyensúlyban", "Teljesíts 5 regeneráló alkalmat."),
        new("first-workout", "🎉", "Megcsináltam!", "Fejezz be egy teljes edzést."),
        new("ten-workout-days", "🌟", "Tíz teljes edzésnap", "Fejezz be teljes edzést 10 különböző napon."),
        new("active-30", "🌼", "Virágzó szokás", "Gyűjts 30 aktív napot."),
        new("active-60", "🌳", "Erős gyökerek", "Gyűjts 60 aktív napot."),
        new("active-100", "💎", "Száz aktív nap", "Gyűjts 100 aktív napot."),
        new("weeks-4", "🗓️", "Hétről hétre", "Mozogj 4 különböző naptári héten."),
        new("weeks-12", "🍀", "Tartós szokás", "Mozogj 12 különböző naptári héten."),
        new("explore-50", "🗺️", "Kíváncsi felfedező", "Próbálj ki 50 különböző gyakorlatot."),
        new("explore-100", "🌈", "A változatosság öröme", "Próbálj ki 100 különböző gyakorlatot."),
        new("all-durations", "⏱️", "Minden időkeretben", "Fejezz be egy-egy 10, 15 és 20 perces célidővel készült edzést."),
        new("recovery-15", "🌙", "Idő magamra", "Fejezz be relaxációt 15 különböző napon."),
        new("recovery-30", "🪷", "Belső nyugalom", "Fejezz be relaxációt 30 különböző napon."),
        new("balanced-weeks-5", "☯️", "Harmóniában", "Öt különböző héten legyen aktív és egy másik napon relaxációs alkalmad.")
    ];

    /// <summary>Whole-life XP never decreases. long replaces int to avoid ordinary level caps.</summary>
    public static long TotalXp(LocalData data) => Math.Max(data.RewardProgress?.LifetimeXp ?? 0L,
        data.Completions.Sum(x => (long)Math.Max(0, x.Xp)));

    /// <summary>At level 1 the next level costs 750 XP; each subsequent costs 250 more.</summary>
    public static long LevelThreshold(long completedTransitions)
    {
        var amount = (decimal)FirstLevelCost * completedTransitions +
            (LevelCostStep / 2m) * completedTransitions * (completedTransitions - 1m);
        return amount >= long.MaxValue ? long.MaxValue : (long)amount;
    }
    private static long CompletedSteps(long xp, Func<long, long> threshold)
    {
        // ~35 binary-search iterations even near long.MaxValue XP.
        long low = 0, high = 1_000_000_000;
        while (low < high)
        {
            long mid = low + (high - low + 1) / 2;
            if (threshold(mid) <= xp) low = mid;
            else high = mid - 1;
        }
        return low;
    }
    public static long Level(LocalData data) => 1 + CompletedSteps(TotalXp(data), LevelThreshold);
    public static long CurrentLevelStartXp(LocalData data) => LevelThreshold(Level(data) - 1);
    public static long NextLevelXp(LocalData data) => LevelThreshold(Level(data));
    public static double LevelFraction(LocalData data)
    {
        var xp = TotalXp(data);
        var start = CurrentLevelStartXp(data);
        var next = NextLevelXp(data);
        return next <= start ? 1 : Math.Clamp((xp - start) / (double)(next - start), 0, 1);
    }

    /// <summary>Freeze checkpoints 500, 1100, 1800, 2600...; nothing is purchased with XP.</summary>
    public static long FreezeThreshold(long milestone)
    {
        var amount = 500m * milestone + 50m * milestone * (milestone - 1m);
        return amount >= long.MaxValue ? long.MaxValue : (long)amount;
    }
    public static long NextFreezeXp(LocalData data)
    {
        var reached = CompletedSteps(TotalXp(data), FreezeThreshold);
        var handled = Math.Max(reached, data.RewardProgress?.ProcessedFreezeMilestones ?? 0);
        return FreezeThreshold(handled + 1);
    }
    public static double FreezeFraction(LocalData data)
    {
        var xp = TotalXp(data);
        var reached = CompletedSteps(xp, FreezeThreshold);
        var handled = Math.Max(reached, data.RewardProgress?.ProcessedFreezeMilestones ?? 0);
        var start = FreezeThreshold(handled);
        var next = FreezeThreshold(handled + 1);
        return next <= start ? 1 : Math.Clamp((xp - Math.Min(xp,start)) / (double)(next - Math.Min(xp,start)), 0, 1);
    }
    public static int FreezeInventory(LocalData data) =>
        Math.Clamp(data.RewardProgress?.AvailableFreezes ?? 0, 0, MaximumFreezeInventory);

    /// <summary>
    /// Call after every XP award and once while loading old data. A threshold only
    /// grants a token once; hitting a threshold with a full inventory grants no overflow.
    /// Idempotent after JSON round-trips and app restarts.
    /// </summary>
    public static int ApplyXpMilestones(LocalData data)
    {
        data.RewardProgress ??= new RewardProgress();
        var progress = data.RewardProgress;
        progress.LifetimeXp = TotalXp(data); // Persist a monotonic high-water mark.
        progress.ProtectedDates ??= [];
        progress.AvailableFreezes = Math.Clamp(progress.AvailableFreezes, 0, MaximumFreezeInventory);
        var reached = (int)Math.Min(int.MaxValue, CompletedSteps(TotalXp(data), FreezeThreshold));
        // Never lower the processed milestone index, even if an old export has
        // fewer completion records than the user's already confirmed lifetime XP.
        var newlyReached = Math.Max(0, reached - progress.ProcessedFreezeMilestones);
        var added = Math.Min(newlyReached, MaximumFreezeInventory - progress.AvailableFreezes);
        progress.AvailableFreezes += added;
        progress.ProcessedFreezeMilestones = Math.Max(progress.ProcessedFreezeMilestones, reached);
        return added;
    }

    public static int ActiveDays(LocalData data, int year, int month) =>
        ActiveDayRules.Dates(data).Count(x =>
            DateOnly.TryParse(x, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) && d.Year == year && d.Month == month);
    public static MonthlyBadgeProgress Monthly(LocalData data, int year, int month)
    {
        var count = ActiveDays(data, year, month);
        return new(year, month, count, MonthlyThresholds.Count(t => count >= t));
    }

    public static int CurrentStreak(LocalData data, DateOnly today)
    {
        var activities = ActiveDayRules.Dates(data);
        var protectedDays = data.RewardProgress?.ProtectedDates?.ToHashSet() ?? [];
        var recovery = data.RecoveryDates.ToHashSet();
        var day = today;
        if (!activities.Contains(day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) &&
            !recovery.Contains(day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) &&
            !protectedDays.Contains(day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)))
            day = day.AddDays(-1);
        int streak = 0;
        for (int safety = 0; safety < 100000; safety++)
        {
            var key = day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            if (activities.Contains(key)) streak++;
            else if (!recovery.Contains(key) && !protectedDays.Contains(key)) break;
            if (day == DateOnly.MinValue) break;
            day = day.AddDays(-1);
        }
        return streak;
    }

    /// <summary>
    /// Protect already missed days only if there is a real streak to preserve and
    /// ALL missing dates since the last activity/protection fit in inventory. No
    /// partial wasting and no future dates. Call on startup / home refresh before
    /// any new daily activity; persist the result. Never counts as XP/active day.
    /// </summary>
    public static int ProtectMissedDays(LocalData data, DateOnly today)
    {
        var progress = data.RewardProgress;
        if (progress is null || FreezeInventory(data) == 0 || today == DateOnly.MinValue)
            return 0;
        var through = today.AddDays(-1);
        var known = ActiveDayRules.Dates(data)
            .Concat(data.RecoveryDates).Concat(progress.ProtectedDates)
            .Select(x => DateOnly.TryParse(x, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d) ? (DateOnly?)d : null)
            .Where(x => x.HasValue && x.Value <= through)
            .Select(x => x!.Value).ToHashSet();
        if (known.Count == 0) return 0;
        var last = known.Max();
        var missing = new List<DateOnly>();
        for (var d = last.AddDays(1); d <= through; d = d.AddDays(1))
        {
            if (!known.Contains(d)) missing.Add(d);
            if (missing.Count > FreezeInventory(data)) return 0;
        }
        if (missing.Count == 0) return 0;
        // A previously broken streak is not reconstructed retrospectively.
        if (CurrentStreak(data, last) == 0) return 0;
        foreach (var missed in missing)
            progress.ProtectedDates.Add(missed.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture));
        progress.AvailableFreezes -= missing.Count;
        return missing.Count;
    }

    /// <summary>Read-only lifetime badge progress. No goals depend on a weekly target,
    /// extra sessions on the same day, or spending protection tokens.</summary>
    public static IReadOnlyList<AchievementProgress> AchievementProgresses(LocalData data,DateOnly today)
    {
        static DateOnly? Parse(string s)=>DateOnly.TryParse(s, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out var d)?d:null;
        static DateOnly Week(DateOnly d)=>d.AddDays(-((int)d.DayOfWeek+6)%7);
        var active=ActiveDayRules.Dates(data).Select(Parse).OfType<DateOnly>().Where(d=>d<=today).ToHashSet();
        var rested=data.RecoveryDates.Select(Parse).OfType<DateOnly>().Where(d=>d<=today).ToHashSet();
        var weeks=active.Select(Week).Distinct().Count();
        var restByWeek=rested.ToLookup(Week);
        var balancedWeeks=active.GroupBy(Week).Count(g=>restByWeek[g.Key].Any(r=>g.Any(d=>d!=r)));
        var full=data.Plans.SelectMany(p=>p.Workouts.Where(w=>w.Kind=="standard" &&
            w.Status=="completed" && PassRewards.IsFullyResolved(data,w))
            .Select(w=>(Date:Parse(string.IsNullOrWhiteSpace(w.FinishedLocalDate)?
                (string.IsNullOrWhiteSpace(w.StartedLocalDate)?p.Date:w.StartedLocalDate):w.FinishedLocalDate),
                w.TargetMinutes))).Where(x=>x.Date.HasValue && x.Date.Value<=today).ToList();
        var fullDays=full.Select(x=>x.Date).Distinct().Count();
        var durations=full.Select(x=>x.TargetMinutes).Where(m=>m is 10 or 15 or 20).Distinct().Count();
        var count=data.Completions.Count;
        var unique=data.Completions.Select(x=>x.ExerciseId).Where(x=>!string.IsNullOrWhiteSpace(x)).Distinct().Count();
        var days=active.Count;
        var recovery=rested.Count;
        var streak=CurrentStreak(data,today);
        var existing=(data.UnlockedBadgeIds??[]).ToHashSet();
        var metrics=new Dictionary<string,(string Group,int Current,int Target)>
        {
            ["first-step"]=("Movement",count,1),
            ["explorer"]=("Variety",unique,10),
            ["variety"]=("Variety",unique,30),
            ["regular"]=("Consistency",days,15),
            ["endurance"]=("Consistency",streak,7),
            ["hundred"]=("Movement",count,100),
            ["recovery"]=("Recovery",recovery,1),
            ["balance"]=("Recovery",recovery,5),
            ["first-workout"]=("Movement",fullDays,1),
            ["ten-workout-days"]=("Movement",fullDays,10),
            ["active-30"]=("Consistency",days,30),
            ["active-60"]=("Consistency",days,60),
            ["active-100"]=("Consistency",days,100),
            ["weeks-4"]=("Consistency",weeks,4),
            ["weeks-12"]=("Consistency",weeks,12),
            ["explore-50"]=("Variety",unique,50),
            ["explore-100"]=("Variety",unique,100),
            ["all-durations"]=("Variety",durations,3),
            ["recovery-15"]=("Recovery",recovery,15),
            ["recovery-30"]=("Recovery",recovery,30),
            ["balanced-weeks-5"]=("Recovery",balancedWeeks,5)
        };
        return Achievements.Select(b=>{
            var m=metrics[b.Id];
            var earned=existing.Contains(b.Id);
            return new AchievementProgress(b,m.Group,earned?m.Target:Math.Min(m.Current,m.Target),m.Target,earned);
        }).ToArray();
    }

    /// <summary>Permanent achievement awards, independent of spent freeze tokens.
    /// Existing IDs are preserved and new achievements can be earned from saved history.</summary>
    public static IReadOnlyList<Achievement> UnlockAchievements(LocalData data, DateOnly today)
    {
        data.UnlockedBadgeIds ??= [];
        var earned=AchievementProgresses(data,today).Where(x=>!x.Earned && x.Current>=x.Target)
            .Select(x=>x.Badge).ToArray();
        data.UnlockedBadgeIds.AddRange(earned.Select(x=>x.Id));
        return earned;
    }
}
