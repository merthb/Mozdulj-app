namespace Mozdulj.Core;

/// <summary>Localized player labels, independent of MAUI controls.</summary>
public sealed record WorkoutPlaybackLabels(
    string Headline,string Meta,string Guidance,string PhaseSummary,string ProgressDescription,string EquipmentCue);

public sealed record WorkoutPlaybackInstructions(
    string Title,string ShortInstruction,string SafetyInstruction,string Description);

public static class WorkoutPlaybackText
{
    /// <summary>The definition belongs to the displayed (upcoming during transitions) item.</summary>
    public static WorkoutPlaybackLabels Create(Workout workout,WorkoutPlaybackPresentation presentation,Exercise? definition)
    {
        var item=workout.Items[presentation.CurrentIndex];
        var upcoming=workout.Items[presentation.DisplayIndex];
        var recovery=workout.Kind==WorkoutKinds.Recovery;
        var preparing=presentation.IsPreparation;
        var transition=presentation.IsTransition;
        var name=definition?.DisplayName??upcoming.Name;
        var meta=recovery?AppLocalization.Text("WorkoutUi175")
            : preparing?AppLocalization.Text("WorkoutUi176")
            : transition?AppLocalization.Format("WorkoutUi254",presentation.DisplayIndex+1,workout.Items.Count)
            : $"{presentation.CurrentIndex+1}/{workout.Items.Count} · {PresentationText.Known(item.Category)}";
        var headline=recovery?AppLocalization.Text("WorkoutUi177")
            : preparing?AppLocalization.Text("WorkoutUi178")+name
            : transition?AppLocalization.Text("WorkoutUi179")+name:name;
        if(!transition && !preparing && item.Measure=="time" && item.TimeTargets is {Count:>0} segments)
        {
            var index=TimedTargets.Index(item);
            var current=segments[index];
            meta+=" · "+AppLocalization.Format("TimeSegment",index+1,segments.Count);
            if(current.Code!="all")headline+="\n"+TimedTargets.Direction(current.Code);
            if(index+1<segments.Count)
                meta+="\n"+AppLocalization.Format("TimeNext",TimedTargets.Direction(segments[index+1].Code),segments[index+1].Seconds);
        }
        var guidance=recovery?AppLocalization.Text("RelaxationCalmPrompt"):item.Instruction;
        var phaseName=upcoming.Phase switch
        {
            "warmup"=>AppLocalization.Text("WorkoutUi140"),
            "main"=>AppLocalization.Text("WorkoutUi141"),
            "cooldown"=>AppLocalization.Text("WorkoutUi142"),
            _=>""
        };
        var progress=AppLocalization.Format("WorkoutProgressCount",presentation.ResolvedCount,workout.Items.Count);
        if(!recovery && ExerciseDemand.IsDemanding(definition))meta+="\n◆ "+ExerciseDemand.Label(definition);
        var equipment=!recovery && definition?.Equipment.Count>0
            ? AppLocalization.Text("WorkoutUi180")+definition.EquipmentLabel:"";
        return new(headline,meta,guidance,phaseName+" · "+progress,progress,equipment);
    }

    /// <summary>Preserves the authored instructions, removing only a duplicated first starting-position step.</summary>
    public static WorkoutPlaybackInstructions Instructions(WorkoutItem item,Exercise? definition,bool preview)
    {
        var title=preview?AppLocalization.Text("WorkoutUi181")
            :(AppLocalization.IsEnglish?"Exercise instructions":"Gyakorlat leírása");
        if(definition is null)return new(title,item.Instruction,"",item.Instruction);
        var text=definition.DisplayText;
        var shortInstruction=preview?text.StartingPosition:text.Summary;
        var safety=string.IsNullOrWhiteSpace(text.SafetyNote)?"":AppLocalization.Text("PlayerSafetyCue")+text.SafetyNote;
        var steps=ExerciseText.DeduplicateStartingPosition(text.StartingPosition,text.Steps);
        var description=(string.IsNullOrWhiteSpace(text.StartingPosition)?"":AppLocalization.Text("WorkoutUi182")+text.StartingPosition+"\n\n")
            +string.Join("\n",steps.Select((step,i)=>$"{i+1}. {step}"));
        return new(title,shortInstruction,safety,string.IsNullOrWhiteSpace(description)?item.Instruction:description);
    }
}
