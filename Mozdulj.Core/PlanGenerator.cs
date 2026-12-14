namespace Mozdulj.Core;

/// <summary>
/// Anatomy-aware local plan composer. Main work determines which regions must be
/// prepared and subsequently cooled down. A shorter coherent plan is preferred
/// over filling a time target with unrelated exercises.
/// </summary>
public sealed class PlanGenerator
{
    private static readonly (string Theme,string Title,string Description,string[] Categories)[] Templates =
    [
        ("activation","Kímélő aktiválás","Átmozgatás, kontroll és könnyű aktív feladatok",["egyensúly","erősítés"]),
        ("strength","Erő és stabilitás","Célzott, kontrollált izomaktiválás és stabilitás",["erősítés"]),
        ("control","Egyensúly és testtudat","Tudatos, változatos mozdulatok és levezetés",["egyensúly","erősítés"])
    ];

    // Same adequacy rule for automatic recommendations and manual focus choices.
    // The upper tolerance is already enforced in Compose.
    public static bool MeetsTarget(Workout workout) =>
        workout.EstimatedSeconds*100L>=workout.TargetMinutes*60L*83;

    private static IEnumerable<string[]> FocusCombinations(string primary,IEnumerable<string> related)
    {
        var areas=related.Distinct().ToArray();
        yield return [primary];
        foreach(var area in areas)yield return [primary,area];
        for(var i=0;i<areas.Length;i++)
            for(var j=i+1;j<areas.Length;j++)yield return [primary,areas[i],areas[j]];
    }

    public DailyPlan Generate(ExerciseCatalog catalog, UserPreferences prefs,
        IReadOnlyCollection<string> favorites, IReadOnlyCollection<CompletionRecord> history, DateOnly today)
    {
        var eligible = Eligible(catalog, prefs);
        if (eligible.Count(x=>x.Phase=="main")<1 ||
            eligible.Count(x=>x.Phase=="warmup")<1 || eligible.Count(x=>x.Phase=="cooldown")<1)
            throw new WorkoutUnavailableException(AppLocalization.Text("Validation029"));
        var usedToday = new HashSet<string>(StringComparer.Ordinal);
        var usedAreas = new HashSet<string>(StringComparer.Ordinal);
        var recent=Recent(history,today,catalog);
        var preferredAreas=RegionTaxonomy.NormalizeFocus(prefs.FocusRegions);
        var plan=new DailyPlan { Date=today.ToString("yyyy-MM-dd"),CatalogVersion=catalog.CatalogVersion };
        for(var slot=1;slot<=3;slot++)
        {
            // Feasible main areas first; bounded catalog-size preference so date/history
            // can vary today's selection instead of always choosing the largest area.
            var options=WorkoutFocus.Areas.Where(a=>eligible.Any(e=>e.Phase=="main" && WorkoutFocus.Matches(e,a)))
                // Prefer a new preferred region, then a different available region.
                // Reuse a previous focus only when distinct options are insufficient.
                .OrderBy(x=>usedAreas.Contains(x))
                .ThenByDescending(x=>preferredAreas.Contains(x))
                .ThenByDescending(x=>
                    Math.Min(8,eligible.Count(e=>e.Phase=="main" && WorkoutFocus.Matches(e,x)))*0.5
                    - Math.Min(8,eligible.Count(e=>e.Phase=="main" && WorkoutFocus.Matches(e,x) && recent.Contains(e.Id)))*0.75
                    + (HashString($"{today.DayNumber}/{prefs.UserId}/{slot}/{x}")%1000)/100.0)
                .ToArray();
            Workout? best=null;
            Workout? adequate=null;
            foreach(var primary in options)
            {
                var related=WorkoutFocus.Related(primary).OrderBy(x=>usedAreas.Contains(x))
                    .ThenByDescending(x=>preferredAreas.Contains(x)).ToArray();
                foreach(var focus in FocusCombinations(primary,related))
                {
                    try
                    {
                        var candidate=ComposeFocus(catalog,prefs,eligible,slot,focus,[],favorites,recent,usedToday,today);
                        // Prefer distinct primary focus, with a coherent near-target plan.
                        if(MeetsTarget(candidate))
                        {
                            adequate=candidate;
                            break;
                        }
                        // A coherent but short offer is a last resort only. Continue
                        // through all other regions before accepting it.
                        if(best is null || candidate.EstimatedSeconds>best.EstimatedSeconds)best=candidate;
                    }
                    catch(InvalidOperationException) { }
                }
                if(adequate is not null)break;
            }
            best=adequate??best;
            if(best is null) throw new WorkoutUnavailableException(AppLocalization.Text("Validation030"));
            plan.Workouts.Add(best);
            foreach(var area in best.FocusAreaIds??[]) usedAreas.Add(area);
            foreach(var item in best.Items) usedToday.Add(item.ExerciseId);
        }
        return plan;
    }

    private static UserPreferences SlotPreferences(UserPreferences prefs,int slot) => new()
    {
        UserId=prefs.UserId,WorkoutMinutes=WorkoutFocus.MinutesForSlot(slot),
        MaximumDifficulty=3,TransitionSeconds=7,WeeklyTargetDays=prefs.WeeklyTargetDays,
        AvailableEquipment=prefs.AvailableEquipment,ExcludedExercises=prefs.ExcludedExercises,
        PreferredCategories=prefs.PreferredCategories,FocusRegions=prefs.FocusRegions
    };

    private static Workout ComposeFocus(ExerciseCatalog catalog,UserPreferences prefs,List<Exercise> eligible,
        int slot,IReadOnlyList<string> focus,IReadOnlyCollection<Exercise> required,
        IReadOnlyCollection<string> favorites,HashSet<string> recent,HashSet<string> used,DateOnly today)
    {
        if(!WorkoutFocus.Valid(focus)) throw new InvalidOperationException(AppLocalization.Text("FocusInvalid"));
        var scoped=WorkoutFocus.Filter(eligible,focus);
        if(required.Any(e=>!scoped.Contains(e))) throw new InvalidOperationException(AppLocalization.Text("FocusUnavailable"));
        var slotPrefs=SlotPreferences(prefs,slot);
        var group=Anatomy.Groups.OrderByDescending(g=>scoped.Count(e=>e.Phase=="main" && Anatomy.InGroup(e,g))).First();
        var result=Compose(catalog,slotPrefs,scoped,slot,"focused","Fókuszált edzés","",
            prefs.PreferredCategories.ToArray(),required,group,favorites,recent,used,today,focus);
        result.FocusAreaIds=focus.ToList();
        return result;
    }

    public Workout RecomposeWithFocus(ExerciseCatalog catalog,UserPreferences prefs,Workout existing,
        IReadOnlyList<string> focus,IReadOnlyCollection<string> favorites,
        IReadOnlyCollection<CompletionRecord> history,DateOnly today)
    {
        if(existing.Kind!="standard" || existing.Status!="planned" || existing.Items.Any(x=>x.Status!="pending"))
            throw new InvalidOperationException(AppLocalization.Text("Validation031"));
        var eligible=Eligible(catalog,prefs);
        var required=existing.Items.Where(x=>x.IsRequired)
            .Select(x=>eligible.FirstOrDefault(e=>e.Id==x.ExerciseId) ??
                throw new InvalidOperationException(AppLocalization.Text("FocusUnavailable"))).ToList();
        var candidate=ComposeFocus(catalog,prefs,eligible,existing.Slot,focus,required,favorites,Recent(history,today,catalog),[],today);
        if(!MeetsTarget(candidate))throw new InvalidOperationException(AppLocalization.Text("FocusTooShort"));
        return candidate;
    }

    /// <summary>Recompose an UNSTARTED workout around explicitly requested catalog entries.
    /// The selected IDs may belong to any phase, which is preserved.</summary>
    public Workout RecomposeWithRequired(ExerciseCatalog catalog, UserPreferences prefs,
        Workout existing, IReadOnlyCollection<string> requiredIds,
        IReadOnlyCollection<string> favorites, IReadOnlyCollection<CompletionRecord> history, DateOnly today)
    {
        if(existing.Status!="planned" || existing.Items.Any(x=>x.Status!="pending"))
            throw new InvalidOperationException(AppLocalization.Text("Validation031"));
        if(requiredIds.Count==0)
            throw new InvalidOperationException(AppLocalization.Text("Validation032"));
        if(requiredIds.Count!=requiredIds.Distinct(StringComparer.Ordinal).Count())
            throw new InvalidOperationException(AppLocalization.Text("Validation033"));
        var eligible=Eligible(catalog,prefs);
        var requested=requiredIds.Select(id=>eligible.FirstOrDefault(x=>x.Id==id) ??
            throw new InvalidOperationException(AppLocalization.Format("Validation116", id))).ToList();
        if(existing.FocusAreaIds is { Count: > 0 } focus)
            return ComposeFocus(catalog,prefs,eligible,existing.Slot,focus,requested,favorites,Recent(history,today,catalog),[],today);
        var t=Templates[Math.Clamp(existing.Slot-1,0,2)];
        var requiredMain=requested.Where(x=>x.Phase=="main").ToList();
        var preferredGroup=Anatomy.Groups.OrderByDescending(g=>requested.Count(e=>Anatomy.InGroup(e,g)) +
            prefs.FocusRegions.Count(r=>Anatomy.InGroup(new Exercise { Regions=[r] },g))).First();
        // Required exercises from different body areas can be combined IF warmup/cooldown
        // support each of them; don't discard any mandatory target.
        var rebuilt=Compose(catalog,prefs,eligible,existing.Slot,existing.Theme,existing.Title,
            existing.Description,t.Categories,requested,preferredGroup,favorites,Recent(history,today,catalog),
            new HashSet<string>(),today);
        if (!requiredIds.All(id=>rebuilt.Items.Any(x=>x.ExerciseId==id && x.IsRequired)))
            throw new InvalidOperationException(AppLocalization.Text("Validation034"));
        return rebuilt;
    }

    public static int MaxRequiredCount(UserPreferences prefs)
    {
        // UI ceiling only: actual duration/compatibility checks are stricter.
        var minPhaseCount=prefs.WorkoutMinutes>=10?2:1;
        var reserve=minPhaseCount*2*40+(minPhaseCount*2+1)*Math.Clamp(prefs.TransitionSeconds,5,10);
        return Math.Clamp((prefs.WorkoutMinutes*60-reserve)/50,1,12);
    }

    private static Workout Compose(ExerciseCatalog catalog,UserPreferences prefs,List<Exercise> available,
        int slot,string theme,string title,string description,string[] categories,
        IReadOnlyCollection<Exercise> required,string preferredGroup,IReadOnlyCollection<string> favorites,
        HashSet<string> recent,HashSet<string> usedToday,DateOnly today,IReadOnlyList<string>? focus=null)
    {
        var target=Math.Max(5,prefs.WorkoutMinutes)*60;
        var gap=Math.Clamp(prefs.TransitionSeconds,5,10);
        var minimumEdge=prefs.WorkoutMinutes>=10?2:1;
        if(required.Count>MaxRequiredCount(prefs))
            throw new InvalidOperationException(AppLocalization.Format("Validation117", MaxRequiredCount(prefs)));
        var rng=new Random(HashString($"{today.DayNumber}/{prefs.UserId}/{slot}/{catalog.CatalogVersion}/{preferredGroup}"));
        var pinnedMain=required.Where(x=>x.Phase=="main").ToList();
        var pinnedWarm=required.Where(x=>x.Phase=="warmup").ToList();
        var pinnedCool=required.Where(x=>x.Phase=="cooldown").ToList();
        var mains=pinnedMain.ToList();
        var mainBudget=(int)(target*.54);
        var candidates=available.Where(x=>x.Phase=="main" && !required.Any(r=>r.Id==x.Id) &&
            (pinnedMain.Count>0 ? pinnedMain.Any(m=>Anatomy.Supports(m,x)) :
                (pinnedWarm.Count+pinnedCool.Count>0 ? required.Any(r=>Anatomy.Supports(r,x)) :
                    (focus is not null ? WorkoutFocus.Includes(x,focus) : Anatomy.InGroup(x,preferredGroup)))) &&
            available.Any(w=>w.Phase=="warmup" && Anatomy.Supports(w,x)) &&
            available.Any(c=>c.Phase=="cooldown" && Anatomy.Supports(c,x))).ToList();
        // Ensure every selected focus is represented in the main section before filling the budget.
        if(focus is not null)
        {
            foreach(var area in focus)
            {
                if(mains.Any(e=>WorkoutFocus.Matches(e,area))) continue;
                var matching=candidates.Where(e=>WorkoutFocus.Matches(e,area) && mains.All(m=>m.Id!=e.Id)).ToList();
                if(matching.Count==0)
                {
                    if(area==focus[0])throw new InvalidOperationException(AppLocalization.Text("FocusUnavailable"));
                    // Secondary areas may be covered by an appropriate supporting phase.
                    continue;
                }
                mains.Add(Pick(matching,categories,prefs,favorites,recent,usedToday,rng,mains));
            }
        }
        while(mains.Count<12 && (mains.Count==0 || mains.Sum(x=>x.EstimatedSeconds)+gap*Math.Max(0,mains.Count-1)<mainBudget))
        {
            var pool=candidates.Where(x=>mains.All(m=>m.Id!=x.Id)).ToList();
            if(pool.Count==0) break;
            var pick=Pick(pool, categories,prefs,favorites,recent,usedToday,rng,mains);
            mains.Add(pick);
        }
        if(mains.Count==0) throw new InvalidOperationException(AppLocalization.Text("Validation035"));
        for(;;)
        {
            // Scale the supporting phases to the REAL main-section workload. When
            // few exercises are available, don't produce an 8-minute warmup for a
            // 2-minute main section merely to approach the nominal duration.
            var effectiveEdgeBudget=Math.Min(target*.23,
                Math.Max(minimumEdge*55,mains.Sum(x=>x.EstimatedSeconds)*.23/.54));
            var warm=SelectEdge("warmup", available, pinnedWarm, mains, effectiveEdgeBudget, minimumEdge,
                prefs,favorites,recent,usedToday,rng,focus);
            var cool=SelectEdge("cooldown", available, pinnedCool, mains, effectiveEdgeBudget, minimumEdge,
                prefs,favorites,recent,usedToday,rng,focus);
            if(warm!=null && cool!=null)
            {
                // Directional intervals are already included in each exercise's duration.
                var all=warm.Concat(mains).Concat(cool).ToList();
                var estimated=all.Sum(e=>e.EstimatedSeconds)+gap*Math.Max(0,all.Count-1);
                var tolerance=Math.Max(40,(int)(target*.10));
                if(estimated<=target+tolerance && (focus is null ||
                    (mains.Any(e=>WorkoutFocus.Matches(e,focus[0])) && focus.All(area=>all.Any(e=>WorkoutFocus.Matches(e,area))))))
                {
                    var workout=new Workout {Slot=slot,Theme=theme,Title=title,Description=description,TargetMinutes=prefs.WorkoutMinutes,
                        MaximumDifficulty=prefs.MaximumDifficulty, TransitionSeconds=gap,
                        AvailableEquipmentAtGeneration=prefs.AvailableEquipment.ToList()};
                    all=WorkoutOrdering.Optimize(all);
                    for(var i=0;i<all.Count;i++)
                    {
                        var e=all[i];
                        workout.Items.Add(new WorkoutItem
                        {
                            ExerciseId=e.Id,Revision=e.Revision,Name=e.Name,Category=e.Category,Phase=e.Phase,
                            IsRequired=required.Any(r=>r.Id==e.Id),Measure=e.Measure,TargetSeconds=e.TargetSeconds,
                            TimeTargets=TimedTargets.Clone(e.TimeTargets),
                            RepTargets=e.RepTargets.Select(r=>new RepTarget {Code=r.Code,Label=r.Label,Count=r.Count}).ToList(),
                            EstimatedSeconds=e.EstimatedSeconds, TransitionAfterSeconds=i==all.Count-1?0:gap
                        });
                    }
                    WorkoutCoherence.Require(catalog,workout.Items);
                    if(estimated<target*.83)
                        workout.PlanningNote="Rövidebb, összeillő program: a beállított időhöz kevés megfelelő gyakorlat érhető el.";
                    return workout;
                }
            }
            // Never remove explicitly requested tasks. Shorten the optional main section;
            // if that's not enough, report incompatible or overlong pins to the user.
            var removable=mains.FindLastIndex(e=>!required.Any(r=>r.Id==e.Id) &&
                (focus is null || !WorkoutFocus.Matches(e,focus[0]) ||
                    mains.Any(other=>other.Id!=e.Id && WorkoutFocus.Matches(other,focus[0]))));
            if(removable<0)
                throw new InvalidOperationException(AppLocalization.Text("Validation036"));
            mains.RemoveAt(removable);
            if(mains.Count==0)
                throw new InvalidOperationException(AppLocalization.Text("Validation037"));
        }
    }

    private static List<Exercise>? SelectEdge(string phase,List<Exercise> available,List<Exercise> pinned,
        List<Exercise> mains,double budget,int minimum,UserPreferences prefs,IReadOnlyCollection<string> favorites,
        HashSet<string> recent,HashSet<string> used,Random rng,IReadOnlyList<string>? focus=null)
    {
        var selection=pinned.ToList();
        var maxEdgeSeconds=Math.Max(minimum*75,(int)Math.Ceiling(budget*1.35));
        if(selection.Sum(x=>x.EstimatedSeconds)>maxEdgeSeconds)return null;
        var candidates=available.Where(e=>e.Phase==phase && mains.Any(m=>Anatomy.Supports(e,m))).ToList();
        // Pinned warmups or cooldowns that do not relate to the main section are not accepted.
        if(selection.Any(e=>!mains.Any(m=>Anatomy.Supports(e,m)))) return null;
        var safe=0;
        while(safe++<20)
        {
            var uncovered=mains.Where(m=>!Anatomy.Supports(selection,m)).ToList();
            var enough=selection.Count>=minimum && uncovered.Count==0;
            if(enough && selection.Sum(x=>x.EstimatedSeconds)>=budget-25) break;
            var usedSeconds=selection.Sum(x=>x.EstimatedSeconds);
            var pool=candidates.Where(e=>selection.All(s=>s.Id!=e.Id) &&
                usedSeconds+e.EstimatedSeconds<=maxEdgeSeconds &&
                (!enough || usedSeconds+e.EstimatedSeconds<=budget+30) &&
                (uncovered.Count==0 || uncovered.Any(m=>Anatomy.Supports(e,m)))).ToList();
            if(pool.Count==0)
            {
                if(enough) break;
                return null;
            }
            var pick=pool.OrderByDescending(e=>uncovered.Sum(m=>Anatomy.CoverageGain(selection,e,m))*100 +
                mains.Sum(m=>Anatomy.ExactOverlap(e,m))*10 +
                (focus?.Count(a=>WorkoutFocus.Matches(e,a) &&
                    !mains.Any(m=>WorkoutFocus.Matches(m,a)) &&
                    !selection.Any(s=>WorkoutFocus.Matches(s,a)))??0)*30 +
                prefs.FocusRegions.Count(r=>RegionTaxonomy.Matches(e,r))*2 +
                (favorites.Contains(e.Id)?3:0) - (recent.Contains(e.Id)?6:0) -
                (used.Contains(e.Id)?10:0) +rng.NextDouble()).First();
            // Don't add unrelated minutes. If critical body coverage cannot fit the
            // phase quota, the caller must drop optional main exercises instead.
            if(selection.Sum(x=>x.EstimatedSeconds)+pick.EstimatedSeconds>maxEdgeSeconds)
            {
                if(enough) break;
                return null;
            }
            if(enough && selection.Sum(x=>x.EstimatedSeconds)+pick.EstimatedSeconds>budget+30) break;
            selection.Add(pick);
            if(selection.Count>=8) break;
        }
        return mains.All(m=>Anatomy.Supports(selection,m)) && selection.Count>=minimum ? selection : null;
    }

    /// <summary>Offer only complete focus combinations that the same deterministic
    /// composer can actually build for this slot, including existing required tasks.
    /// No state changes and no acceptance of short fallback plans here.</summary>
    public IReadOnlyList<string[]> AvailableFocuses(ExerciseCatalog catalog,UserPreferences prefs,Workout existing,
        IReadOnlyCollection<string> favorites,IReadOnlyCollection<CompletionRecord> history,DateOnly today)
    {
        if(existing.Kind!="standard" || existing.Status!="planned" || existing.Items.Any(i=>i.Status!="pending"))return [];
        var eligible=Eligible(catalog,prefs);
        var requiredIds=existing.Items.Where(i=>i.IsRequired).Select(i=>i.ExerciseId).ToHashSet();
        var required=eligible.Where(e=>requiredIds.Contains(e.Id)).ToList();
        if(required.Count!=requiredIds.Count)return [];
        var recent=Recent(history,today,catalog);
        var target=WorkoutFocus.MinutesForSlot(existing.Slot)*60;
        var available=new List<string[]>();
        foreach(var primary in WorkoutFocus.Areas.Where(a=>eligible.Any(e=>e.Phase=="main" && WorkoutFocus.Matches(e,a))))
        {
            var related=WorkoutFocus.Related(primary).Where(a=>eligible.Any(e=>WorkoutFocus.Matches(e,a)));
            foreach(var focus in FocusCombinations(primary,related))
            {
                var scoped=WorkoutFocus.Filter(eligible,focus);
                // Cheap necessary conditions: distinct eligible phases and maximum
                // conceivable duration, before the actual composer is attempted.
                if(scoped.Count(e=>e.Phase=="warmup")<2 ||
                   scoped.Count(e=>e.Phase=="cooldown")<2 ||
                   scoped.Sum(e=>(long)e.EstimatedSeconds+7)*100<target*83L ||
                   required.Any(e=>!scoped.Contains(e)))continue;
                try
                {
                    var candidate=ComposeFocus(catalog,prefs,eligible,existing.Slot,focus,required,favorites,recent,[],today);
                    if(MeetsTarget(candidate))available.Add(focus);
                }
                catch(InvalidOperationException) { }
            }
        }
        return available;
    }

    private static List<Exercise> Eligible(ExerciseCatalog catalog,UserPreferences prefs) =>
        catalog.Exercises.Where(e=>e.ReviewStatus!="withdrawn" &&
            !ExerciseConsolidation.IsExcluded(e,prefs.ExcludedExercises) && e.Equipment.All(prefs.AvailableEquipment.Contains))
            .ToList();
    private static HashSet<string> Recent(IReadOnlyCollection<CompletionRecord> history,DateOnly today,ExerciseCatalog catalog) =>
        ExerciseConsolidation.ProjectIds(catalog,history.Where(x=>DateOnly.TryParse(x.LocalDate,out var d) && d>=today.AddDays(-5))
            .Select(x=>x.ExerciseId));
    private static double GroupQuality(List<Exercise> eligible,string group,UserPreferences prefs,string[] cats)
    {
        var main=eligible.Where(m=>m.Phase=="main" && Anatomy.InGroup(m,group) &&
            eligible.Any(w=>w.Phase=="warmup" && Anatomy.Supports(w,m)) &&
            eligible.Any(c=>c.Phase=="cooldown" && Anatomy.Supports(c,m))).ToList();
        var preference=prefs.FocusRegions.Count(r=>Anatomy.InGroup(new Exercise {Regions=[r]},group));
        return Math.Min(10,main.Count)*2 + preference*4 + main.Count(m=>cats.Contains(m.Category))*1.5;
    }
    private static Exercise Pick(List<Exercise> pool,string[] cats,UserPreferences prefs,
        IReadOnlyCollection<string> fav,HashSet<string> recent,HashSet<string> used,Random rng,List<Exercise> chosen) =>
        pool.OrderByDescending(e=>
            (cats.Contains(e.Category)?5:0) +
            prefs.FocusRegions.Count(r=>RegionTaxonomy.Matches(e,r))*3 +
            (prefs.PreferredCategories.Contains(e.Category)?2:0) +
            (fav.Contains(e.Id)?4:0) - (recent.Contains(e.Id)?7:0) - (used.Contains(e.Id)?10:0) +
            chosen.Count(c=>Anatomy.Supports(c,e))*2 + rng.NextDouble()*3).First();
    private static int HashString(string s)
    {
        unchecked {uint h=2166136261;foreach(var c in s){h^=c;h*=16777619;}return (int)(h&0x7fffffff);}
    }
}
