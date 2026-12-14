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
    private readonly Button _save=UI.Button(AppLocalization.Text("ApplyWorkoutFocus"));
    public WorkoutFocusPage(AppState state,Workout workout)
    {
        _state=state;_workout=workout;
        UI.Setup(this,AppLocalization.Text("ChangeWorkoutFocus"));
        var body=UI.Stack();
        body.Children.Add(UI.Label(AppLocalization.Text("ChoosePrimaryFocus"),20,true));
        foreach(var area in WorkoutFocus.Areas) _primary.Items.Add(WorkoutFocus.Label(area));
        var initial=workout.FocusAreaIds?.FirstOrDefault();
        _primary.SelectedIndex=Math.Max(0,WorkoutFocus.Areas.ToList().IndexOf(initial??""));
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
        if(_primary.SelectedIndex<0)return;
        var main=WorkoutFocus.Areas[_primary.SelectedIndex];
        _selected.Add(main);
        foreach(var area in WorkoutFocus.Related(main))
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
        if(!_save.IsEnabled)return;
        _save.IsEnabled=false;
        try
        {
            await _state.RecomposeWorkoutWithFocusAsync(_workout,_selected.ToArray());
            await Navigation.PopAsync();
        }
        catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("FocusUnavailable"),ex.Message,AppLocalization.Text("OK"));}
        finally{_save.IsEnabled=true;}
    }
}
