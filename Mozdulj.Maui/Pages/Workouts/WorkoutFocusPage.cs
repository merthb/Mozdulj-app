using Mozdulj.Core;
using Mozdulj.Maui.Services;

namespace Mozdulj.Maui.Pages;

public sealed class WorkoutFocusPage : ContentPage
{
    private readonly AppState _state;
    private readonly Workout _workout;
    private readonly Picker _primary=new();
    private readonly Picker _related=new();
    private readonly Label _message=UI.Label("",13,color:UI.Muted);
    private readonly ActivityIndicator _loading=new(){Color=UI.Purple};
    private readonly Button _save=UI.Button(AppLocalization.Text("ApplyWorkoutFocus"));
    private IReadOnlyList<string[]> _options=[];
    private string[] _primaryAreas=[];
    private string[][] _relatedOptions=[];
    private bool _initializing;
    private bool _loaded;
    private bool _saving;

    public WorkoutFocusPage(AppState state,Workout workout)
    {
        _state=state;_workout=workout;
        UI.Setup(this,AppLocalization.Text("ChangeWorkoutFocus"));
        var body=UI.Stack();
        body.Children.Add(UI.Label(AppLocalization.Text("ChoosePrimaryFocus"),20,true));
        body.Children.Add(UI.Label(AppLocalization.Format("WorkoutTargetMinutes",workout.TargetMinutes),14,color:UI.Muted));
        body.Children.Add(_loading);
        body.Children.Add(_message);
        body.Children.Add(_primary);
        body.Children.Add(UI.Label(AppLocalization.Text("RelatedFocus"),18,true));
        body.Children.Add(UI.Label(AppLocalization.Text("FocusFeasibilityHint"),13,color:UI.Muted));
        body.Children.Add(_related);
        body.Children.Add(_save);
        _primary.IsEnabled=false;_related.IsEnabled=false;_save.IsEnabled=false;
        _primary.SelectedIndexChanged+=(_,_)=>{if(!_initializing)DrawRelated(false);};
        _related.SelectedIndexChanged+=(_,_)=>{if(!_initializing)_save.IsEnabled=!_saving && _related.SelectedIndex>=0;};
        _save.Clicked+=async (_,_)=>await SaveAsync();
        Content=new ScrollView{Content=body};
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if(_loaded)return;
        _loaded=true;
        _loading.IsRunning=true;_loading.IsVisible=true;
        _message.Text=AppLocalization.Text("CheckingFocusAvailability");
        try
        {
            _options=await _state.AvailableWorkoutFocusesAsync(_workout);
            _primaryAreas=_options.Select(x=>x[0]).Distinct().ToArray();
            _initializing=true;
            _primary.ItemsSource=_primaryAreas.Select(WorkoutFocus.Label).ToList();
            var initial=_workout.FocusAreaIds?.FirstOrDefault();
            _primary.SelectedIndex=_primaryAreas.Length==0?-1:Math.Max(0,Array.IndexOf(_primaryAreas,initial));
            _initializing=false;
            _primary.IsEnabled=_primaryAreas.Length>0;
            _message.Text=_primaryAreas.Length==0?AppLocalization.Text("FocusTooShort"):"";
            _message.IsVisible=_primaryAreas.Length==0;
            DrawRelated(true);
        }
        catch(Exception ex)
        {
            _initializing=false;
            _message.IsVisible=true;_message.Text=ex.Message;
        }
        finally{_loading.IsRunning=false;_loading.IsVisible=false;}
    }

    private void DrawRelated(bool initial)
    {
        _initializing=true;
        _relatedOptions=_primary.SelectedIndex<0?[]:_options
            .Where(x=>x[0]==_primaryAreas[_primary.SelectedIndex]).OrderBy(x=>x.Length).ToArray();
        _related.ItemsSource=_relatedOptions.Select(x=>x.Length==1
            ?AppLocalization.Text("PrimaryFocusOnly")
            :string.Join(" · ",x.Skip(1).Select(WorkoutFocus.Label))).ToList();
        var index=initial?Array.FindIndex(_relatedOptions,x=>_workout.FocusAreaIds is {Count:>0} old &&
            x[0]==old[0] && x.ToHashSet().SetEquals(old)):-1;
        _related.SelectedIndex=_relatedOptions.Length==0?-1:Math.Max(0,index);
        _related.IsEnabled=_relatedOptions.Length>1;
        _initializing=false;
        _save.IsEnabled=_related.SelectedIndex>=0&&!_saving;
    }

    private async Task SaveAsync()
    {
        if(_saving || _related.SelectedIndex<0 || _related.SelectedIndex>=_relatedOptions.Length)return;
        _saving=true;
        _save.IsEnabled=false;_primary.IsEnabled=false;_related.IsEnabled=false;
        try
        {
            await _state.RecomposeWorkoutWithFocusAsync(_workout,_relatedOptions[_related.SelectedIndex]);
            await Navigation.PopAsync();
        }
        catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("FocusUnavailable"),ex.Message,AppLocalization.Text("OK"));}
        finally
        {
            _saving=false;_primary.IsEnabled=_primaryAreas.Length>0;
            _related.IsEnabled=_relatedOptions.Length>1;_save.IsEnabled=_related.SelectedIndex>=0;
        }
    }
}
