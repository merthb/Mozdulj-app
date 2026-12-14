using Mozdulj.Core;
using Mozdulj.Maui.Services;
using System.Text.Json;

namespace Mozdulj.Maui.Pages;

/// <summary>Full-screen modal editor, owned by a NavigationPage. Built-ins never enter this page.</summary>
public sealed class ExerciseEditorPage : ContentPage
{
    private readonly AppState _state;
    private readonly Exercise _draft;
    private readonly Entry _name = new() { Placeholder = "Gyakorlat neve" };
    private readonly Picker _category = new() { Title = AppLocalization.Text("WorkoutUi002") };
    private readonly List<string> _areas = [];
    private readonly List<string> _details = [];
    private readonly List<string> _legacyDetails = [];
    private readonly VerticalStackLayout _detailChoices = new() { Spacing = 6 };
    private readonly Label _areaSummary = UI.Label("", 13, color:UI.Muted);
    private readonly Picker _phase = new() { Title = AppLocalization.Text("WorkoutUi055") };
    private readonly Picker _demand=new(){Title=AppLocalization.Text("DemandCueTitle")};
    private readonly Picker _measure = new() { Title = AppLocalization.Text("WorkoutUi056") };
    private readonly VerticalStackLayout _timeRows = new() { Spacing = 8 };
    private readonly List<(Picker Direction, Entry Count, View Row)> _timeInputs = [];
    private readonly VerticalStackLayout _timePanel = new() { Spacing = 8 };
    private readonly VerticalStackLayout _repRows = new() { Spacing = 8 };
    private readonly List<(Picker Direction, Entry Count, View Row)> _repInputs = [];
    private readonly VerticalStackLayout _repPanel = new() { Spacing = 8 };
    private readonly Entry _estimate = new() { Placeholder = AppLocalization.Text("WorkoutUi059"), Keyboard = Keyboard.Numeric };
    private readonly Entry _equipment = new() { Placeholder = AppLocalization.Text("WorkoutUi060") };
    private readonly Editor _summary = new() { Placeholder = "Rövid végrehajtási leírás", AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _position = new() { Placeholder = "Kiinduló helyzet", AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _steps = new() { Placeholder = "Végrehajtási lépések (soronként)", AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _mistakes = new() { Placeholder = "Gyakori hibák (soronként)", AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _safety = new() { Placeholder = "Óvintézkedések, abbahagyás feltételei", AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Entry _englishName = new() { Placeholder = "Exercise name" };
    private readonly Editor _englishSummary = new() { AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _englishPosition = new() { AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _englishSteps = new() { AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _englishMistakes = new() { AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly Editor _englishSafety = new() { AutoSize = EditorAutoSizeOption.TextChanges };
    private readonly VerticalStackLayout _content = UI.Stack();
    private readonly Label _figureInfo = UI.Label("",13,color:UI.Muted);
    private readonly bool _open3dImmediately;
    private bool _opened3d;
    private readonly string _rigDraftKey, _rigSourceHash;
    private Action<int>? _showStep;
    private Action? _refreshEstimate;
    private bool _saving;
    private bool _leaving;
    private readonly string _initialSignature;

    public ExerciseEditorPage(AppState state, Exercise? current = null, bool open3dImmediately=false)
    {
        _state = state; _open3dImmediately=open3dImmediately;
        _draft = current is null ? new Exercise
        {
            Id = "user-" + Guid.NewGuid().ToString("N"),
            Phase = "main", Measure = "reps", EstimatedSeconds = 45,
            Difficulty = 1, Pose = new MotionPose()
        } : ExerciseLibraryRules.Clone(current);
        ExerciseLibraryRules.Normalize(_draft);
        _rigDraftKey=current is null?"form:new-exercise":"form:"+_draft.Id;
        _rigSourceHash=RigDraftStore.Fingerprint(_draft.Pose);
        if (state.BuiltInCatalog.Exercises.Any(x=>x.Id==_draft.Id))
            throw new InvalidOperationException(AppLocalization.Text("WorkoutUi061"));
        UI.Setup(this,current is null ? AppLocalization.Text("WorkoutUi062") : AppLocalization.Text("WorkoutUi063"));
        foreach (var c in ExerciseLibraryRules.Categories) _category.Items.Add(PresentationText.Known(c));
        foreach (var p in new[] { AppLocalization.Text("WorkoutUi064"), AppLocalization.Text("WorkoutUi065"), AppLocalization.Text("WorkoutUi066") }) _phase.Items.Add(p);
        foreach(var key in new[]{"DemandCueNone","DemandStrength","DemandControl"})_demand.Items.Add(AppLocalization.Text(key));
        _measure.Items.Add(AppLocalization.Text("WorkoutUi067")); _measure.Items.Add(AppLocalization.Text("WorkoutUi068"));
        _name.Text = _draft.Name;
        _category.SelectedIndex = Array.IndexOf(ExerciseLibraryRules.Categories,_draft.Category);
        _details.AddRange(_draft.Regions.Select(RegionTaxonomy.FindDetail).OfType<RegionDetail>().Select(d=>d.Key).Distinct());
        _legacyDetails.AddRange(_draft.Regions.Where(r=>!RegionTaxonomy.IsDetail(r)));
        _areas.AddRange(RegionTaxonomy.AreaIds(_details));
        _phase.SelectedIndex = Array.IndexOf(ExerciseLibraryRules.Phases,_draft.Phase);
        _demand.SelectedIndex=_draft.DemandCue switch{ExerciseDemand.Strength=>1,ExerciseDemand.Control=>2,_=>0};
        _measure.SelectedIndex = _draft.Measure=="time"?1:0;
        if (_draft.TimeTargets is {Count:>0} timeTargets)
            foreach(var target in timeTargets) AddTimeRow(target);
        else if (_draft.Measure=="time" && _draft.TargetSeconds is int seconds)
            AddTimeRow(new TimeTarget {Code="all",Seconds=seconds});
        foreach (var target in _draft.RepTargets) AddRepRow(target);
        _estimate.Text = _draft.EstimatedSeconds.ToString();
        _equipment.Text = string.Join(", ",_draft.Equipment.Select(PresentationText.Known));
        _summary.Text = _draft.Summary; _position.Text = _draft.StartingPosition;
        _steps.Text = string.Join("\n",_draft.Steps); _mistakes.Text=string.Join("\n",_draft.CommonMistakes);
        _safety.Text = _draft.SafetyNote;
        if (_draft.EnglishText is { } en)
        {
            _englishName.Text = en.Name;
            _englishSummary.Text = en.Summary;
            _englishPosition.Text = en.StartingPosition;
            _englishSteps.Text = string.Join("\n", en.Steps ?? []);
            _englishMistakes.Text = string.Join("\n", en.CommonMistakes ?? []);
            _englishSafety.Text = en.SafetyNote;
        }
        Fill();
        _initialSignature=Signature();
        NavigationPage.SetHasNavigationBar(this,false);
    }

    private string Signature()=>JsonSerializer.Serialize(new
    {
        Name=_name.Text, EnglishName=_englishName.Text, Category=_category.SelectedIndex,
        Areas=_areas.OrderBy(x=>x).ToArray(),Details=_details.OrderBy(x=>x).ToArray(),
        Phase=_phase.SelectedIndex,Demand=_demand.SelectedIndex,Measure=_measure.SelectedIndex,
        Time=_timeInputs.Select(r=>new{Direction=r.Direction.SelectedIndex,Count=r.Count.Text}).ToArray(),
        Reps=_repInputs.Select(r=>new{Direction=r.Direction.SelectedIndex,Count=r.Count.Text}).ToArray(),
        Estimate=_estimate.Text,Equipment=_equipment.Text,Summary=_summary.Text,Position=_position.Text,
        Steps=_steps.Text,Mistakes=_mistakes.Text,Safety=_safety.Text,
        EnglishSummary=_englishSummary.Text,EnglishPosition=_englishPosition.Text,EnglishSteps=_englishSteps.Text,
        EnglishMistakes=_englishMistakes.Text,EnglishSafety=_englishSafety.Text,Pose=RigDraftStore.Fingerprint(_draft.Pose)
    },CatalogCodec.JsonOptions);

    protected override bool OnBackButtonPressed()
    {
        _=LeaveAsync();
        return true;
    }

    private async Task LeaveAsync()
    {
        if(_saving||_leaving)return;
        _leaving=true;
        try
        {
            if(Signature()!=_initialSignature)
            {
                var save=AppLocalization.Text("WorkoutUi081");
                var discard=AppLocalization.Text("EditorDiscardChanges");
                var choice=await DisplayActionSheetAsync(AppLocalization.Text("EditorUnsavedChanges"),
                    AppLocalization.Text("Cancel"),discard,save);
                if(choice==save){await Save(LibraryStatuses.Draft);return;}
                if(choice!=discard)return;
                Rig3DEditorPage.ClearDraft(_rigDraftKey);
            }
            await Navigation.PopModalAsync();
        }
        finally{_leaving=false;}
    }
    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_open3dImmediately || _opened3d) return;
        _opened3d=true;
        Dispatcher.Dispatch(async () => await Navigation.PushAsync(new Rig3DEditorPage(_draft.Pose, pose =>
        {
            _draft.Pose=pose;
            UpdateFigureInfo();
        },draftKey:_rigDraftKey,sourceHash:_rigSourceHash)));
    }
    private static List<string> Csv(string? text) => (text??"").Split(',',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries)
        .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    private static List<string> Lines(string? text) => (text??"").Split('\n',StringSplitOptions.TrimEntries|StringSplitOptions.RemoveEmptyEntries).ToList();
    private static View Field(string label,View input) => new VerticalStackLayout { Spacing=4,
        Children = { UI.Label(label,13,true,color:UI.Muted),input } };
    private void Fill()
    {
        var sections=new List<VerticalStackLayout>();
        var sectionStart=0;
        void EndSection()
        {
            var panel=new VerticalStackLayout{Spacing=10};
            while(_content.Children.Count>sectionStart)
            {
                var child=_content.Children[sectionStart];
                _content.Children.RemoveAt(sectionStart);
                panel.Children.Add(child);
            }
            sections.Add(panel);
        }
        _content.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi069"),26,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi070"),13,color:UI.Muted));
        var introCount=_content.Children.Count;
        sectionStart=introCount;
        var language = new Picker { Title = AppLocalization.IsEnglish ? "Exercise text language" : "Gyakorlat szövegének nyelve" };
        language.Items.Add("Magyar"); language.Items.Add("English");
        _content.Children.Insert(0,Field(AppLocalization.IsEnglish ? "Editing language" : "Szerkesztés nyelve",language));
        sectionStart++;
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ?
            "Switch languages to edit the other text. Both versions are kept when you switch and saved together." :
            "Nyelvváltással a másik nyelvű szöveget szerkesztheted. Mindkét változat megmarad váltáskor, és együtt menthető.",13,color:UI.Muted));
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ? "Basic information" : "Alapadatok",20,true));
        var huNameField = Field("Gyakorlat neve (HU)",_name);
        var enNameField = Field("Exercise name (EN)",_englishName);
        _content.Children.Add(huNameField);
        _content.Children.Add(enNameField);
        _content.Children.Add(Field(AppLocalization.Text("WorkoutUi071"),_category));
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ? "Affected body areas *" : "Érintett testtájak *", 13, true));
        foreach (var group in new[] { "upper", "lower", "full" })
        {
            _content.Children.Add(UI.Label(RegionTaxonomy.GroupLabel(group), 13, true));
            _content.Children.Add(ChoiceChips.Create(RegionTaxonomy.Areas.Where(a=>a.Group==group).Select(a=>a.Id),
                _areas, label: RegionTaxonomy.AreaLabel, changed: RefreshDetails));
        }
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ? "Detailed body parts *" : "Részletes testrészek *", 13, true));
        _content.Children.Add(_detailChoices);
        _content.Children.Add(_areaSummary);
        if (_legacyDetails.Count > 0)
            _content.Children.Add(UI.Label((AppLocalization.IsEnglish ? "Legacy parts — choose replacements before saving: " :
                "Korábbi egyedi testtájak – mentés előtt válassz megfelelő elemeket: ") + string.Join(", ", _legacyDetails), 13, color:UI.Muted));
        RefreshDetails();
        EndSection();
        _content.Children.Add(Field(AppLocalization.Text("WorkoutUi072"),_phase));
        _content.Children.Add(Field(AppLocalization.Text("DemandCueTitle"),_demand));
        _content.Children.Add(UI.Label(AppLocalization.Text("DemandCueHint"),13,color:UI.Muted));
        _content.Children.Add(Field(AppLocalization.Text("WorkoutUi074"),_measure));
        _timePanel.Children.Add(UI.Label(AppLocalization.Text("TimeTargets"),15,true));
        _timePanel.Children.Add(UI.Label(AppLocalization.Text("TimeTargetsHelp"),12,color:UI.Muted));
        _timePanel.Children.Add(_timeRows);
        var addTime = UI.Button(AppLocalization.Text("TimeAdd"),false);
        addTime.Clicked += (_,_)=>AddTimeRow();
        _timePanel.Children.Add(addTime);
        _content.Children.Add(_timePanel);
        _repPanel.Children.Add(UI.Label(AppLocalization.Text("RepTargets"), 15, true));
        _repPanel.Children.Add(UI.Label(AppLocalization.Text("RepHelp"), 12, color:UI.Muted));
        _repPanel.Children.Add(_repRows);
        var addRep = UI.Button(AppLocalization.Text("RepAdd"),false);
        addRep.Clicked += (_,_)=>AddRepRow();
        _repPanel.Children.Add(addRep);
        _content.Children.Add(_repPanel);
        void UpdateMeasureFields()
        {
            var timed = _measure.SelectedIndex == 1;
            _timePanel.IsVisible = timed;
            _repPanel.IsVisible = !timed;
        }
        _measure.SelectedIndexChanged += (_,_)=>UpdateMeasureFields();
        UpdateMeasureFields();
        var estimateField=Field(AppLocalization.Text("WorkoutUi077"),_estimate);
        _content.Children.Add(estimateField);
        var timedEstimate=UI.Label("",13,true,color:UI.Muted);
        _content.Children.Add(timedEstimate);
        void UpdateEstimate()
        {
            var timed=_measure.SelectedIndex==1;
            estimateField.IsVisible=!timed;
            timedEstimate.IsVisible=timed;
            timedEstimate.Text=TryReadTimeTargets(out var targets)&&targets is {Count:>0}
                ?AppLocalization.Format("EditorAutoEstimate",targets.Sum(t=>t.Seconds))
                :AppLocalization.Text("EditorAutoEstimateHint");
        }
        _refreshEstimate=UpdateEstimate;
        _measure.SelectedIndexChanged+=(_,_)=>UpdateEstimate();
        UpdateEstimate();
        _content.Children.Add(Field(AppLocalization.Text("WorkoutUi078"),_equipment));
        EndSection();
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ? "Description and safety" : "Leírás és biztonság",20,true));
        _content.Children.Add(UI.Label(AppLocalization.IsEnglish ?
            "Provide a name and instructions in at least one language. Missing text uses the other language." :
            "Legalább egy nyelven adj meg nevet és végrehajtási leírást. A hiányzó szöveg helyén a másik nyelv jelenik meg.",13,color:UI.Muted));
        var huFields = new VerticalStackLayout { Spacing=8, Children = {
            Field("Rövid leírás",_summary), Field("Kiinduló helyzet",_position),
            Field("Végrehajtási lépések (soronként)",_steps), Field("Gyakori hibák",_mistakes), Field("Biztonsági megjegyzés",_safety) }};
        var enFields = new VerticalStackLayout { Spacing=8, Children = {
            Field("Summary",_englishSummary), Field("Starting position",_englishPosition),
            Field("Steps (one per line)",_englishSteps), Field("Common mistakes",_englishMistakes), Field("Safety note",_englishSafety) }};
        void ShowLanguage()
        {
            bool english = language.SelectedIndex == 1;
            huNameField.IsVisible = huFields.IsVisible = !english;
            enNameField.IsVisible = enFields.IsVisible = english;
        }
        language.SelectedIndex = AppLocalization.IsEnglish ? 1 : 0;
        language.SelectedIndexChanged += (_,_)=>ShowLanguage();
        ShowLanguage();
        _content.Children.Add(huFields);
        _content.Children.Add(enFields);
        EndSection();
        _content.Children.Add(UI.Label(AppLocalization.Text("WorkoutUi079"),20,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("EditorAnimationOptional"),13,color:UI.Muted));
        _content.Children.Add(_figureInfo);
        var draw=UI.Button(AppLocalization.Text("WorkoutUi080"),false);
        draw.Clicked+=async (_,_)=>{
            await Navigation.PushAsync(new Rig3DEditorPage(_draft.Pose, pose=>
            { _draft.Pose=pose; UpdateFigureInfo(); },draftKey:_rigDraftKey,sourceHash:_rigSourceHash));
        };
        _content.Children.Add(draw);
        EndSection();
        var saveDraft=UI.Button(AppLocalization.Text("WorkoutUi081"),false);
        saveDraft.Clicked+=async (_,_)=> await Save(LibraryStatuses.Draft);
        var activate=UI.Button(AppLocalization.Text("WorkoutUi082"));
        activate.Clicked+=async (_,_)=> await Save(LibraryStatuses.Active);
        var cancel=UI.Button(AppLocalization.Text("Cancel"),false);
        cancel.Clicked+=async (_,_)=> await LeaveAsync();
        var stepLabel=UI.Label("",16,true,UI.Purple);
        var progress=new ProgressBar{ProgressColor=UI.Purple};
        _content.Children.Add(stepLabel);_content.Children.Add(progress);
        foreach(var section in sections)_content.Children.Add(section);
        var previous=UI.Button(AppLocalization.Text("EditorPrevious"),false);
        var next=UI.Button(AppLocalization.Text("EditorNext"));
        var navigation=new Grid{ColumnSpacing=8,ColumnDefinitions={
            new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}}};
        navigation.Add(previous,0,0);navigation.Add(next,1,0);
        var actions=new Grid{ColumnSpacing=8,ColumnDefinitions={
            new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=GridLength.Star}}};
        actions.Add(saveDraft,0,0);actions.Add(cancel,1,0);
        // Use the same non-overlaid native controls as the profile editor.
        // The footer is a direct sibling of the bounded ScrollView, not a Border
        // containing a second layout. Keep system navigation/keyboard insets out
        // of the touchable region on edge-to-edge Android.
        var footer=new VerticalStackLayout {Spacing=6,Padding=new Thickness(18,8,18,12),
            BackgroundColor=UI.CardColor,InputTransparent=false,ZIndex=2,
            Children={navigation,activate,actions}};
        var layout=new Grid {RowDefinitions={new RowDefinition{Height=GridLength.Star},new RowDefinition{Height=GridLength.Auto}},
            SafeAreaEdges=Microsoft.Maui.SafeAreaEdges.All};
        var scroll=new ScrollView{Content=_content,VerticalOptions=LayoutOptions.Fill};
        layout.Add(scroll,0,0);
        layout.Add(footer,0,1);
        Content=layout;
        int step=0;
        var names=new[]{"EditorBasics","EditorExecution","EditorDescription","EditorAnimation"};
        void ShowStep(int index)
        {
            step=Math.Clamp(index,0,sections.Count-1);
            for(int i=0;i<sections.Count;i++)sections[i].IsVisible=i==step;
            stepLabel.Text=AppLocalization.Format("EditorStep",step+1,sections.Count,AppLocalization.Text(names[step]));
            progress.Progress=(step+1)/(double)sections.Count;
            previous.IsEnabled=step>0;next.IsVisible=step<sections.Count-1;
            activate.IsVisible=step==sections.Count-1;
            _=scroll.ScrollToAsync(0,0,false);
        }
        _showStep=ShowStep;
        previous.Clicked+=(_,_)=>{if(!_saving && !_leaving)ShowStep(step-1);};
        next.Clicked+=(_,_)=>{if(!_saving && !_leaving)ShowStep(step+1);};
        ShowStep(_open3dImmediately?3:0);
        UpdateFigureInfo();
    }
    private void UpdateFigureInfo() => _figureInfo.Text=_draft.Pose.Rig3D is null
        ? AppLocalization.Text("WorkoutUi083")
        : AppLocalization.Format("WorkoutUi262", _draft.Pose.Rig3D.Frames.Count, _draft.Pose.Rig3D.Preset);

    private void RefreshDetails()
    {
        var allowed = _areas.SelectMany(RegionTaxonomy.DetailsForArea).ToHashSet(StringComparer.OrdinalIgnoreCase);
        _details.RemoveAll(d => !allowed.Contains(d));
        _detailChoices.Children.Clear();
        // Render a shared detail once even if it belongs to several selected areas.
        foreach (var area in RegionTaxonomy.Areas.Where(a => _areas.Contains(a.Id)))
        {
            var earlier = RegionTaxonomy.Areas.TakeWhile(a=>a.Id!=area.Id).Where(a=>_areas.Contains(a.Id))
                .SelectMany(a=>a.Details).Select(d=>d.Key).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var keys = area.Details.Select(d=>d.Key).Where(d=>!earlier.Contains(d)).ToList();
            if (keys.Count == 0) continue;
            _detailChoices.Children.Add(UI.Label(RegionTaxonomy.AreaLabel(area.Id), 13, true));
            _detailChoices.Children.Add(ChoiceChips.Create(keys, _details, label: RegionTaxonomy.DetailLabel, changed: UpdateAreaSummary));
        }
        UpdateAreaSummary();
    }

    private void UpdateAreaSummary()
    {
        _areaSummary.Text = (AppLocalization.IsEnglish ? "Derived areas: " : "Testrészekhez rendelt testtájak: ") +
            RegionTaxonomy.AreaLabels(_details);
    }

    private static List<RepetitionDirection> TimeDirections =>
        RepetitionDirections.Options.Where(d=>d.Id!="each_side").ToList();

    private void AddTimeRow(TimeTarget? existing=null)
    {
        var options=TimeDirections;
        var direction=new Picker {Title=AppLocalization.Text("RepDirection")};
        foreach(var option in options)direction.Items.Add(option.DisplayLabel);
        direction.SelectedIndex=existing is null?0:options.FindIndex(d=>d.Id==existing.Code);
        var seconds=new Entry {Keyboard=Keyboard.Numeric,Placeholder=AppLocalization.Text("TimeSeconds"),
            Text=existing?.Seconds.ToString(System.Globalization.CultureInfo.InvariantCulture)??""};
        var remove=UI.Button("×",false);
        SemanticProperties.SetDescription(remove,AppLocalization.Text("TimeRemove"));
        var row=new Grid {ColumnSpacing=6,ColumnDefinitions={
            new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)},
            new ColumnDefinition{Width=new GridLength(5,GridUnitType.Star)},
            new ColumnDefinition{Width=GridLength.Auto}}};
        row.Add(Field(AppLocalization.Text("TimeSeconds"),seconds),0,0);
        row.Add(Field(AppLocalization.Text("RepDirection"),direction),1,0);
        row.Add(remove,2,0);
        _timeInputs.Add((direction,seconds,row));
        _timeRows.Children.Add(row);
        seconds.TextChanged+=(_,_)=>_refreshEstimate?.Invoke();
        direction.SelectedIndexChanged+=(_,_)=>_refreshEstimate?.Invoke();
        remove.Clicked+=(_,_)=>{_timeInputs.RemoveAll(x=>ReferenceEquals(x.Row,row));_timeRows.Children.Remove(row);_refreshEstimate?.Invoke();};
        _refreshEstimate?.Invoke();
    }

    private bool TryReadTimeTargets(out List<TimeTarget>? targets)
    {
        targets=null;
        if(_measure.SelectedIndex!=1)return true;
        if(_timeInputs.Count==0)return true; // an incomplete draft is allowed
        var options=TimeDirections;
        var result=new List<TimeTarget>();
        foreach(var row in _timeInputs)
        {
            var index=row.Direction.SelectedIndex;
            if(index<0||index>=options.Count||!int.TryParse(row.Count.Text,out var seconds)||seconds is <5 or >3600)
                return false;
            result.Add(new TimeTarget{Code=options[index].Id,Seconds=seconds});
        }
        if(result.Sum(t=>(long)t.Seconds)>3600)return false;
        targets=result;return true;
    }

    private void AddRepRow(RepTarget? existing = null)
    {
        var direction = new Picker { Title = AppLocalization.Text("RepDirection") };
        foreach (var option in RepetitionDirections.Options) direction.Items.Add(option.DisplayLabel);
        var resolved = existing is null ? RepetitionDirections.Options[0] : RepetitionDirections.Resolve(existing);
        direction.SelectedIndex = resolved is null ? -1 : RepetitionDirections.Options.ToList().FindIndex(x=>x.Id==resolved.Id);
        var count = new Entry { Keyboard=Keyboard.Numeric, Placeholder=AppLocalization.Text("RepCount"),
            Text=existing?.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "" };
        var remove = UI.Button("×",false);
        SemanticProperties.SetDescription(remove, AppLocalization.Text("RepRemove"));
        var row = new VerticalStackLayout { Spacing=4 };
        var grid = new Grid { ColumnSpacing=6, ColumnDefinitions={
            new ColumnDefinition { Width=new GridLength(2,GridUnitType.Star) },
            new ColumnDefinition { Width=new GridLength(5,GridUnitType.Star) },
            new ColumnDefinition { Width=GridLength.Auto } }};
        grid.Add(Field(AppLocalization.Text("RepCount"),count),0,0);
        grid.Add(Field(AppLocalization.Text("RepDirection"),direction),1,0);
        grid.Add(remove,2,0);
        row.Children.Add(grid);
        if (existing is not null && resolved is null)
            row.Children.Add(UI.Label(AppLocalization.Format("RepLegacy",existing.Label),12,color:UI.Muted));
        _repInputs.Add((direction,count,row));
        _repRows.Children.Add(row);
        remove.Clicked += (_,_) => { _repInputs.RemoveAll(x=>ReferenceEquals(x.Row,row)); _repRows.Children.Remove(row); };
    }

    private bool TryReadRepTargets(out List<RepTarget> targets)
    {
        targets=[];
        if (_measure.SelectedIndex==1) return true;
        foreach (var row in _repInputs)
        {
            var index=row.Direction.SelectedIndex;
            if(index<0 || index>=RepetitionDirections.Options.Count ||
                !int.TryParse(row.Count.Text,out var count) || count is <1 or >200)
                return false;
            targets.Add(RepetitionDirections.Create(RepetitionDirections.Options[index].Id,count));
        }
        return true;
    }

    private void Gather(List<RepTarget> targets,List<TimeTarget>? timeTargets)
    {
        _draft.Name=_name.Text?.Trim()??"";
        _draft.Category=_category.SelectedIndex>=0 ? ExerciseLibraryRules.Categories[_category.SelectedIndex] : "";
        _draft.Regions = _details.ToList();
        _draft.RegionGroups = new(StringComparer.OrdinalIgnoreCase);
        _draft.Phase=(_phase.SelectedIndex>=0 && _phase.SelectedIndex<3)?ExerciseLibraryRules.Phases[_phase.SelectedIndex]:"";
        // Keep the legacy difficulty value untouched; the cue is independent.
        _draft.DemandCue=_demand.SelectedIndex switch{1=>ExerciseDemand.Strength,2=>ExerciseDemand.Control,_=>null};
        _draft.Measure=_measure.SelectedIndex==1?"time":"reps";
        _draft.TimeTargets=timeTargets;
        _draft.TargetSeconds=timeTargets?.Sum(t=>t.Seconds);
        _draft.RepTargets=targets;
        _draft.EstimatedSeconds=int.TryParse(_estimate.Text,out var estimated)?estimated:0;
        if(_draft.Measure=="time")_draft.EstimatedSeconds=_draft.TargetSeconds??0;
        _draft.Equipment=Csv(_equipment.Text).Select(PresentationText.EquipmentStorageValue).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        _draft.Summary=_summary.Text?.Trim()??"";
        _draft.StartingPosition=_position.Text?.Trim()??"";
        _draft.Steps=Lines(_steps.Text);
        _draft.CommonMistakes=Lines(_mistakes.Text);
        _draft.SafetyNote=_safety.Text?.Trim()??"";
        var english = new ExerciseTranslation { Name=_englishName.Text?.Trim()??"", Summary=_englishSummary.Text?.Trim()??"",
            StartingPosition=_englishPosition.Text?.Trim()??"", Steps=Lines(_englishSteps.Text),
            CommonMistakes=Lines(_englishMistakes.Text), SafetyNote=_englishSafety.Text?.Trim()??"" };
        _draft.EnglishText = english.HasAny ? english : null;
    }
    private async Task Save(string status)
    {
        if(_saving)return;
        if (!TryReadRepTargets(out var targets))
        {
            _showStep?.Invoke(1);
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi084"),AppLocalization.Text("RepInvalid"),AppLocalization.Text("OK"));
            return;
        }
        if(!TryReadTimeTargets(out var timeTargets))
        {
            _showStep?.Invoke(1);
            await DisplayAlertAsync(AppLocalization.Text("WorkoutUi084"),AppLocalization.Text("TimeTargetsInvalid"),AppLocalization.Text("OK"));
            return;
        }
        Gather(targets,timeTargets);
        var derived = RegionTaxonomy.AreaIds(_details);
        if (_areas.Any(id => !derived.Contains(id)) || (_legacyDetails.Count > 0 && _details.Count == 0))
        {
            _showStep?.Invoke(0);
            await DisplayAlertAsync(AppLocalization.IsEnglish ? "Choose detailed body parts" : "Válassz részletes testrészeket",
                AppLocalization.IsEnglish ? "Select at least one detailed part for every chosen area." :
                    "Minden kijelölt testtájhoz válassz legalább egy részletes testrészt.", AppLocalization.Text("OK"));
            return;
        }
        if(status==LibraryStatuses.Active)
        {
            var validation=ExerciseLibraryRules.ValidateForActivation(_draft);
            if(!validation.IsValid)
            {
                var step=!ExerciseLanguage.HasName(_draft)||!ExerciseLibraryRules.Categories.Contains(_draft.Category)||_draft.Regions.Count==0?0:
                    !_draft.EstimatedSeconds.Equals(Math.Clamp(_draft.EstimatedSeconds,5,3600)) ||
                    (_draft.Measure=="reps" && _draft.RepTargets.Count==0) ||
                    (_draft.Measure=="time"&&!TimedTargets.IsValid(_draft.TargetSeconds,_draft.TimeTargets))?1:
                    !ExerciseLanguage.HasInstructions(_draft)?2:3;
                _showStep?.Invoke(step);
                await DisplayAlertAsync(AppLocalization.Text("WorkoutUi084"),string.Join("\n",validation.Errors),AppLocalization.Text("OK"));return;
            }
        }
        _saving=true;
        try
        {
            await _state.SaveCustomExerciseAsync(_draft,status);
            Rig3DEditorPage.ClearDraft(_rigDraftKey);
            await Navigation.PopModalAsync();
        }
        catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
        finally{_saving=false;}
    }
}
