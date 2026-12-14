using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Microsoft.Maui.ApplicationModel;
namespace Mozdulj.Maui.Pages;

public sealed class WorkoutPreviewPage : ContentPage
{
    private readonly AppState _state;
    private readonly Workout _workout;
    private readonly string? _recoverySource;
    private readonly VerticalStackLayout _content = UI.Stack();
    private readonly ScrollView _scrollView = new();
    private readonly VerticalStackLayout _footer=new(){Padding=new Thickness(16,6,16,12),Spacing=4};
    private bool _reordering;
    private bool _editing;
    public WorkoutPreviewPage(AppState state, Workout workout,string? recoverySource=null)
    {
        _state = state; _workout = workout; _recoverySource=recoverySource;
        UI.Setup(this, AppLocalization.Text("WorkoutUi125"));
        _scrollView.Content = _content;
        var layout=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Star},
            new RowDefinition{Height=GridLength.Auto}}};
        layout.Add(_scrollView,0,0);
        layout.Add(_footer,0,1);
        Content=layout;
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        Draw();
    }

    private void Draw()
    {
        _content.Children.Clear();
        _footer.Children.Clear();
        _footer.IsVisible=false;
        if(_workout.Status!="planned")_editing=false;
        var focusTitle=WorkoutFocus.Display(_workout);
        _content.Children.Add(UI.Label(_workout.Kind=="recovery"
            ? RecoveryRoutine.DisplayTitle(_workout,_state.Preferences,_state.Data.ApplicationLanguage)
            : string.IsNullOrEmpty(focusTitle)?PresentationText.Known(_workout.Title):focusTitle,25,true));
        if(_workout.Kind=="recovery")
            _content.Children.Add(UI.Label(AppLocalization.Format("RelaxationDuration",RecoveryRoutine.DisplayDuration(_workout.EstimatedSeconds)),20,true,UI.Purple));
        if (_workout.Kind == "recovery")
        {
            // Egyetlen rövid blokk: az instrukció csak itt szerepel, nem három helyen.
            // Mindig az aktuális szöveget használjuk a korábban mentett programoknál is.
            _content.Children.Add(UI.Card(
                UI.Label(AppLocalization.Text("WorkoutUi127"), 17, true),
                UI.Label(PresentationText.Known(RecoveryRoutine.Guidance), 14, color:UI.Muted),
                UI.Label(AppLocalization.Text("WorkoutUi128"), 12, color:UI.Muted),
                UI.Label(AppLocalization.Text("WorkoutUi129"), 13, color:UI.Purple)));
        }
        else
        {
            var equipment=_workout.Items.SelectMany(i=>_state.FindWorkoutExercise(i.ExerciseId)?.Equipment??[])
                .Distinct().Select(PresentationText.Known).ToArray();
            _content.Children.Add(UI.Card(
                UI.Label(AppLocalization.Format("EstimatedMinutes",Math.Ceiling(_workout.EstimatedSeconds/60.0)),26,true,UI.Purple),
                UI.Label(AppLocalization.Format("WorkoutCountOnly",_workout.Items.Count),14,color:UI.Muted),
                UI.Label(AppLocalization.Text("WorkoutUi148")+(equipment.Length==0?AppLocalization.Text("WorkoutUi200"):string.Join(", ",equipment)),14)));
            if(!string.IsNullOrWhiteSpace(_workout.PlanningNote))
                _content.Children.Add(UI.Card(UI.Label(PresentationText.Known(_workout.PlanningNote),13,color:UI.Muted)));
            if(_workout.Status=="planned")
            {
                var edit=UI.Button(AppLocalization.Text(_editing?"DoneEditing":"CustomizeWorkout"),false);
                edit.Clicked+=(_,_)=>{_editing=!_editing;Draw();};
                _content.Children.Add(edit);
                if(_editing)
                {
                    _content.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi133"),13,color:UI.Muted));
                    _content.Children.Add(UI.Label(AppLocalization.Text("PassPreviewHint"),13,color:UI.Muted));
                    var focus=UI.Button(AppLocalization.Text("ChangeWorkoutFocus"),false);
                    focus.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutFocusPage(_state,_workout));
                    _content.Children.Add(focus);
                    var must=UI.Button(AppLocalization.Text("WorkoutUi137"),false);
                    must.Clicked+=async (_,_)=>await Navigation.PushAsync(new WorkoutMandatoryPage(_state,_workout));
                    _content.Children.Add(must);
                }
            }
        }
        string? previousPhase=null;
        if (_workout.Kind != "recovery")
        foreach (var item in _workout.Items)
        {
            var it = item;
            async Task ShowDetailsAsync()
            {
                var exercise = _state.FindWorkoutExercise(it.ExerciseId);
                if (exercise != null) await Navigation.PushAsync(new ExerciseDetailPage(_state, exercise));
                else await DisplayAlertAsync(AppLocalization.Text("WorkoutUi138"), AppLocalization.Text("WorkoutUi139"), AppLocalization.Text("OK"));
            }
            string phase;
            if (_workout.Kind == "recovery") phase = "recovery";
            else try { phase = WorkoutCustomization.ResolvePhase(_state.Catalog, it); }
            catch (InvalidOperationException) { phase = "unknown"; }
            if (phase!=previousPhase)
            {
                _content.Children.Add(UI.Label(phase switch
                {"warmup"=>AppLocalization.Text("WorkoutUi140"),"main"=>AppLocalization.Text("WorkoutUi141"),"cooldown"=>AppLocalization.Text("WorkoutUi142"),"recovery"=>AppLocalization.Text("WorkoutUi143"),_=>AppLocalization.Text("WorkoutUi144")},19,true));
                var block=_workout.Items.Where(x=>x.Phase==phase).ToArray();
                _content.Children.Add(UI.Label(AppLocalization.Format("PhaseSummary",block.Length,
                    UI.FormatSeconds(block.Sum(x=>x.EstimatedSeconds+x.TransitionAfterSeconds))),13,color:UI.Muted));
                previousPhase=phase;
            }
            // Separate tap buttons work reliably inside the Android ScrollView.
            // A left column reorders the workout; the middle opens details;
            // the far-right action still replaces the exercise.
            var canReorder = _editing && _workout.Status == "planned";
            var row = new Grid { ColumnSpacing = 6 };
            if (canReorder)
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(46) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            var textColumn = canReorder ? 1 : 0;
            var actionColumn = textColumn + 1;

            if (canReorder)
            {
                var arrows = new VerticalStackLayout
                {
                    Spacing = 3,
                    HorizontalOptions = LayoutOptions.Start,
                    VerticalOptions = LayoutOptions.Center
                };
                var up = ReorderButton("↑");
                var down = ReorderButton("↓");
                up.IsEnabled = AdjacentItem(it, -1) != null;
                down.IsEnabled = AdjacentItem(it, 1) != null;
                up.Opacity = up.IsEnabled ? 1 : 0.3;
                down.Opacity = down.IsEnabled ? 1 : 0.3;
                SemanticProperties.SetDescription(up, (_state.FindWorkoutExercise(it.ExerciseId)?.DisplayName ?? it.Name) + AppLocalization.Text("WorkoutUi198"));
                SemanticProperties.SetDescription(down, (_state.FindWorkoutExercise(it.ExerciseId)?.DisplayName ?? it.Name) + AppLocalization.Text("WorkoutUi199"));
                up.Clicked += async (_, _) => await MoveOneStepAsync(it, -1);
                down.Clicked += async (_, _) => await MoveOneStepAsync(it, 1);
                arrows.Children.Add(up);
                arrows.Children.Add(down);
                Grid.SetColumn(arrows, 0);
                row.Children.Add(arrows);
            }

            var heading = new VerticalStackLayout { Spacing = 4, VerticalOptions = LayoutOptions.Center };
            heading.Children.Add(UI.Label((_state.FindWorkoutExercise(it.ExerciseId)?.DisplayName ?? it.Name) + (it.IsRequired ? AppLocalization.Text("WorkoutUi145") : ""), 16, true));
            var phaseLabel = phase switch
            {
                "warmup" => AppLocalization.Text("WorkoutUi064"), "main" => AppLocalization.Text("WorkoutUi065"), "cooldown" => AppLocalization.Text("WorkoutUi066"), "recovery" => AppLocalization.Text("WorkoutUi146"), _ => AppLocalization.Text("WorkoutUi147")
            };
            heading.Children.Add(UI.Label($"{PresentationText.Known(it.Category)} · {it.TargetLabel} {(it.Status == "completed" ? "✓" : "")}", 13, color:UI.Muted));
            var exerciseDefinition = _state.FindWorkoutExercise(it.ExerciseId);
            if(ExerciseDemand.IsDemanding(exerciseDefinition))
                heading.Children.Add(UI.Label("◆ "+ExerciseDemand.Label(exerciseDefinition),13,true,color:UI.Purple));
            if (exerciseDefinition?.Equipment.Count > 0)
                heading.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi148") + exerciseDefinition.EquipmentLabel, 13, true, color:UI.Purple));
            var tap = new TapGestureRecognizer();
            tap.Tapped += async (_, _) => await ShowDetailsAsync();
            heading.GestureRecognizers.Add(tap);
            Grid.SetColumn(heading, textColumn);
            row.Children.Add(heading);

            if(!canReorder)
            {
                var detail=UI.SubtleAction("›");
                detail.MinimumHeightRequest=44;
                SemanticProperties.SetDescription(detail,AppLocalization.Text("HomeViewExercises")+" · "+(_state.FindWorkoutExercise(it.ExerciseId)?.DisplayName??it.Name));
                detail.Clicked+=async (_,_)=>await ShowDetailsAsync();
                row.Add(detail,actionColumn,0);
            }
            if (canReorder && it.Status == "pending" && !it.IsRequired && phase != "unknown")
            {
                var replace = UI.SubtleAction("⇄ " + AppLocalization.Text("WorkoutSwapAction"));
                replace.VerticalOptions = LayoutOptions.Center;
                replace.Clicked += async (_, _) =>
                    await Navigation.PushAsync(new WorkoutReplacementPage(_state, _workout, it));
                Grid.SetColumn(replace, actionColumn);
                row.Children.Add(replace);
            }
            _content.Children.Add(UI.Card(row));
        }
        if (_workout.Status is "completed" or "partial" or "cancelled")
        {
            _content.Children.Add(UI.Card(UI.Label(AppLocalization.Format("WorkoutUi253", _workout.CompletedCount, _workout.Items.Count), 15, true)));
        }
        else
        {
            var start=UI.Button(_workout.Kind=="recovery" ? AppLocalization.Text("WorkoutUi149") :
                _workout.Status=="in_progress" ? AppLocalization.Text("WorkoutUi150") : AppLocalization.Text("WorkoutUi151"));
            start.Clicked+=async (_,_) =>
            {
                if(!start.IsEnabled)return;
                start.IsEnabled=false;
                try{await WorkoutStartFlow.StartAsync(this,_state,_workout,_recoverySource);}
                finally{start.IsEnabled=true;}
            };
            _footer.IsVisible=true;
            _footer.Children.Add(start);
        }
    }

    // Tiny but comfortable, always visible tap targets next to the list items.
    private static Button ReorderButton(string label) => new()
    {
        Text = label,
        FontSize = 19,
        FontAttributes = FontAttributes.Bold,
        TextColor = UI.Purple,
        BackgroundColor = UI.Lavender,
        WidthRequest = 44,
        MinimumHeightRequest = 44,
        CornerRadius = 9,
        Padding = new Thickness(0),
        HorizontalOptions = LayoutOptions.Start
    };

    private WorkoutItem? AdjacentItem(WorkoutItem item, int direction)
    {
        if (_workout.Status != "planned" || direction == 0) return null;
        var index = _workout.Items.IndexOf(item) + Math.Sign(direction);
        if (index < 0 || index >= _workout.Items.Count) return null;
        var neighbor = _workout.Items[index];
        return neighbor.Phase == item.Phase ? neighbor : null;
    }

    private async Task MoveOneStepAsync(WorkoutItem item, int direction)
    {
        if (_reordering || _workout.Status != "planned") return;
        var adjacent = AdjacentItem(item, direction);
        if (adjacent == null) return;

        _reordering = true;
        var previousScroll = _scrollView.ScrollY;
        try
        {
            if (direction < 0)
                await _state.MoveWorkoutItemAsync(_workout, item.Id, adjacent.Id);
            else
                // Move the following unit before this one: equivalent to moving
                // this exercise down by one step.
                await _state.MoveWorkoutItemAsync(_workout, adjacent.Id, item.Id);

            Draw();
            await _scrollView.ScrollToAsync(0, previousScroll, false);
        }
        catch (Exception ex)
        {
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi154"), ex.Message, AppLocalization.Text("OK"));
        }
        finally
        {
            _reordering = false;
        }
    }

}
