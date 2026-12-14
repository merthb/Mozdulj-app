using Mozdulj.Core;

internal static class DailyWorkoutRegression
{
    public static void Run(ExerciseCatalog catalog)
    {
        var generator=new PlanGenerator();
        var swaps=new WorkoutCustomization();
        var today=new DateOnly(2026,12,14);
        var allEquipment=catalog.Exercises.SelectMany(e=>e.Equipment).Distinct().OrderBy(x=>x).ToList();
        var definitions=catalog.Exercises.ToDictionary(e=>e.Id);
        var rng=new Random(28122026);
        var completed=new List<CompletionRecord>();
        var compared=0;
        var noEligible=new UserPreferences{ExcludedExercises=catalog.Exercises.Select(e=>e.Id).ToList(),
            AvailableEquipment=allEquipment.ToList()};
        bool unavailable=false;
        try { generator.Generate(catalog,noEligible,[],[],today); }
        catch(WorkoutUnavailableException){unavailable=true;}
        Require(unavailable,"Fully disabled library reports expected unavailability instead of invalid sessions.");
        var limited=new ExerciseCatalog{CatalogVersion=catalog.CatalogVersion,
            Exercises=catalog.Exercises.Where(e=>e.Phase!="cooldown").ToList()};
        unavailable=false;
        try { generator.Generate(limited,new UserPreferences{AvailableEquipment=allEquipment.ToList()},[],[],today); }
        catch(WorkoutUnavailableException){unavailable=true;}
        Require(unavailable,"No cooldown candidates: generation fails explicitly.");
        Require(RecoveryRoutine.IsValid(RecoveryRoutine.Create(today,true)),
            "Recovery remains valid independently of catalog availability.");
        var stand=new Exercise{Id="stand",Phase="warmup",StartingPosition="Állj egyenesen."};
        var floor=new Exercise{Id="floor",Phase="warmup",StartingPosition="Feküdj hanyatt."};
        var stand2=new Exercise{Id="stand2",Phase="warmup",StartingPosition="Állj terpeszben."};
        var main=new Exercise{Id="main",Phase="main",StartingPosition="Feküdj hanyatt."};
        var originalOrder=new[]{stand,floor,stand2,main};
        var optimized=WorkoutOrdering.Optimize(originalOrder);
        Require(WorkoutOrdering.Cost(optimized)<WorkoutOrdering.Cost(originalOrder),"Avoidable position changes are reduced.");
        Require(optimized.Select(e=>e.Phase).SequenceEqual(originalOrder.Select(e=>e.Phase)) &&
            optimized.Select(e=>e.Id).ToHashSet().SetEquals(originalOrder.Select(e=>e.Id)),
            "Ordering preserves phases and exercise identities.");
        Require(WorkoutOrdering.Optimize(originalOrder).Select(e=>e.Id).SequenceEqual(optimized.Select(e=>e.Id)),
            "Ordering is deterministic.");
        Require(!RecoveryRoutine.CanPause(RecoveryRoutine.Create(today)) &&
                !RecoveryRoutine.CanPause(RecoveryRoutine.Create(today,true)) &&
                RecoveryRoutine.CanPause(new Workout()),"Recovery never pauses, standard workout can pause.");
        for(var scenario=0;scenario<12;scenario++)
        {
            var day=today.AddDays(scenario);
            var prefs=new UserPreferences
            {
                UserId="daily-regression",
                WorkoutMinutes=WorkoutFocus.Durations[scenario%3],
                MaximumDifficulty=1+scenario%3,
                AvailableEquipment=scenario==0?[]:scenario==1?allEquipment.ToList():
                    allEquipment.Where(_=>rng.Next(3)!=0).ToList(),
                FocusRegions=scenario%2==0?["neck","shoulder"]:["back","pelvis_hip","lower_back"],
                PreferredCategories=scenario%2==0?["mobilizálás","nyújtás"]:["erősítés","egyensúly"],
                ExcludedExercises=scenario<2?[]:catalog.Exercises.Where(_=>rng.Next(40)==0).Select(e=>e.Id).ToList()
            };
            var plan=generator.Generate(catalog,prefs,[],completed,day);
            Require(plan.Workouts.Select(w=>w.TargetMinutes).SequenceEqual(WorkoutFocus.Durations),
                "All three fixed targets are available independently of the preference.");
            var primary=PlanGenerator.AvailablePrimaryAreas(catalog,prefs);
            Require(primary.All(WorkoutFocus.Areas.Contains),"Only known focus areas are offered.");
            Require(PlanGenerator.AvailableRelatedAreas(catalog,prefs,"neck").All(WorkoutFocus.Related("neck").Contains),
                "Related areas remain adjacent.");
            foreach(var w in plan.Workouts)
            {
                Require(w.FocusAreaIds is { Count: >0 } focus && WorkoutFocus.Valid(focus) &&
                    WorkoutFocus.CoversFocus(catalog,w.Items,focus),"Selected anatomical focus is actually covered.");
                Require(WorkoutCoherence.IsReadyToStart(catalog,w),"Warmup, main and cooldown are coherent.");
                Require(w.Items.Select(i=>i.ExerciseId).Distinct().Count()==w.Items.Count,"No duplicate exercises.");
                var order=w.Items.Select(i=>definitions[i.ExerciseId]).ToList();
                var optimizedAgain=WorkoutOrdering.Optimize(order);
                Require(WorkoutOrdering.Cost(optimizedAgain)<=WorkoutOrdering.Cost(order) &&
                    optimizedAgain.Select(e=>e.Phase).SequenceEqual(order.Select(e=>e.Phase)),
                    "Ordering never increases transition cost or crosses blocks.");
                Require(w.EstimatedSeconds<=w.TargetMinutes*60+Math.Max(40,w.TargetMinutes*6),"Duration tolerance.");
                Require(w.Items.All(i=>definitions[i.ExerciseId].Equipment.All(prefs.AvailableEquipment.Contains) &&
                    !ExerciseConsolidation.IsExcluded(definitions[i.ExerciseId],prefs.ExcludedExercises)),
                    "No excluded exercise or unavailable equipment.");
                Require(w.Items.SkipLast(1).All(i=>i.TransitionAfterSeconds==7) &&
                    w.Items.Last().TransitionAfterSeconds==0,"Fixed transitions and no trailing gap.");
                foreach(var item in w.Items)
                {
                    var original=definitions[item.ExerciseId];
                    var options=swaps.Alternatives(catalog,prefs,w,item,[]);
                    Require(options.All(e=>e.Phase==item.Phase &&
                        e.Equipment.All(prefs.AvailableEquipment.Contains) &&
                        !ExerciseConsolidation.IsExcluded(e,prefs.ExcludedExercises) &&
                        RegionTaxonomy.AreaIds(e.Regions).ToHashSet().SetEquals(RegionTaxonomy.AreaIds(original.Regions))),
                        "Every replacement satisfies phase, area, equipment and exclusions.");
                    if(ExerciseDemand.IsDemanding(original.Id))
                        Require(options.Select(e=>ExerciseDemand.IsDemanding(e.Id)?1:0)
                            .SequenceEqual(options.Select(e=>ExerciseDemand.IsDemanding(e.Id)?1:0).Order()),
                            "Less demanding replacements are shown first.");
                    compared+=options.Count;
                }
            }
            if(scenario==1)
            {
                var old=plan.Workouts[0];
                var before=old.Items.Select(i=>i.ExerciseId).ToArray();
                var changed=generator.RecomposeWithFocus(catalog,prefs,old,["neck","fej","shoulder"],[],completed,day);
                Require(changed.FocusAreaIds!.SequenceEqual(new[]{"neck","fej","shoulder"}) &&
                    WorkoutCoherence.IsReadyToStart(catalog,changed) &&
                    old.Items.Select(i=>i.ExerciseId).SequenceEqual(before),"Explicit neck/head/shoulder focus and non-destructive recomposition.");
                old.Status="in_progress";
                bool rejected=false;
                try { generator.RecomposeWithFocus(catalog,prefs,old,["neck"],[],completed,day); }
                catch(InvalidOperationException){rejected=true;}
                Require(rejected,"Started workouts cannot change focus.");
            }
            completed.AddRange(plan.Workouts[0].Items.Select(i=>new CompletionRecord
            {ExerciseId=i.ExerciseId,LocalDate=day.ToString("yyyy-MM-dd")}));
        }
        Console.WriteLine($"PASS daily workout invariants: 12 profiles/days, 36 generated sessions, {compared} valid replacement candidates.");
    }

    private static void Require(bool condition,string message)
    {
        if(!condition)throw new InvalidOperationException("DAILY WORKOUT TEST FAIL: "+message);
    }
}
