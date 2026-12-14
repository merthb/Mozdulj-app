using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

public sealed class WorkoutFocusPage : ContentPage
{
    private readonly AppState _state;
    private readonly Workout _workout;
    private readonly VerticalStackLayout _related=new(){Spacing=6};
    private readonly List<string> _selected=[];
    private readonly Picker _primary=new();
    private readonly IReadOnlyList<string> _primaryAreas;
    private readonly Button _save=UI.Button(AppLocalization.Text("ApplyWorkoutFocus"));
    public WorkoutFocusPage(AppState state,Workout workout)
    {
        _state=state;_workout=workout;
        UI.Setup(this,AppLocalization.Text("ChangeWorkoutFocus"));
        var body=UI.Stack();
        body.Children.Add(UI.Label(AppLocalization.Text("ChoosePrimaryFocus"),20,true));
        _primaryAreas=state.AvailablePrimaryFocusAreas(workout);
        foreach(var area in _primaryAreas) _primary.Items.Add(WorkoutFocus.Label(area));
        var initial=workout.FocusAreaIds?.FirstOrDefault();
        _primary.SelectedIndex=_primaryAreas.Count==0 ? -1 : Math.Max(0,_primaryAreas.ToList().IndexOf(initial??""));
        if(_primaryAreas.Count==0)body.Children.Add(UI.Label(AppLocalization.Text("FocusUnavailable"),14,color:UI.Muted));
        body.Children.Add(_primary);
        body.Children.Add(UI.Label(AppLocalization.Text("RelatedFocus"),18,true));
        body.Children.Add(UI.Label(AppLocalization.Text("RelatedFocusHint"),13,color:UI.Muted));
        body.Children.Add(_related);
        body.Children.Add(_save);
        _primary.SelectedIndexChanged+=(_,_)=>DrawRelated(false);
        DrawRelated(true);
        _save.Clicked+=async (_,_)=>await SaveAsync();
        Content=new ScrollView{Content=body};
    }
    private void DrawRelated(bool initial)
    {
        _related.Children.Clear();_selected.Clear();
        _save.IsEnabled=_primary.SelectedIndex>=0;
        if(_primary.SelectedIndex<0)return;
        var main=_primaryAreas[_primary.SelectedIndex];
        _selected.Add(main);
        var related=_state.AvailableRelatedFocusAreas(_workout,main);
        if(related.Count==0)_related.Children.Add(UI.Label(AppLocalization.Text("NoRelatedFocus"),13,color:UI.Muted));
        foreach(var area in related)
        {
            var id=area;
            var check=new CheckBox{IsChecked=initial && (_workout.FocusAreaIds?.Contains(id)??false)};
            if(check.IsChecked && _selected.Count<3)_selected.Add(id);
            else check.IsChecked=false;
            var row=new HorizontalStackLayout{Spacing=8,Children={check,UI.Label(WorkoutFocus.Label(id),15)}};
            check.CheckedChanged+=(_,args)=>
            {
                if(args.Value && !_selected.Contains(id))
                {
                    if(_selected.Count>=3){check.IsChecked=false;return;}
                    _selected.Add(id);
                }
                else if(!args.Value)_selected.Remove(id);
            };
            _related.Children.Add(row);
        }
    }
    private async Task SaveAsync()
    {
        if(!_save.IsEnabled || !WorkoutFocus.Valid(_selected))return;
        _save.IsEnabled=false;
        _primary.IsEnabled=false;
        _related.IsEnabled=false;
        try
        {
            await _state.RecomposeWorkoutWithFocusAsync(_workout,_selected.ToArray());
            await Navigation.PopAsync();
        }
        catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("FocusUnavailable"),ex.Message,AppLocalization.Text("OK"));}
        finally{_primary.IsEnabled=true;_related.IsEnabled=true;_save.IsEnabled=_primary.SelectedIndex>=0;}
    }
}
