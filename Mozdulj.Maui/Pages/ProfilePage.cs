using Mozdulj.Core;
using Mozdulj.Maui.Services;
using Microsoft.Maui.Storage;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.DataTransfer;
namespace Mozdulj.Maui.Pages;

/// <summary>Compact profile menu and its independent settings pages.</summary>
public sealed class ProfilePage : ContentPage
{
    private readonly AppState _state;
    private readonly VerticalStackLayout _content=UI.Stack();
    private readonly string _section;
    public ProfilePage(AppState state, string section = "Profile")
    {
        _state=state;
        _section=section;
        UI.Setup(this,AppLocalization.Text(section));
        Content=new ScrollView{Content=_content};
    }
    protected override void OnAppearing() { base.OnAppearing(); Draw(); }
    private void Draw()
    {
        _content.Children.Clear();
        if (_section == "Appearance") { DrawAppearance(); return; }
        if (_section == "ProfileBackupMenu") { DrawBackup(); return; }
        if (_section == "ProfileAppData") { DrawAppData(); return; }

        var heading = new Grid { ColumnSpacing=8, ColumnDefinitions={
            new ColumnDefinition { Width=GridLength.Star },
            new ColumnDefinition { Width=GridLength.Auto } }};
        var title = UI.Label(AppLocalization.Text("Profile"),25,true);
        title.VerticalOptions=LayoutOptions.Center;
        var language=UI.Button(AppLocalization.IsEnglish ? "🇬🇧 English ▾" : "🇭🇺 Magyar ▾",false);
        language.FontSize=13;language.Padding=new Thickness(8,6);
        language.MinimumWidthRequest=52;
        SemanticProperties.SetDescription(language,AppLocalization.Text("Language"));
        language.Clicked+=async (_,_) =>
        {
            var choice=await DisplayActionSheetAsync(AppLocalization.Text("Language"),AppLocalization.Text("Cancel"),null,"🇭🇺 Magyar","🇬🇧 English");
            var code=choice=="🇭🇺 Magyar" ? "hu" : choice=="🇬🇧 English" ? "en" : null;
            if(code is null || code==_state.Data.ApplicationLanguage)return;
            language.IsEnabled=false;
            try
            {
                await _state.SetApplicationLanguageAsync(code);
                Dispatcher.Dispatch(() =>
                {
                    if(Window is null)return;
                    var tabs=new RootTabs(_state);
                    tabs.CurrentPage=tabs.Children[4];
                    Window.Page=tabs;
                });
            }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("LanguageSaveError"),ex.Message,AppLocalization.Text("OK"));}
            finally { language.IsEnabled=true; }
        };
        heading.Add(title,0,0);heading.Add(language,1,0);
        _content.Children.Add(heading);
        var nickname=UI.Button(string.IsNullOrWhiteSpace(_state.Preferences.Nickname)
            ? AppLocalization.Text("ProfileNicknameAdd") : _state.Preferences.Nickname + "  ✎",false);
        SemanticProperties.SetDescription(nickname,AppLocalization.Text("ProfileNickname"));
        nickname.Clicked+=async (_,_) =>
        {
            var value=await DisplayPromptAsync(AppLocalization.Text("ProfileNickname"),AppLocalization.Text("ProfileNicknameHint"),
                AppLocalization.Text("SettingsUi004"),AppLocalization.Text("Cancel"),maxLength:40,initialValue:_state.Preferences.Nickname??"");
            if(value is null)return;
            nickname.IsEnabled=false;
            try { await _state.SetNicknameAsync(value); Draw(); }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
            finally { nickname.IsEnabled=true; }
        };
        var nicknameLabel=UI.Label(AppLocalization.Text("ProfileNickname"),13,true,UI.Muted);
        _content.Children.Add(UI.Card(nicknameLabel,nickname));
        var prefs=_state.Preferences;
        var weekly=prefs.WeeklyTargetDays>0?AppLocalization.Format("DaysPerWeek",prefs.WeeklyTargetDays):AppLocalization.Text("NoWeeklyGoal");
        AddMenu("ProfileWorkoutSettings","◷",AppLocalization.Format("Minutes",WorkoutFocus.PreferredMinutes(prefs.WorkoutMinutes))+" · "+weekly,()=>new ProfileEditPage(_state,true));
        AddMenu("ProfileSoundMenu","♪",AppLocalization.Text("ProfileSoundSubtitle"),()=>new ProfileEditPage(_state,false));
        AddMenu("Appearance","◐",AppLocalization.Text(UI.IsDark?"Dark":"Light")+(UI.HighContrast?" · "+AppLocalization.Text("Contrast"):""),()=>new ProfilePage(_state,"Appearance"));
        AddMenu("ProfileBackupMenu","▣",AppLocalization.Text("ProfileBackupSubtitle"),()=>new ProfilePage(_state,"ProfileBackupMenu"));
        AddMenu("ProfileAppData","ⓘ",AppLocalization.Text("ProfileAppDataSubtitle"),()=>new ProfilePage(_state,"ProfileAppData"));
        AddMenu("GuideTitle","?",AppLocalization.Text("GuideSubtitle"),FirstUseGuide.CreatePage);
    }

    private void AddMenu(string title,string icon,string subtitle,Func<Page> create)
    {
        var label=AppLocalization.Text(title);
        var row=new Grid{ColumnSpacing=12,MinimumHeightRequest=58,ColumnDefinitions={
            new ColumnDefinition{Width=36},new ColumnDefinition{Width=GridLength.Star},new ColumnDefinition{Width=36}}};
        var glyph=UI.Label(icon,23,true,UI.Purple);
        glyph.VerticalOptions=LayoutOptions.Center;glyph.HorizontalTextAlignment=TextAlignment.Center;
        var texts=new VerticalStackLayout{Spacing=3,VerticalOptions=LayoutOptions.Center,Children={
            UI.Label(label,16,true),UI.Label(subtitle,13,color:UI.Muted)}};
        var chevron=UI.Label("›",24,true,UI.Purple);
        chevron.VerticalOptions=LayoutOptions.Center;chevron.HorizontalTextAlignment=TextAlignment.Center;
        row.Add(glyph,0,0);row.Add(texts,1,0);row.Add(chevron,2,0);
        // Keep a full-width native button as the accessible action while the
        // text and icon underneath provide the visual hierarchy.
        var button=new Button{Text="",BackgroundColor=Colors.Transparent,BorderWidth=0,
            Padding=0,HorizontalOptions=LayoutOptions.Fill,VerticalOptions=LayoutOptions.Fill,
            MinimumHeightRequest=58};
        SemanticProperties.SetDescription(button,label);
        SemanticProperties.SetHint(button,subtitle);
        AutomationProperties.SetIsInAccessibleTree(glyph,false);
        AutomationProperties.SetIsInAccessibleTree(texts,false);
        AutomationProperties.SetIsInAccessibleTree(chevron,false);
        Grid.SetColumnSpan(button,3);row.Add(button,0,0);
        button.Clicked+=async (_,_) =>
        {
            if(!button.IsEnabled)return;
            button.IsEnabled=false;
            try
            {
                var page=create();
                if (page is ProfileEditPage)
                    await Navigation.PushModalAsync(new NavigationPage(page)
                    { BarBackgroundColor=UI.Background, BarTextColor=UI.Ink });
                else await Navigation.PushAsync(page);
            }
            finally { button.IsEnabled=true; }
        };
        var card=UI.Card(row);card.Padding=new Thickness(10,6);
        _content.Children.Add(card);
    }

    private void DrawAppearance()
    {
        // Appearance is a device preference, not part of the exported workout profile.
        var themePicker = new Picker { Title = AppLocalization.Text("AppTheme"), TextColor = UI.Ink,
            BackgroundColor = UI.CardColor, TitleColor = UI.Muted };
        themePicker.Items.Add(AppLocalization.Text("Light"));
        themePicker.Items.Add(AppLocalization.Text("Dark"));
        themePicker.SelectedIndex = UI.IsDark ? 1 : 0;
        var contrastSwitch = new Switch { IsToggled = UI.HighContrast, OnColor = UI.Teal };
        void RefreshAppearance()
        {
            var newTheme = themePicker.SelectedIndex == 1 ? AppTheme.Dark : AppTheme.Light;
            var newContrast = contrastSwitch.IsToggled;
            var themeChanged = UI.IsDark != (newTheme == AppTheme.Dark);
            var contrastChanged = UI.HighContrast != newContrast;
            if (!themeChanged && !contrastChanged) return;

            Preferences.Default.Set("appearance_dark", newTheme == AppTheme.Dark);
            Preferences.Default.Set("appearance_high_contrast", newContrast);
            // Do not change UserAppTheme on a live Android Activity: this can
            // collide with the Picker event and cause the app to close.
            // Native theme is applied next startup; in-app palette updates now.
            // Resolve all palette colors again. No workout/profile data is touched.
            // Post the view rebuild until the Picker/Switch handler has returned.
            // Disposing its native view synchronously inside the value-change
            // callback can also be unsafe on Android.
            Dispatcher.Dispatch(() =>
            {
                if (Window is null) return;
                var tabs = new RootTabs(_state);
                tabs.CurrentPage = tabs.Children[4];
                Window.Page = tabs;
                _ = tabs.Children[4].Navigation.PushAsync(new ProfilePage(_state, "Appearance"));
            });
        }
        themePicker.SelectedIndexChanged += (_, _) => RefreshAppearance();
        contrastSwitch.Toggled += (_, _) => RefreshAppearance();
        _content.Children.Add(UI.Card(
            UI.Label(AppLocalization.Text("Theme"), 14, true), themePicker,
            new HorizontalStackLayout
            {
                Spacing = 12,
                Children = { contrastSwitch, UI.Label(AppLocalization.Text("Contrast"), 15, true) }
            },
            UI.Label(AppLocalization.Text("FontScale"),
                12, color:UI.Muted)));

    }

    private void DrawAppData()
    {
        var info = new[]
        {
            (AppLocalization.Text("ProfileAppVersion"),AppInfo.Current.VersionString),
            (AppLocalization.Text("ProfileBuildNumber"),AppInfo.Current.BuildString),
            (AppLocalization.Text("ProfilePackage"),AppInfo.Current.PackageName),
            (AppLocalization.Text("ProfileCatalogVersion"),_state.BuiltInCatalog.CatalogVersion.ToString())
        };
        foreach(var (label,value) in info)
            _content.Children.Add(UI.Card(UI.Label(label,13,true,color:UI.Muted),UI.Label(value)));
        var copy=UI.Button(AppLocalization.Text("ProfileCopyAppData"),false);
        copy.Clicked+=async (_,_) =>
        {
            try
            {
                await Clipboard.Default.SetTextAsync(string.Join(Environment.NewLine,info.Select(x=>$"{x.Item1}: {x.Item2}")));
                await DisplayAlertAsync(AppLocalization.Text("ProfileAppData"),AppLocalization.Text("ProfileAppDataCopied"),AppLocalization.Text("OK"));
            }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
        };
        _content.Children.Add(copy);
    }

    private void DrawBackup()
    {
        _content.Children.Add(UI.Label(AppLocalization.Text("ManageLibrary"),21,true));
        _content.Children.Add(UI.Label(AppLocalization.Format("LibraryCount", _state.Exercises.Count),13,color:UI.Muted));
        var import=UI.Button(AppLocalization.Text("ImportLibrary"),false);
        import.Clicked+=async (_,_)=>
        {
            try
            {
                var result=await FilePicker.Default.PickAsync(new PickOptions {PickerTitle=AppLocalization.Text("PickLibrary")});
                if(result is null) return;
                var option=await DisplayActionSheetAsync(AppLocalization.Text("ImportMode"), AppLocalization.Text("Cancel"), null,
                    AppLocalization.Text("AddNew"), AppLocalization.Text("Merge"), AppLocalization.Text("ReplaceList"));
                var mode = option == AppLocalization.Text("AddNew") ? "append" : option == AppLocalization.Text("Merge") ? "merge" : option == AppLocalization.Text("ReplaceList") ? "replace" : null;
                if(mode is null)return;
                if(mode=="replace" && !await DisplayAlertAsync(AppLocalization.Text("ConfirmReplace"),
                    AppLocalization.Text("ArchiveNotice"),AppLocalization.Text("Replace"),AppLocalization.Text("Cancel")))return;
                using var stream=await result.OpenReadAsync();
                var counts=await _state.ImportCatalogAsync(stream,mode);
                await DisplayAlertAsync(AppLocalization.Text("Imported"),AppLocalization.Format("ImportCount", counts.previous, counts.current),AppLocalization.Text("OK"));
                Draw();
            }
            catch(Exception ex) {await DisplayAlertAsync(AppLocalization.Text("ImportFailed"),ex.Message,AppLocalization.Text("OK"));}
        };
        _content.Children.Add(import);
        var export=UI.Button(AppLocalization.Text("ExportLibrary"),false);
        export.Clicked+=async (_,_)=>
        {
            try
            {
                var data=await _state.ExportCatalogBytesAsync();
#if ANDROID
                if(Platform.CurrentActivity is not MainActivity activity)
                    throw new InvalidOperationException(AppLocalization.Text("AndroidSaveUnavailable"));
                var saved=await activity.SaveCatalogAsAsync($"mozdulj-gyakorlattar.json",data);
                if(saved) await DisplayAlertAsync(AppLocalization.Text("Exported"),AppLocalization.Text("ExportedLibrary"),AppLocalization.Text("OK"));
#else
                var path=Path.Combine(FileSystem.CacheDirectory,"exercises.catalog.json");
                await File.WriteAllBytesAsync(path,data);
                await Share.Default.RequestAsync(new ShareFileRequest(AppLocalization.Text("ShareLibrary"),new ShareFile(path)));
#endif
            }
            catch(Exception ex) {await DisplayAlertAsync(AppLocalization.Text("ExportFailed"),ex.Message,AppLocalization.Text("OK"));}
        };
        _content.Children.Add(export);
        _content.Children.Add(UI.Label(AppLocalization.Text("LibraryBackupInfo"),13,color:UI.Muted));
        _content.Children.Add(UI.Label(AppLocalization.Text("BackupHeading"),20,true));
        _content.Children.Add(UI.Label(AppLocalization.Text("BackupInfo"),13,color:UI.Muted));
        var lastSaved=Preferences.Default.Get("last_confirmed_backup_utc","");
        var label=DateTimeOffset.TryParse(lastSaved,System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind,out var timestamp)
            ? AppLocalization.Format("BackupLastSaved",timestamp.ToLocalTime().ToString("g",AppLocalization.Culture))
            : AppLocalization.Text("BackupNoConfirmedDate");
        _content.Children.Add(UI.Card(UI.Label(label,14,true),
            UI.Label(AppLocalization.Text("BackupAudioReminder"),13,color:UI.Muted)));
        var backup=UI.Button(AppLocalization.Text("ExportBackup"),false);
        backup.Clicked+=async (_,_)=>
        {
            try
            {
                var bytes=await _state.ExportUserBackupAsync();
#if ANDROID
                if(Platform.CurrentActivity is not MainActivity activity)
                    throw new InvalidOperationException(AppLocalization.Text("FileSaveUnavailable"));
                var saved=await activity.SaveCatalogAsAsync("mozdulj-teljes-mentes.json",bytes);
                if(saved)
                {
                    Preferences.Default.Set("last_confirmed_backup_utc",DateTimeOffset.UtcNow.ToString("O",System.Globalization.CultureInfo.InvariantCulture));
                    await DisplayAlertAsync(AppLocalization.Text("BackupDone"),AppLocalization.Text("BackupContents"),AppLocalization.Text("OK"));
                    Draw();
                }
#else
                var path=Path.Combine(FileSystem.CacheDirectory,"mozdulj-teljes-mentes.json");
                await File.WriteAllBytesAsync(path,bytes);
                await Share.Default.RequestAsync(new ShareFileRequest(AppLocalization.Text("ShareBackup"),new ShareFile(path)));
#endif
            }
            catch(Exception ex){await DisplayAlertAsync(AppLocalization.Text("SaveError"),ex.Message,AppLocalization.Text("OK"));}
        };
        _content.Children.Add(backup);
        var restore=UI.Button(AppLocalization.Text("RestoreBackup"),false);
        restore.Clicked+=async (_, _)=>
        {
            try
            {
                var previousLanguage = AppLocalization.IsEnglish;
                if (await BackupRestoreFlow.RunAsync(this,_state))
                {
                    if (previousLanguage != AppLocalization.IsEnglish && Window is not null)
                    {
                        var tabs = new RootTabs(_state);
                        tabs.CurrentPage = tabs.Children[4];
                        Window.Page = tabs;
                    }
                    else Draw();
                }
            }
            catch(Exception ex)
            {
                await DisplayAlertAsync(AppLocalization.Text("RestoreFailed"),ex.Message,AppLocalization.Text("OK"));
            }
        };
        _content.Children.Add(restore);
        _content.Children.Add(UI.Label(
            AppLocalization.Text("BackupRestoreInfo"),
            12,color:UI.Muted));
        _content.Children.Add(UI.Label(AppLocalization.Text("Safety"),12,color:UI.Muted));
    }
}
