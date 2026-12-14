using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Microsoft.Maui.Storage;
using Microsoft.Maui.Devices;
using System.Text.Json;

namespace Mozdulj.Maui.Pages;

/// <summary>
/// Full-screen modal editing with a fixed bottom Save button.
/// The draft does not affect the live user object before Save.
/// </summary>
public sealed class ProfileEditPage : ContentPage
{
    private readonly AppState _state;
    private readonly bool _workoutSection;
    private readonly UserPreferences _draft;
    private readonly int _initialMinutes;
    private readonly int _initialDifficulty;
    private readonly int _initialTransition;
    private readonly Picker _minutes=new(){Title=AppLocalization.Text("SettingsUi001")};
    private readonly Picker _difficulty=new(){Title=AppLocalization.Text("DifficultyPrompt")};
    private readonly Picker _transition=new(){Title=AppLocalization.Text("SettingsUi002")};
    private readonly Picker _weeklyDays=new(){Title=AppLocalization.Text("WeeklyMovement")};
    private readonly Switch _reminderEnabled = new() { OnColor=UI.Teal };
    private readonly TimePicker _reminderTime = new();
    private readonly Switch _countdownSounds = new() { OnColor=UI.Teal };
    private readonly Switch _relaxationMusic = new() { OnColor=UI.Teal };
    private readonly Picker _relaxationSource = new() { Title = AppLocalization.Text("SettingsUi003") };
    private readonly Switch _youtubePremium = new() { OnColor = UI.Teal };
    private readonly Entry _youtubePlaylistUrl = new()
        { Placeholder = "https://music.youtube.com/playlist?list=...", Keyboard = Keyboard.Url };
    private readonly Button _save=UI.Button(AppLocalization.Text("SettingsUi004"));
    private bool _saving;
    private bool _leaving;
    private readonly string _initialSignature;
    private static readonly int[] DurationOptions=[5,10,15,20,30];

    public ProfileEditPage(AppState state, bool workoutSection = true)
    {
        _state=state;
        _workoutSection=workoutSection;
        UI.Setup(this,AppLocalization.Text(workoutSection ? "ProfileWorkoutSettings" : "ProfileSoundMenu"));
        NavigationPage.SetHasNavigationBar(this,false);
        var p=state.Preferences;
        var youtubeInstalled = YouTubeMusicSupport.IsInstalled();
        _initialMinutes=p.WorkoutMinutes;_initialDifficulty=p.MaximumDifficulty;_initialTransition=p.TransitionSeconds;
        _draft=new UserPreferences
        {
            UserId=p.UserId,Nickname=p.Nickname,WorkoutMinutes=p.WorkoutMinutes,
            TransitionSeconds=p.TransitionSeconds,MaximumDifficulty=p.MaximumDifficulty,
            WeeklyTargetDays=p.WeeklyTargetDays,
            DailyReminderEnabled=p.DailyReminderEnabled,
            DailyReminderHour=p.DailyReminderHour,DailyReminderMinute=p.DailyReminderMinute,
            CountdownSoundsEnabled=p.CountdownSoundsEnabled,
            RelaxationMusicEnabled=p.RelaxationMusicEnabled,
            RelaxationAudioFileName=p.RelaxationAudioFileName,
            RelaxationPlaylist=p.RelaxationPlaylist?.Select(t=>new RelaxationTrack
                {FileName=t.FileName,DisplayName=t.DisplayName}).ToList() ?? [],
            RelaxationMusicSource=p.RelaxationMusicSource,
            RelaxationYouTubeMusicPremiumConfirmed=p.RelaxationYouTubeMusicPremiumConfirmed,
            RelaxationYouTubeMusicPlaylistUrl=p.RelaxationYouTubeMusicPlaylistUrl,
            FocusRegions=p.FocusRegions.ToList(), PreferredCategories=p.PreferredCategories.ToList(),
            AvailableEquipment=p.AvailableEquipment.ToList(),ExcludedExercises=p.ExcludedExercises.ToList()
        };
        var body=UI.Stack();
        body.Children.Add(UI.Label(AppLocalization.Text("SettingsUi007"),13,color:UI.Muted));
        foreach(var n in DurationOptions) _minutes.Items.Add(AppLocalization.Format("Minutes", n));
        _minutes.SelectedIndex=Math.Max(0,Array.IndexOf(DurationOptions,p.WorkoutMinutes));
        foreach(var difficulty in new[]{AppLocalization.Text("Beginner"),AppLocalization.Text("Intermediate"),AppLocalization.Text("Advanced")})_difficulty.Items.Add(difficulty);
        _difficulty.SelectedIndex=Math.Clamp(p.MaximumDifficulty-1,0,2);
        foreach(var n in Enumerable.Range(5,6))_transition.Items.Add(AppLocalization.Format("Seconds", n));
        _transition.SelectedIndex=Math.Clamp(p.TransitionSeconds-5,0,5);
        for(var n=1;n<=7;n++) _weeklyDays.Items.Add(AppLocalization.Format("DaysPerWeek", n));
        _weeklyDays.SelectedIndex=Math.Clamp(p.WeeklyTargetDays-1,0,6);
        if (workoutSection) body.Children.Add(UI.Card(
            UI.Label(AppLocalization.Text("ProfileWorkoutSettings"),19,true),
            SettingRow(AppLocalization.Text("TargetDuration"),_minutes),
            SettingRow(AppLocalization.Text("MaxDifficulty"),_difficulty),
            SettingRow(AppLocalization.Text("SettingsUi008"),_transition),
            SettingRow(AppLocalization.Text("WeeklyMovement"),_weeklyDays)
        ));
        if (!workoutSection)
        {
        _reminderEnabled.IsToggled=p.DailyReminderEnabled;
        _reminderTime.Time=new TimeSpan(p.DailyReminderHour,p.DailyReminderMinute,0);
        _countdownSounds.IsToggled=p.CountdownSoundsEnabled;
        _relaxationMusic.IsToggled=p.RelaxationMusicEnabled;
        // A stale path must not look usable in the editor after a reinstall.
        RelaxationAudioReferences.Reconcile(_draft, FileSystem.Current.AppDataDirectory);
        // Upgrade a previous single-file selection to a one-track playlist.
        if (_draft.RelaxationPlaylist.Count == 0 &&
            !string.IsNullOrWhiteSpace(_draft.RelaxationAudioFileName))
            _draft.RelaxationPlaylist.Add(new RelaxationTrack
            {
                FileName = _draft.RelaxationAudioFileName,
                DisplayName = AppLocalization.Text("ProfileLegacyAudio")
            });

        _youtubePremium.IsToggled = youtubeInstalled && p.RelaxationYouTubeMusicPremiumConfirmed;
        _relaxationSource.Items.Add(AppLocalization.Text("SettingsUi009"));
        _relaxationSource.Items.Add(AppLocalization.Text("SettingsUi010"));
        if (youtubeInstalled && _youtubePremium.IsToggled)
            _relaxationSource.Items.Add("YouTube Music");
        _relaxationSource.SelectedIndex = youtubeInstalled && _youtubePremium.IsToggled &&
            _draft.RelaxationMusicSource == RelaxationAudioReferences.YouTubeMusic ? 2
            : RelaxationAudioReferences.EffectiveSource(_draft) == RelaxationAudioReferences.Custom ? 1 : 0;
        _youtubePlaylistUrl.Text = _draft.RelaxationYouTubeMusicPlaylistUrl;

        var playlistContainer = new VerticalStackLayout { Spacing = 7 };
        var localMusicPanel = new VerticalStackLayout { Spacing = 7 };
        var youtubeMusicPanel = new VerticalStackLayout { Spacing = 7 };
        var playlistHint = UI.Label("", 13, color: UI.Muted);

        void RebuildPlaylist()
        {
            playlistContainer.Children.Clear();
            var list = _draft.RelaxationPlaylist;
            if (list.Count == 0)
                playlistContainer.Children.Add(UI.Label(
                    AppLocalization.Text("SettingsUi011"),
                    13, color: UI.Muted));
            for (var index = 0; index < list.Count; index++)
            {
                var position = index;
                var track = list[index];
                var row = new Grid { ColumnSpacing = 5, ColumnDefinitions =
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto },
                    new ColumnDefinition { Width = GridLength.Auto }
                }};
                var title = UI.Label($"{index + 1}. {track.DisplayName}", 13);
                title.VerticalOptions = LayoutOptions.Center;
                var up = UI.Button("↑", false);
                var down = UI.Button("↓", false);
                var remove = UI.Button("×", false);
                foreach (var button in new[] { up, down, remove })
                {
                    button.FontSize = 17;
                    button.WidthRequest = 36;
                    button.HeightRequest = 36;
                    button.Padding = 0;
                }
                up.IsEnabled = index > 0;
                down.IsEnabled = index < list.Count - 1;
                up.Clicked += (_, _) =>
                {
                    (list[position - 1], list[position]) = (list[position], list[position - 1]);
                    RebuildPlaylist();
                };
                down.Clicked += (_, _) =>
                {
                    (list[position + 1], list[position]) = (list[position], list[position + 1]);
                    RebuildPlaylist();
                };
                remove.Clicked += (_, _) =>
                {
                    list.RemoveAt(position);
                    _draft.RelaxationAudioFileName = "";
                    RebuildPlaylist();
                };
                row.Add(title, 0, 0);
                row.Add(up, 1, 0); row.Add(down, 2, 0); row.Add(remove, 3, 0);
                playlistContainer.Children.Add(row);
            }
            playlistHint.Text = list.Count == 0
                ? AppLocalization.Text("SettingsUi012")
                : AppLocalization.Format("SettingsUi103", list.Count);
        }
        RebuildPlaylist();

        var selectTracks = UI.Button(AppLocalization.Text("SettingsUi013"), false);
        selectTracks.Clicked += async (_, _) =>
        {
            try
            {
                var selected = await FilePicker.Default.PickMultipleAsync(new PickOptions
                {
                    PickerTitle = AppLocalization.Text("SettingsUi014"),
                    FileTypes = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
                    {
                        { DevicePlatform.Android, new[] { "audio/*" } }
                    })
                });
                if (selected is null) return;
                foreach (var result in selected)
                {
                    if (result is null) continue;
                    var extension = Path.GetExtension(result.FileName).ToLowerInvariant();
                    if (extension is not (".mp3" or ".wav" or ".m4a" or ".aac" or ".ogg" or ".flac"))
                        throw new InvalidDataException(AppLocalization.Text("SettingsUi015"));
                    var fileName = "relax-user-" + Guid.NewGuid().ToString("N") + extension;
                    var target = Path.Combine(FileSystem.Current.AppDataDirectory, fileName);
                    try
                    {
                        await using var input = await result.OpenReadAsync();
                        await using var output = File.Create(target);
                        var buffer = new byte[81920];
                        int count; long total = 0;
                        while ((count = await input.ReadAsync(buffer)) > 0)
                        {
                            total += count;
                            if (total > 40 * 1024 * 1024)
                                throw new InvalidDataException(AppLocalization.Text("SettingsUi016"));
                            await output.WriteAsync(buffer.AsMemory(0, count));
                        }
                        if (total == 0) throw new InvalidDataException(AppLocalization.Text("SettingsUi017"));
                    }
                    catch
                    {
                        if (File.Exists(target)) File.Delete(target);
                        throw;
                    }
                    _draft.RelaxationPlaylist.Add(new RelaxationTrack
                        { FileName = fileName, DisplayName = result.FileName });
                }
                _draft.RelaxationAudioFileName = "";
                if (_draft.RelaxationPlaylist.Count > 0) _relaxationSource.SelectedIndex = 1;
                RebuildPlaylist();
            }
            catch (Exception ex)
            {
                RebuildPlaylist();
                await DisplayAlertAsync(AppLocalization.Text("SettingsUi018"), ex.Message, AppLocalization.Text("OK"));
            }
        };

        var defaultTracks = UI.Button(AppLocalization.Text("SettingsUi019"), false);
        defaultTracks.Clicked += (_, _) =>
        {
            _draft.RelaxationPlaylist.Clear();
            _draft.RelaxationAudioFileName = "";
            _relaxationSource.SelectedIndex = 0;
            RebuildPlaylist();
        };
        localMusicPanel.Children.Add(playlistHint);
        localMusicPanel.Children.Add(playlistContainer);
        localMusicPanel.Children.Add(selectTracks);
        localMusicPanel.Children.Add(defaultTracks);
        youtubeMusicPanel.Children.Add(UI.Label(
            AppLocalization.Text("SettingsUi020"),
            13, color: UI.Muted));
        youtubeMusicPanel.Children.Add(UI.Label(AppLocalization.Text("SettingsUi021"), 14, true));
        youtubeMusicPanel.Children.Add(_youtubePlaylistUrl);

        void UpdateMusicPanel()
        {
            localMusicPanel.IsVisible = _relaxationSource.SelectedIndex == 1;
            youtubeMusicPanel.IsVisible = _relaxationSource.SelectedIndex == 2;
        }
        _relaxationSource.SelectedIndexChanged += (_, _) => UpdateMusicPanel();
        var premiumPanel = new VerticalStackLayout { Spacing = 4, IsVisible = youtubeInstalled };
        premiumPanel.Children.Add(SettingRow(AppLocalization.Text("SettingsUi022"),_youtubePremium));
        premiumPanel.Children.Add(UI.Label(
            AppLocalization.Text("SettingsUi023"),
            12, color: UI.Muted));
        _youtubePremium.Toggled += (_, _) =>
        {
            if (youtubeInstalled && _youtubePremium.IsToggled)
            {
                if (_relaxationSource.Items.Count == 2)
                    _relaxationSource.Items.Add("YouTube Music");
            }
            else
            {
                if (_relaxationSource.SelectedIndex == 2)
                    _relaxationSource.SelectedIndex = 0;
                if (_relaxationSource.Items.Count > 2)
                    _relaxationSource.Items.RemoveAt(2);
            }
            UpdateMusicPanel();
        };
        UpdateMusicPanel();

        var musicDetails = new VerticalStackLayout { Spacing = 8, IsVisible = _relaxationMusic.IsToggled };
        musicDetails.Children.Add(premiumPanel);
        musicDetails.Children.Add(UI.Label(AppLocalization.Text("SettingsUi003"),14,true));
        musicDetails.Children.Add(_relaxationSource);
        musicDetails.Children.Add(localMusicPanel);
        musicDetails.Children.Add(youtubeMusicPanel);
        _relaxationMusic.Toggled += (_, _) => musicDetails.IsVisible = _relaxationMusic.IsToggled;
        if (!workoutSection) body.Children.Add(UI.Card(
            UI.Label(AppLocalization.Text("ProfileAudioSettings"),19,true),
            SettingRow(AppLocalization.Text("SettingsUi025"),_countdownSounds),
            SettingRow(AppLocalization.Text("SettingsUi026"),_relaxationMusic),
            musicDetails
        ));
        var reminderTimeRow = SettingRow(AppLocalization.Text("SettingsUi028"),_reminderTime);
        reminderTimeRow.IsVisible = _reminderEnabled.IsToggled;
        _reminderEnabled.Toggled += (_, _) => reminderTimeRow.IsVisible = _reminderEnabled.IsToggled;
        if (!workoutSection) body.Children.Add(UI.Card(
            UI.Label(AppLocalization.Text("ProfileNotificationSettings"),19,true),
            SettingRow(AppLocalization.Text("SettingsUi027"),_reminderEnabled),
            reminderTimeRow,
            UI.Label(AppLocalization.Text("SettingsUi029"),12,color:UI.Muted)
        ));
        }
        if (workoutSection)
        {
        body.Children.Add(UI.Card(UI.Label(AppLocalization.Text("FocusRegions"),18,true),
            RegionChoices.Create(_state.Exercises,_draft.FocusRegions)));
        AddChoices(body,AppLocalization.Text("PreferredTypes"),_state.Catalog.Categories,_draft.PreferredCategories);
        AddChoices(body,AppLocalization.Text("Equipment"),_state.Exercises.SelectMany(x=>x.Equipment).Distinct().OrderBy(x=>x),_draft.AvailableEquipment);

        }
        var cancel=UI.Button(AppLocalization.Text("Cancel"),false);
        cancel.Clicked+=async (_,_)=>await LeaveAsync();
        _save.Clicked+=async (_,_)=>await SaveAsync();
        var footer=new Grid{ColumnSpacing=10,Padding=new Thickness(16,10,16,14),BackgroundColor=UI.CardColor,
            ColumnDefinitions={new ColumnDefinition{Width=new GridLength(1,GridUnitType.Star)},
                new ColumnDefinition{Width=new GridLength(2,GridUnitType.Star)}}};
        Grid.SetColumn(cancel,0);Grid.SetColumn(_save,1);
        footer.Children.Add(cancel);footer.Children.Add(_save);
        var back=UI.Button("←",false);
        back.MinimumWidthRequest=48;
        SemanticProperties.SetDescription(back,AppLocalization.Text("ProfileBack"));
        back.Clicked+=async (_,_)=>await LeaveAsync();
        var header=new Grid { Padding=new Thickness(18,12,18,4),ColumnSpacing=12,
            ColumnDefinitions={new ColumnDefinition{Width=GridLength.Auto},new ColumnDefinition{Width=GridLength.Star}} };
        var title=UI.Label(Title,21,true);
        title.VerticalOptions=LayoutOptions.Center;
        header.Add(back,0,0);header.Add(title,1,0);
        var main=new Grid{RowDefinitions={new RowDefinition{Height=GridLength.Auto},new RowDefinition{Height=GridLength.Star},
            new RowDefinition{Height=GridLength.Auto}}};
        var scrolling=new ScrollView{Content=body};
        Grid.SetRow(header,0);Grid.SetRow(scrolling,1);Grid.SetRow(footer,2);
        main.Children.Add(header);main.Children.Add(scrolling);main.Children.Add(footer);
        Content=main;
        _initialSignature=EditorSignature();
    }

    private string EditorSignature()
    {
        if (_workoutSection) return JsonSerializer.Serialize(new
        {
            Minutes=_minutes.SelectedIndex,Difficulty=_difficulty.SelectedIndex,
            Transition=_transition.SelectedIndex,Weekly=_weeklyDays.SelectedIndex,
            _draft.FocusRegions,_draft.PreferredCategories,_draft.AvailableEquipment
        });
        return JsonSerializer.Serialize(new
        {
            Reminder=_reminderEnabled.IsToggled,Time=_reminderTime.Time,
            Countdown=_countdownSounds.IsToggled,Music=_relaxationMusic.IsToggled,
            Premium=_youtubePremium.IsToggled,Source=_relaxationSource.SelectedIndex,
            Url=_youtubePlaylistUrl.Text,_draft.RelaxationPlaylist
        });
    }

    private async Task LeaveAsync()
    {
        if (_saving || _leaving) return;
        _leaving=true;
        try
        {
            if (_initialSignature!=EditorSignature() &&
                !await DisplayAlertAsync(AppLocalization.Text("ProfileDiscardTitle"),AppLocalization.Text("ProfileDiscardMessage"),
                    AppLocalization.Text("ProfileDiscard"),AppLocalization.Text("Cancel"))) return;
            await Navigation.PopModalAsync();
        }
        finally { _leaving=false; }
    }

    protected override bool OnBackButtonPressed()
    {
        _=LeaveAsync();
        return true;
    }

    private async Task SaveAsync()
    {
        if(_saving || _leaving)return;
        _saving=true;_save.IsEnabled=false;
        try
        {
            if (_workoutSection)
            {
            _draft.WorkoutMinutes=DurationOptions[Math.Max(0,_minutes.SelectedIndex)];
            _draft.MaximumDifficulty=Math.Max(1,_difficulty.SelectedIndex+1);
            _draft.TransitionSeconds=Math.Clamp(_transition.SelectedIndex+5,5,10);
            _draft.WeeklyTargetDays=Math.Clamp(_weeklyDays.SelectedIndex+1,1,7);
            }
            else
            {
            _draft.DailyReminderEnabled=_reminderEnabled.IsToggled;
            var chosenTime=_reminderTime.Time ?? new TimeSpan(19,0,0);
            _draft.DailyReminderHour=chosenTime.Hours;
            _draft.DailyReminderMinute=chosenTime.Minutes;
            _draft.CountdownSoundsEnabled=_countdownSounds.IsToggled;
            _draft.RelaxationMusicEnabled=_relaxationMusic.IsToggled;
            _draft.RelaxationYouTubeMusicPremiumConfirmed =
                YouTubeMusicSupport.IsInstalled() && _youtubePremium.IsToggled;
            _draft.RelaxationMusicSource =
                _draft.RelaxationYouTubeMusicPremiumConfirmed &&
                _relaxationSource.SelectedIndex == 2 ? RelaxationAudioReferences.YouTubeMusic
                : _relaxationSource.SelectedIndex == 1 ? RelaxationAudioReferences.Custom
                : RelaxationAudioReferences.BuiltIn;
            if (_draft.RelaxationMusicEnabled &&
                _draft.RelaxationMusicSource == RelaxationAudioReferences.Custom &&
                !_draft.RelaxationPlaylist.Any(track =>
                    RelaxationAudioReferences.IsAvailable(FileSystem.Current.AppDataDirectory, track.FileName)))
                throw new InvalidDataException(AppLocalization.Text("SettingsUi030"));
            _draft.RelaxationYouTubeMusicPlaylistUrl = (_youtubePlaylistUrl.Text ?? "").Trim();
            if (_draft.RelaxationMusicEnabled && _draft.RelaxationMusicSource == "youtube_music")
            {
                if (!Uri.TryCreate(_draft.RelaxationYouTubeMusicPlaylistUrl, UriKind.Absolute, out var musicUrl) ||
                    musicUrl.Scheme != Uri.UriSchemeHttps ||
                    musicUrl.Host is not ("music.youtube.com" or "www.youtube.com" or "youtube.com") ||
                    !musicUrl.AbsolutePath.Equals("/playlist", StringComparison.OrdinalIgnoreCase) ||
                    !musicUrl.Query.Contains("list=", StringComparison.Ordinal))
                    throw new InvalidDataException(AppLocalization.Text("SettingsUi031"));
            }
            }
            var previous=_state.Preferences;
            bool planningChanged = previous.WorkoutMinutes!=_draft.WorkoutMinutes ||
                previous.MaximumDifficulty!=_draft.MaximumDifficulty ||
                previous.TransitionSeconds!=_draft.TransitionSeconds ||
                previous.WeeklyTargetDays!=_draft.WeeklyTargetDays ||
                !previous.FocusRegions.SequenceEqual(_draft.FocusRegions) ||
                !previous.PreferredCategories.SequenceEqual(_draft.PreferredCategories) ||
                !previous.AvailableEquipment.SequenceEqual(_draft.AvailableEquipment);
            bool monthlyRelevant=previous.WeeklyTargetDays!=_draft.WeeklyTargetDays ||
                previous.MaximumDifficulty!=_draft.MaximumDifficulty ||
                !previous.FocusRegions.SequenceEqual(_draft.FocusRegions) ||
                !previous.PreferredCategories.SequenceEqual(_draft.PreferredCategories) ||
                !previous.AvailableEquipment.SequenceEqual(_draft.AvailableEquipment);
            bool applyToday=false,refreshMonth=false;
            if(planningChanged)
                applyToday=await DisplayAlertAsync(AppLocalization.Text("SettingsUi032"),
                    AppLocalization.Text("SettingsUi033"),
                    AppLocalization.Text("SettingsUi034"), AppLocalization.Text("SettingsUi035"));
            if(monthlyRelevant)
                refreshMonth=await DisplayAlertAsync(AppLocalization.Text("SettingsUi036"),
                    AppLocalization.Text("SettingsUi037"),
                    AppLocalization.Text("SettingsUi038"), AppLocalization.Text("SettingsUi039"));
            await _state.UpdatePreferencesAsync(_draft,planningChanged ? applyToday : null,refreshMonth);
#if ANDROID
            try
            {
                if(!_workoutSection && _draft.DailyReminderEnabled)
                {
                    var permission=await Microsoft.Maui.ApplicationModel.Permissions.RequestAsync<
                        Mozdulj.Maui.Platforms.Android.StreakNotificationPermission>();
                    if(permission!=Microsoft.Maui.ApplicationModel.PermissionStatus.Granted)
                        await DisplayAlertAsync(AppLocalization.Text("SettingsUi040"),
                            AppLocalization.Text("SettingsUi041"),AppLocalization.Text("OK"));
                }
                if(!_workoutSection) Mozdulj.Maui.Platforms.Android.StreakReminderScheduler.Schedule(_state.Preferences);
            }
            catch(Exception notificationError)
            {
                await DisplayAlertAsync(AppLocalization.Text("SettingsUi042"),
                    AppLocalization.Text("SettingsUi043")+notificationError.Message,AppLocalization.Text("OK"));
            }
#endif
            await Navigation.PopModalAsync();
        }
        catch(Exception ex) { await DisplayAlertAsync(AppLocalization.Text("SettingsUi044"),ex.Message,AppLocalization.Text("OK")); }
        finally { _saving=false;_save.IsEnabled=true; }
    }
    private static View SettingRow(string title, View control)
    {
        var row = new Grid { ColumnSpacing=10, ColumnDefinitions =
        {
            new ColumnDefinition { Width=GridLength.Star },
            new ColumnDefinition { Width=control is Switch ? GridLength.Auto : new GridLength(2, GridUnitType.Star) }
        }};
        if (control is not Switch) row.ColumnDefinitions[0].Width = new GridLength(3, GridUnitType.Star);
        var label = UI.Label(title,14,true);
        label.VerticalOptions=LayoutOptions.Center;
        control.VerticalOptions=LayoutOptions.Center;
        if (control is Switch) control.HorizontalOptions=LayoutOptions.End;
        row.Add(label,0,0); row.Add(control,1,0);
        return row;
    }

    private static void AddChoices(VerticalStackLayout body,string title,IEnumerable<string> options,List<string> selection)
    {
        body.Children.Add(UI.Card(UI.Label(title,18,true),ChoiceChips.Create(options,selection,label: PresentationText.Known)));
    }
}
