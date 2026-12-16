using System.Text.Json;
using Mozdulj.Core;
using Microsoft.Maui.Dispatching;

namespace Mozdulj.Maui.Pages;

/// <summary>
/// Offline WebGL editor packaged as MauiAsset. The model is saved only when the
/// native Save button is pressed. Legacy 2D landmark data may still exist in the
/// catalog for compatibility, but Rig3D is the primary illustration source.
/// </summary>
public sealed class Rig3DEditorPage : ContentPage, IDisposable
{
    private readonly MotionPose _working;
    private readonly Func<MotionPose, Task> _onSavedAsync;
    private readonly WebView _browser;
    private readonly Button _save = UI.Button((AppLocalization.IsEnglish ? "Save 3D illustration" : "3D ábra mentése"));
    private readonly Label _note = UI.Label((AppLocalization.IsEnglish ? "Loading rotatable 3D view…" : "A forgatható 3D nézet betöltése…"),12,color:UI.Muted);
    private bool _loaded, _initializing;
    private EventHandler<WebNavigatedEventArgs>? _navigated;
    private bool _saving;
    private bool _leaving, _allowExit, _wasParented;
    private readonly RigDraftPolling _draftPolling=new();
    private IDispatcherTimer? _draftTimer;
    private readonly string? _draftKey;
    private readonly string _sourceHash;
    private readonly bool _deferCommit;
    private string? _lastDraftPayload;
    private int _lastDraftFrame = -1;
    private readonly StateMutationGate _captureGate = new();
    private static RigDraftStore Drafts => new(Path.Combine(FileSystem.Current.AppDataDirectory,"rig-drafts"));
    internal static void ClearDraft(string key) { try { Drafts.Delete(key); } catch(IOException) { } catch(UnauthorizedAccessException) { } }
    private static string T(string hu,string en)=>AppLocalization.IsEnglish?en:hu;
    private sealed record DraftCapture(bool Dirty,string Payload,int FrameIndex);
    private static readonly JsonSerializerOptions DraftCaptureJsonOptions = new() { PropertyNameCaseInsensitive=true };

    // Retain the draft-only workflow for 3D editors opened from a full
    // exercise editor. The caller owns final persistence in that case.
    public Rig3DEditorPage(MotionPose source, Action<MotionPose> onSaved, string? exerciseName=null, string? draftKey=null,string? sourceHash=null)
        : this(source, (Func<MotionPose, Task>)(pose =>
        {
            onSaved(pose);
            return Task.CompletedTask;
        }), exerciseName,draftKey,sourceHash,true) { }

    // The viewer uses this callback for immediate persistence, without opening
    // a full exercise-editing form or changing the exercise description.
    public Rig3DEditorPage(MotionPose source, Func<MotionPose, Task> onSavedAsync, string? exerciseName=null,string? draftKey=null,string? sourceHash=null,bool deferCommit=false)
    {
        _working=BuiltInContentRules.ClonePose(source);
        _draftKey=draftKey;_sourceHash=sourceHash??RigDraftStore.Fingerprint(source);_deferCommit=deferCommit;
        NavigationPage.SetHasBackButton(this,false);
        _onSavedAsync=onSavedAsync;
        UI.Setup(this,(AppLocalization.IsEnglish ? "Edit 3D illustration" : "3D ábra szerkesztése"));
        _browser = new WebView {Source="rig3d/index.html",HorizontalOptions=LayoutOptions.Fill,
            VerticalOptions=LayoutOptions.Fill};
        _navigated = async (_, e) =>
        {
            if(_draftPolling.IsClosed||_initializing||_loaded)return;
            if(e.Result!=WebNavigationResult.Success)
            { _note.Text=(AppLocalization.IsEnglish ? "Could not load the local 3D viewer." : "A helyi 3D megjelenítő nem tölthető be."); return; }
            _initializing=true;
            _save.IsEnabled=false;
            try
            {
                await _browser.EvaluateJavaScriptAsync(WorkoutGuideBridge.Theme(UI.IsDark,UI.HighContrast));
                if(_draftPolling.IsClosed)return;
                await _browser.EvaluateJavaScriptAsync(WorkoutGuideBridge.Language(AppLocalization.Language));
                if(_draftPolling.IsClosed)return;
                var result=await _browser.EvaluateJavaScriptAsync(_working.Rig3D is not null
                    ? RigEditorBridge.LoadRig(_working.Rig3D)
                    : RigEditorBridge.LoadPreset(Rig3DPresetMapper.From(_working.TemplateId,exerciseName)));
                if(_draftPolling.IsClosed)return;
                if(!WorkoutGuideBridge.IsSuccess(result))throw new InvalidDataException(T("A 3D póz betöltése sikertelen.","Could not load the 3D pose."));
                await _browser.EvaluateJavaScriptAsync(RigEditorBridge.ResetHistory);
                if(_draftPolling.IsClosed)return;
                await _browser.EvaluateJavaScriptAsync(RigEditorBridge.MarkBaseline);
                if(_draftPolling.IsClosed)return;
                _loaded=RigEditorBridge.HasWebGl(await _browser.EvaluateJavaScriptAsync(RigEditorBridge.Health));
                if(_draftPolling.IsClosed)return;
                _note.Text=_loaded
                    ? string.Empty
                    : (AppLocalization.IsEnglish ? "WebGL is unavailable. The model cannot be saved without checking the rendering." : "A WebGL nem érhető el. A modell nem menthető a megjelenítés ellenőrzése nélkül.");
                if(_loaded){_initialCapture=await CaptureAsync();if(!_draftPolling.IsClosed)await RecoverDraftAsync();}
                if(_draftPolling.IsClosed)return;
                _save.IsEnabled=_loaded;
            }
            catch(Exception ex)
            {
                _loaded=false;
                if(!_draftPolling.IsClosed){_note.Text=T("3D betöltési hiba: ","3D loading error: ")+ex.Message;_save.IsEnabled=false;}
            }
            finally{_initializing=false;StartDraftTimer();}
        };
        _browser.Navigated+=_navigated;
        _note.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(Label.Text)) _note.IsVisible = !string.IsNullOrWhiteSpace(_note.Text); };
        _save.IsEnabled=false;
        _save.Clicked+=async (_,_)=>await SaveAsync();
        var cancel=UI.Button((AppLocalization.IsEnglish ? "Cancel" : "Mégse"),false);
        cancel.Clicked+=async(_,_)=>await RequestExitAsync();
        var actions=new Grid{ColumnSpacing=8,ColumnDefinitions={new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Auto}}};
        actions.Add(_save,0,0);actions.Add(cancel,1,0);
        var footer=new VerticalStackLayout{Spacing=2,Padding=new Thickness(6,2,6,3),BackgroundColor=UI.CardColor,
            Children={_note,actions}};
        var layout=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Star},
            new RowDefinition{Height=GridLength.Auto}}};
        layout.Add(_browser,0,0);layout.Add(footer,0,1);Content=layout;
    }

    private Task<DraftCapture> CaptureAsync() => _captureGate.RunAsync(async () =>
    {
        ObjectDisposedException.ThrowIf(_draftPolling.IsClosed,this);
        var bytes=RigEditorBridge.DecodePayload(await _browser.EvaluateJavaScriptAsync(RigEditorBridge.CaptureDraft));
        ObjectDisposedException.ThrowIf(_draftPolling.IsClosed,this);
        return JsonSerializer.Deserialize<DraftCapture>(bytes,DraftCaptureJsonOptions)
            ?? throw new InvalidDataException(T("Érvénytelen piszkozat.","Invalid draft."));
    });
    private async Task PersistDraftAsync(bool force=false,long? pollToken=null)
    {
        if(!_loaded||_draftKey is null)return;
        var capture=await CaptureAsync();
        if(_draftPolling.IsClosed || (pollToken.HasValue&&!_draftPolling.IsCurrent(pollToken.Value)))return;
        if(!capture.Dirty && !force)
        {
            // A clean state after Undo must not recover discarded edits later.
            // Preserve a pose already accepted in the enclosing form.
            if(_lastDraftPayload is null)return;
            if(_deferCommit&&_initialCapture?.Dirty==true)
            {
                var baseline=_initialCapture;
                if(_lastDraftPayload!=baseline.Payload||_lastDraftFrame!=baseline.FrameIndex)
                    Drafts.Write(_draftKey,new RigDraft(_sourceHash,JsonSerializer.Serialize(baseline),DateTimeOffset.UtcNow));
                _lastDraftPayload=baseline.Payload;_lastDraftFrame=baseline.FrameIndex;
            }
            else {Drafts.Delete(_draftKey);_lastDraftPayload=null;_lastDraftFrame=-1;}
            return;
        }
        if(capture.Payload==_lastDraftPayload&&capture.FrameIndex==_lastDraftFrame)return;
        // The payload is an opaque base64 JSON string; frame selection is separate.
        var draftJson=JsonSerializer.Serialize(capture);
        Drafts.Write(_draftKey,new RigDraft(_sourceHash,draftJson,DateTimeOffset.UtcNow));
        _lastDraftPayload=capture.Payload;_lastDraftFrame=capture.FrameIndex;
    }
    private async Task RecoverDraftAsync()
    {
        if(_draftKey is null)return;
        try
        {
            var draft=Drafts.Read(_draftKey);
            if(draft is null)return;
            var capture=JsonSerializer.Deserialize<DraftCapture>(draft.Payload)
                ?? throw new InvalidDataException(T("Érvénytelen piszkozat.","Invalid draft."));
            var current=await CaptureAsync();
            if(_draftPolling.IsClosed)return;
            if(current.Payload==capture.Payload)
            {
                if(_deferCommit&&_initialCapture is not null)_initialCapture=_initialCapture with {Dirty=true};
                _lastDraftPayload=capture.Payload;_lastDraftFrame=capture.FrameIndex;return;
            }
            var changed=draft.SourceHash!=_sourceHash;
            var choice=await DisplayActionSheetAsync(
                changed?T("A mentett gyakorlat azóta megváltozott. Korábbi 3D piszkozat található.","The saved exercise has changed. An older 3D draft was found."):
                        T("Megszakított 3D szerkesztés található.","An interrupted 3D edit was found."),
                T("Később","Later"),null,T("Visszaállítás","Restore"),T("Piszkozat elvetése","Discard draft"));
            if(_draftPolling.IsClosed)return;
            if(choice==T("Piszkozat elvetése","Discard draft")){Drafts.Delete(_draftKey);return;}
            if(choice!=T("Visszaállítás","Restore")){_note.Text=T("A korábbi piszkozat megmaradt; az új szerkesztés felülírhatja.","The older draft is retained; new edits may replace it.");return;}
            // Validate before sending the local draft through the WebView bridge.
            var rig=JsonSerializer.Deserialize<Rig3DPose>(Convert.FromBase64String(capture.Payload),CatalogCodec.JsonOptions)
                ?? throw new InvalidDataException(T("Hiányzó 3D modell.","Missing 3D model."));
            Rig3DValidator.Validate(rig);
            var restored=await _browser.EvaluateJavaScriptAsync(RigEditorBridge.RestoreDraft(rig,capture.FrameIndex));
            if(_draftPolling.IsClosed)return;
            if(!WorkoutGuideBridge.IsSuccess(restored))throw new InvalidDataException(T("A piszkozat nem állítható vissza.","Could not restore draft."));
            _lastDraftPayload=capture.Payload;_lastDraftFrame=capture.FrameIndex;
            _note.Text=T("A 3D piszkozat visszaállítva. A gyakorlat még nincs mentve.","3D draft restored. The exercise is not saved yet.");
        }
        catch(Exception ex){if(!_draftPolling.IsClosed)_note.Text=T("Piszkozat visszaállítási hiba: ","Draft recovery error: ")+ex.Message;}
    }
    private void StartDraftTimer()
    {
        if(!_loaded||_initializing||_draftKey is null||_allowExit||!_draftPolling.CanPoll||_saving||_leaving)return;
        if(_draftTimer is null)
        {
            _draftTimer=Dispatcher.CreateTimer();_draftTimer.Interval=TimeSpan.FromSeconds(1);
            _draftTimer.Tick+=OnDraftTick;
        }
        _draftTimer.Start();
    }
    private async void OnDraftTick(object? sender,EventArgs e)
    {
        if(_saving||_leaving||!_draftPolling.TryBegin(out var token))return;
        try{await PersistDraftAsync(pollToken:token);}
        catch(Exception ex)
        {
            if(_draftPolling.IsCurrent(token))
                _note.Text=T("Piszkozatmentési hiba: ","Draft save error: ")+ex.Message;
        }
        finally{_draftPolling.End();}
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();_draftPolling.Appear();StartDraftTimer();
    }
    protected override void OnDisappearing()
    {
        _draftPolling.Disappear();_draftTimer?.Stop();base.OnDisappearing();
    }
    protected override void OnParentSet()
    {
        base.OnParentSet();
        if(Parent is not null){_wasParented=true;return;}
        if(_wasParented&&_browser is not null)CloseDraftPolling();
    }
    private void CloseDraftPolling()
    {
        if(_draftPolling.IsClosed)return;
        _draftPolling.Close();
        if(_navigated is not null){_browser.Navigated-=_navigated;_navigated=null;}
        if(_draftTimer is not null)
        {
            _draftTimer.Stop();_draftTimer.Tick-=OnDraftTick;_draftTimer=null;
        }
        // Queue renderer teardown after admitted captures; closed captures skip further JavaScript.
        _=_captureGate.RunAsync(()=>RigWebViewCleanup.ReleaseAsync(_browser));
        _captureGate.Dispose();
    }
    /// <summary>Final UI-thread removal only, not temporary invisibility.</summary>
    public void Dispose()=>CloseDraftPolling();
    protected override bool OnBackButtonPressed()
    {
        if(_allowExit)return base.OnBackButtonPressed();
        Dispatcher.Dispatch(async()=>await RequestExitAsync());return true;
    }
    private async Task RequestExitAsync()
    {
        if(_saving||_leaving||_initializing||_draftPolling.IsClosed)return;
        _leaving=true;_draftPolling.Invalidate();_draftTimer?.Stop();
        try
        {
            var dirty=_loaded&&(await CaptureAsync()).Dirty;
            if(dirty)
            {
                var choice=await DisplayActionSheetAsync(T("Mentetlen 3D módosítások","Unsaved 3D edits"),
                    T("Szerkesztés folytatása","Continue editing"),null,T("Mentés","Save"),T("Piszkozat megtartása és kilépés","Keep draft and exit"),T("Módosítások elvetése","Discard changes"));
                if(choice==T("Mentés","Save")){await SaveAsync();return;}
                if(choice==T("Piszkozat megtartása és kilépés","Keep draft and exit"))await PersistDraftAsync(true);
                else if(choice==T("Módosítások elvetése","Discard changes"))
                {
                    if(_deferCommit&&_draftKey is not null&&_initialCapture is not null)
                    {
                        // Preserve the pose already accepted by the enclosing form.
                        if(_initialCapture.Dirty)Drafts.Write(_draftKey,new RigDraft(_sourceHash,JsonSerializer.Serialize(_initialCapture),DateTimeOffset.UtcNow));
                        else Drafts.Delete(_draftKey);
                    }
                    else if(_draftKey is not null)Drafts.Delete(_draftKey);
                }
                else return;
            }
            _allowExit=true;await Navigation.PopAsync();CloseDraftPolling();
        }
        catch(Exception ex){_allowExit=false;await DisplayAlertAsync(T("Kilépés sikertelen","Could not exit"),ex.Message,AppLocalization.Text("OK"));}
        finally{_leaving=false;if(!_allowExit)StartDraftTimer();}
    }
    private DraftCapture? _initialCapture;
    private async Task SaveAsync()
    {
        if(!_loaded||_initializing||_saving||_draftPolling.IsClosed)return;
        _saving=true;_draftPolling.Invalidate();_save.IsEnabled=false;_draftTimer?.Stop();
        try
        {
            await PersistDraftAsync();
            if(_draftPolling.IsClosed)return;
            // Geometric findings are explicitly reviewed, not clinical approval.
            using var review=JsonDocument.Parse(RigEditorBridge.DecodePayload(
                await _browser.EvaluateJavaScriptAsync(RigEditorBridge.Review)));
            if(_draftPolling.IsClosed)return;
            var count=review.RootElement.GetProperty("count").GetInt32();
            if(count>0)
            {
                var proceed=await DisplayAlertAsync(
                    AppLocalization.IsEnglish ? "Geometry review" : "Geometriai ellenőrzés",
                    AppLocalization.IsEnglish ? $"{count} findings require review. The editor lists the affected phases. Save as an illustrative model anyway?" : $"{count} ellenőrizendő eltérés található. Az érintett fázisokat a szerkesztő listázza. Mented így is szemléltető ábraként?",
                    AppLocalization.IsEnglish ? "Save anyway" : "Mentés így is",
                    AppLocalization.IsEnglish ? "Review" : "Átnézem");
                if(!proceed||_draftPolling.IsClosed)return;
            }
            // Base64 avoids browser-specific quoting/escaping of JSON responses.
            var bytes=RigEditorBridge.DecodePayload(await _browser.EvaluateJavaScriptAsync(RigEditorBridge.Export));
            if(_draftPolling.IsClosed)return;
            var rig=JsonSerializer.Deserialize<Rig3DPose>(bytes,CatalogCodec.JsonOptions)
                ?? throw new InvalidDataException((AppLocalization.IsEnglish ? "Missing 3D model." : "Hiányzó 3D modell."));
            Rig3DValidator.Validate(rig);
            _working.Rig3D=rig;
            _working.ReviewStatus="illustrative";
            // Stay in the editor if saving fails. On success return exactly
            // one page: the viewer OR the invoking full exercise editor.
            if(_deferCommit)await PersistDraftAsync(true);
            if(_draftPolling.IsClosed)return;
            await _onSavedAsync(_working);
            if(_draftPolling.IsClosed)return;
            if(!_deferCommit&&_draftKey is not null)ClearDraft(_draftKey);
            _allowExit=true;await Navigation.PopAsync();CloseDraftPolling();
        }
        catch(Exception e){_allowExit=false;await DisplayAlertAsync((AppLocalization.IsEnglish ? "Save failed" : "Mentés sikertelen"),e.Message,(AppLocalization.IsEnglish ? "OK" : "Rendben"));}
        finally{_saving=false;_save.IsEnabled=_loaded;if(!_allowExit&&!_leaving)StartDraftTimer();}
    }
}

public sealed class Rig3DViewerPage : ContentPage, IDisposable
{
    private readonly MotionPose _initialPose;
    private readonly Func<MotionPose>? _currentPose;
    private readonly string? _exerciseName;
    private readonly WebView _web;
    private readonly Label _info;
    private readonly RigViewLifetime _lifetime=new();
    private bool _editing, _wasParented, _closed;
    private readonly bool _isCustom;
    private readonly StateMutationGate _reloadGate = new();

    /// <param name="edit3d">
    /// Only provided when navigated from the exercise library. All other entry
    /// points are read-only, including workouts and workout previews.
    /// </param>
    /// <param name="currentPose">
    /// Reloads the saved model after returning from the editor.
    /// </param>
    public Rig3DViewerPage(MotionPose source, string? exerciseName = null,
        Func<Task>? edit3d = null, Func<MotionPose>? currentPose = null, bool isCustom = false)
    {
        _initialPose = source;
        _isCustom = isCustom;
        _currentPose = currentPose;
        _exerciseName = exerciseName;
        UI.Setup(this, (AppLocalization.IsEnglish ? "3D movement illustration" : "3D mozgásábra"));

        _web = new WebView { Source = "rig3d/index.html", Opacity=0, InputTransparent=true };
        _info = UI.Label("", 12, color: UI.Muted);
        _web.Navigated += OnWebNavigated;
        _web.Navigating += OnWebNavigating;

        var footer = new VerticalStackLayout
        {
            Spacing = 8,
            Padding = new Thickness(13, 10),
            BackgroundColor = UI.CardColor
        };
        if(_isCustom) footer.Children.Add(UI.Label(AppLocalization.Text("OwnExerciseUnreviewed"),13,true,color:UI.Muted));
        footer.Children.Add(_info);

        if (edit3d is not null)
        {
            var edit = UI.Button((AppLocalization.IsEnglish ? "✎ Edit" : "✎ Szerkesztés"), false);
            edit.Clicked += async (_, _) =>
            {
                if(_editing||_closed)return;
                _editing=true;edit.IsEnabled=false;
                try{await edit3d();}
                catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
                finally{_editing=false;edit.IsEnabled=true;}
            };
            footer.Children.Add(edit);
        }

        var layout = new Grid
        {
            RowDefinitions =
            {
                new RowDefinition { Height = GridLength.Star },
                new RowDefinition { Height = GridLength.Auto }
            }
        };
        layout.Add(_web, 0, 0);
        layout.Add(footer, 0, 1);
        Content = layout;
    }

    private void OnWebNavigating(object? sender,WebNavigatingEventArgs e)
    {
        if(_closed)return;
        _lifetime.DocumentChanged(false);
        _web.Opacity=0;_web.InputTransparent=true;
    }
    private async void OnWebNavigated(object? sender,WebNavigatedEventArgs e)
    {
        if(_closed)return;
        _lifetime.DocumentChanged(e.Result==WebNavigationResult.Success);
        if(e.Result!=WebNavigationResult.Success)
        {
            _info.Text=AppLocalization.IsEnglish?"Could not load the local 3D viewer.":"A helyi 3D megjelenítő nem tölthető be.";
            return;
        }
        await ReloadPoseAsync();
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        _lifetime.Appear();
        _=ReloadPoseAsync();
    }
    protected override void OnDisappearing()
    {
        _lifetime.Disappear();
        base.OnDisappearing();
    }

    protected override void OnParentSet()
    {
        base.OnParentSet();
        if(Parent is not null){_wasParented=true;return;}
        if(_wasParented&&_web is not null)Dispose();
    }

    /// <summary>Final UI-thread removal only, after invalidating all queued reloads.</summary>
    public void Dispose()
    {
        if(_closed)return;
        _closed=true;
        _lifetime.Close();
        _web.Navigating-=OnWebNavigating;
        _web.Navigated-=OnWebNavigated;
        _=_reloadGate.RunAsync(()=>RigWebViewCleanup.ReleaseAsync(_web));
        _reloadGate.Dispose();
    }

    private async Task ReloadPoseAsync()
    {
        if(!_lifetime.TryRequest(out var token))return;
        try
        {
            await _reloadGate.RunAsync(async () =>
            {
            if(!_lifetime.IsCurrent(token))return;
            await _web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Theme(UI.IsDark,UI.HighContrast));
            if(!_lifetime.IsCurrent(token))return;
            await _web.EvaluateJavaScriptAsync(WorkoutGuideBridge.Language(AppLocalization.Language));
            if(!_lifetime.IsCurrent(token))return;
            _web.Opacity=0;_web.InputTransparent=true;
            var pose = _currentPose?.Invoke() ?? _initialPose;
            if (pose.Rig3D is not null)
            {
                if(!WorkoutGuideBridge.IsSuccess(await _web.EvaluateJavaScriptAsync(WorkoutGuideBridge.LoadRig(pose.Rig3D))))
                    throw new InvalidDataException(AppLocalization.IsEnglish ? "Invalid 3D model." : "Érvénytelen 3D modell.");
            }
            else
            {
                var preset = Rig3DPresetMapper.From(pose.TemplateId, _exerciseName);
                if(!WorkoutGuideBridge.IsSuccess(await _web.EvaluateJavaScriptAsync(RigEditorBridge.LoadPreset(preset))))
                    throw new InvalidDataException(AppLocalization.IsEnglish ? "Could not load the substitute pose." : "A helyettesítő póz nem tölthető be.");
            }
            if(!_lifetime.IsCurrent(token))return;
            if(!WorkoutGuideBridge.IsSuccess(await _web.EvaluateJavaScriptAsync(RigEditorBridge.ReadOnly)))
                throw new InvalidDataException(AppLocalization.IsEnglish ? "3D rendering unavailable." : "A 3D megjelenítés nem érhető el.");
            if(!_lifetime.IsCurrent(token))return;
            _web.Opacity=1;_web.InputTransparent=false;
            _info.Text = pose.Rig3D is null
                ? (AppLocalization.IsEnglish ? "Substitute starting pose only; not an authored exercise demonstration." : "Csak helyettesítő kiinduló póz, nem a gyakorlat elkészített bemutatása.")
                : pose.Rig3D?.RequiresFineJoints == true
                ? (AppLocalization.IsEnglish ? "The 3D model cannot yet accurately show fine hand or foot movements. Follow the written instructions." : "A finom kéz- vagy lábmozdulatot a 3D modell még nem tudja pontosan megmutatni. A leírást kövesd.")
                : (AppLocalization.IsEnglish ? "The 3D movement illustration is illustrative and requires professional review." : "A 3D mozgásábra szemléltető jellegű, szakmai ellenőrzést igényel.");
            });
        }
        catch (Exception ex)
        {
            if(!_lifetime.IsCurrent(token))return;
            _web.Opacity=0;_web.InputTransparent=true;
            _info.Text = (AppLocalization.IsEnglish ? "Could not refresh the 3D illustration: " : "A 3D ábra frissítése sikertelen: ") + ex.Message;
        }
    }
}

/// <summary>Final page removal only; hiding a page for another navigation does not release its renderer.</summary>
internal static class RigWebViewCleanup
{
    internal static async Task ReleaseAsync(WebView web)
    {
        var handler=web.Handler;
        if(handler is null)return;
        try
        {
            await web.EvaluateJavaScriptAsync(RigEditorBridge.Release).WaitAsync(TimeSpan.FromSeconds(1));
        }
        catch(Exception ex){System.Diagnostics.Debug.WriteLine("Rig release: "+ex.Message);}
        finally
        {
            try
            {
                if(ReferenceEquals(web.Handler,handler))handler.DisconnectHandler();
            }
            catch(Exception ex){System.Diagnostics.Debug.WriteLine("Rig disconnect: "+ex.Message);}
        }
    }
}

internal static class Rig3DPresetMapper
{
    public static string From(string? templateId,string? name)
    {
        var v=(name??"").ToLowerInvariant();
        if(v.Contains("macska")||v.Contains("tehén"))return "catcow";
        if(v.Contains("gyermekpóz"))return "child";
        if(v.Contains("híd")||v.Contains("csípőemel"))return "bridge";
        if(v.Contains("oldalfek")||v.Contains("kagyló"))return "side";
        if(v.Contains("evezés")&&v.Contains("gumiszalag"))return "rowband";
        return templateId switch
        {
            "standing"=>"stand", "cross-legged"=>"crosslegged", "chair-seated"=>"chair",
            "long-sitting"=>"crosslegged","butterfly"=>"crosslegged",
            "side-lying"=>"side", "supine"=>"supine", "quadruped"=>"tabletop",
            "child-pose"=>"child", "plank"=>"tabletop", "lunge"=>"lunge",
            "single-leg"=>"balance", "wall-standing"=>"stand", _=>"stand"
        };
    }
}
