using Mozdulj.Core;
using Mozdulj.Maui.Services;
namespace Mozdulj.Maui.Pages;

public sealed class ExerciseDetailPage : ContentPage
{
    private readonly AppState _state;
    private readonly Exercise _exercise;
    private readonly VerticalStackLayout _content=UI.Stack();
    private readonly bool _fromCatalog;
    public ExerciseDetailPage(AppState state, Exercise exercise, bool fromCatalog=false)
    {
        _state=state;_exercise=exercise;_fromCatalog=fromCatalog;
        UI.Setup(this,AppLocalization.Text("WorkoutUi042"));
        Content=new ScrollView { Content=_content };
    }
    protected override void OnAppearing(){base.OnAppearing();Draw();}
    private void Draw()
    {
        _content.Children.Clear();
        var e=_state.FindExercise(_exercise.Id) ?? _exercise;
        var localized = e.DisplayText;
        var isCustom = _state.CustomExercises.Any(x => x.Exercise.Id == e.Id);
        var heading=new Grid{ColumnSpacing=6,ColumnDefinitions={
            new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Auto}}};
        heading.Add(UI.Label(e.DisplayName,24,true),0,0);
        var favorite=UI.Button(_state.IsFavorite(e.Id)?"♥":"♡",false);
        favorite.FontSize=22;favorite.Padding=new Thickness(10,6);favorite.MinimumWidthRequest=48;
        SemanticProperties.SetDescription(favorite,AppLocalization.Text(_state.IsFavorite(e.Id)?"WorkoutUi053":"WorkoutUi054"));
        favorite.Clicked+=async (_,_)=>{
            if(!favorite.IsEnabled)return;
            favorite.IsEnabled=false;
            try{await _state.ToggleFavoriteAsync(e.Id);Draw();}
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
            finally{favorite.IsEnabled=true;}
        };
        heading.Add(favorite,1,0);_content.Children.Add(heading);
        if(isCustom) _content.Children.Add(UI.Label(AppLocalization.Text("OwnExerciseUnreviewed"),13,true,color:UI.Muted));
        _content.Children.Add(UI.Label($"{PresentationText.Known(e.Category)} · {e.TargetLabel}",14,color:UI.Muted));
        _content.Children.Add(UI.Label(e.RegionAreaLabel+" · "+
            (e.Equipment.Count==0?AppLocalization.Text("HomeNoEquipment"):e.EquipmentLabel),14,color:UI.Muted));
        if(_fromCatalog && _state.LibraryItems.Any(x=>x.Exercise.Id==e.Id && x.Status==LibraryStatuses.Disabled))
            _content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("ExerciseDisabledHint"),13,true,UI.Muted)));
        // Editing is deliberately absent from workout previews and workout playback.
        if (_fromCatalog && isCustom)
        {
            var edit = UI.Button(AppLocalization.Text("WorkoutUi043"), false);
            edit.Clicked += async (_,_) =>
            {
                await Navigation.PushModalAsync(new NavigationPage(new ExerciseEditorPage(_state,e))
                    {BarBackgroundColor=UI.Background,BarTextColor=UI.Ink});
            };
            _content.Children.Add(edit);
        }
        if(e.Pose.Rig3D is not null)
        {
            var open3d = UI.Button(AppLocalization.Text("WorkoutUi044"), false);
            open3d.Clicked += async (_, _) =>
            {
                // Only library navigation supplies an edit action. Workout previews
                // and workout playback keep the viewer strictly read-only.
                Func<Task>? edit3d = null;
                Func<MotionPose>? refreshedPose = null;
                if (_fromCatalog && isCustom)
                {
                    edit3d = async () =>
                    {
                        // Enter the 3D editor directly from the viewer. The
                        // navigation stack remains: detail -> viewer -> editor.
                        // Save or Cancel then pops back to the viewer.
                        var current = _state.FindExercise(e.Id) ?? e;
                        Func<MotionPose, Task> savePose = pose =>
                            _state.SaveExercisePoseAsync(e.Id, pose);
                        await Navigation.PushAsync(new Rig3DEditorPage(
                            current.Pose, savePose, current.Name,draftKey:"direct:"+e.Id));
                    };
                    refreshedPose = () => (_state.FindExercise(e.Id) ?? e).Pose;
                }
                await Navigation.PushAsync(new Rig3DViewerPage(e.Pose, e.Name, edit3d, refreshedPose, isCustom));
            };
            _content.Children.Add(open3d);
        }
        else
            _content.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi045"),13,color:UI.Muted));
        if(ExerciseDemand.IsDemanding(e.Id))
            _content.Children.Add(UI.Label("◆ "+ExerciseDemand.Label(e.Id),14,true,color:UI.Purple));
        _content.Children.Add(UI.Label(localized.Summary,16));
        _content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("WorkoutUi048"),17,true),
            UI.Label(localized.StartingPosition,15)));
        // Safety remains visible even when the optional detail panels are closed.
        _content.Children.Add(UI.Card(UI.Label(AppLocalization.Text("WorkoutUi051"),17,true),
            UI.Label(localized.SafetyNote,14),UI.Label(AppLocalization.Text("WorkoutUi052"),12,color:UI.Muted)));
        void AddDetails(string label,IEnumerable<string> lines)
        {
            var content=new VerticalStackLayout{Spacing=8,IsVisible=false};
            foreach(var line in lines.Where(x=>!string.IsNullOrWhiteSpace(x)))content.Children.Add(UI.Label(line,14));
            if(content.Children.Count==0)return;
            var toggle=UI.Button(label+"  ▾",false);
            toggle.Clicked+=(_,_)=>{content.IsVisible=!content.IsVisible;toggle.Text=label+(content.IsVisible?"  ▴":"  ▾");};
            _content.Children.Add(UI.Card(toggle,content));
        }
        var steps=ExerciseText.DeduplicateStartingPosition(localized.StartingPosition,localized.Steps);
        AddDetails(AppLocalization.Text("WorkoutUi049"),steps.Select((step,index)=>$"{index+1}. {step}"));
        AddDetails(AppLocalization.Text("WorkoutUi050"),localized.CommonMistakes.Select(x=>"• "+x));
        AddDetails(AppLocalization.Text("ExerciseAnatomyDetails"),new[]{e.RegionAreaLabel,e.RegionLabel});

    }
}
