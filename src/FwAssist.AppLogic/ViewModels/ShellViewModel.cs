using System.Diagnostics.CodeAnalysis;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// The one screen the app has: a title bar and whatever page is current. The home screen, the
/// settings and every helper are pages of this shell.
/// <para>
/// Two ways back, on purpose. The arrow in the title bar always goes to the home screen. The
/// system Back gesture leaves the app when the helper was opened from its own launcher icon:
/// someone who tapped "Stoppuhr" on their home screen expects Back to return there, not to a list
/// of tools they never saw. From Einstellungen a helper opened at its KARTENPAKETE, system Back
/// returns to that helper, which then goes on as it was opened (#215).
/// </para>
/// </summary>
public sealed partial class ShellViewModel : ObservableObject
{
    private readonly Dictionary<string, IHelperModule> _modules;
    private readonly Dictionary<string, ObservableObject> _opened = new(StringComparer.Ordinal);
    private readonly HelperServices _services;
    private readonly SettingsViewModel _settings;
    private readonly IExternalLinks _externalLinks;
    private readonly AboutViewModel _about;
    private readonly MapPacksSection? _maps;
    private bool _openedFromLauncher;
    private double _keyboardHeight;

    // The helper that opened Einstellungen at the Kartenpakete, for system Back, and whether that
    // helper had been opened from its own launcher icon; null when Einstellungen came from the overview.
    private string? _returnTo;
    private bool _returnToFromLauncher;

    // The helper whose own icon was tapped while the disclaimer still waits; it opens once that is confirmed.
    private string? _openAfterDisclaimer;

    public ShellViewModel(
        IReadOnlyList<IHelperModule> modules,
        HelperServices services,
        ILauncherIcons launcherIcons,
        IExternalLinks externalLinks,
        string appVersion)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(launcherIcons);
        ArgumentNullException.ThrowIfNull(externalLinks);
        ArgumentNullException.ThrowIfNull(appVersion);

        _modules = modules.ToDictionary(m => m.Id, StringComparer.Ordinal);
        _services = services;
        var settings = services.Settings ?? new InMemoryHelperSettings();
        var arranged = HelperOrderSection.Arrange(modules, settings.Get(HelperOrderSection.SettingsKey));
        _maps = services.Maps is null ? null : new MapPacksSection(services.Maps, services.ScreenReader, settings, services.Time);
        Home = new HomeViewModel(arranged, settings, Open, OpenSettings, OpenAbout, _maps, OpenMapPacksFromHome);
        var order = new HelperOrderSection(modules, settings, Home.Arrange, services.ScreenReader);
        TextSize = new TextSizeSection(settings);
        Theme = new ThemeSection(settings);
        var icons = new LauncherIconsSection(modules, launcherIcons, settings);
        _settings = new SettingsViewModel(modules, launcherIcons, _maps, order, TextSize, services.ScreenReader, Theme, icons);
        _externalLinks = externalLinks;
        _about = new AboutViewModel(externalLinks, appVersion);

        // Not in the settings Android backs up: on a restored phone the disclaimer is asked for again (#279).
        var deviceOnly = services.DeviceOnlySettings ?? new InMemoryHelperSettings();
        if (DisclaimerViewModel.IsAccepted(deviceOnly))
        {
            _current = Home;
            _title = HomeTitle;
        }
        else
        {
            _current = new DisclaimerViewModel(deviceOnly, LeaveDisclaimer);
            _title = DisclaimerViewModel.PageTitle;
        }
    }

    /// <summary>The app's name in the title bar of the home screen.</summary>
    public const string HomeTitle = "FwAssist";

    public HomeViewModel Home { get; }

    /// <summary>SCHRIFTGRÖSSE: the shell's view scales every type size by its <see cref="TextSizeSection.Scale"/>.</summary>
    public TextSizeSection TextSize { get; }

    /// <summary>DARSTELLUNG: the shell's view asks for the light or the dark theme by its <see cref="ThemeSection.Selected"/>.</summary>
    public ThemeSection Theme { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    [NotifyPropertyChangedFor(nameof(CanGoHome))]
    [NotifyPropertyChangedFor(nameof(HasAbkuerzungen))]
    private ObservableObject _current;

    [ObservableProperty]
    private string _title;

    /// <summary>
    /// The list of abbreviations that lies over the helper's page, its current tab first (#280);
    /// empty while it is closed.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAbkuerzungenOpen))]
    private IReadOnlyList<ReferenzAbschnitt> _abkuerzungen = [];

    public bool IsAbkuerzungenOpen => Abkuerzungen.Count > 0;

    /// <summary>Whether the title bar has the button for them: only on a helper that has some.</summary>
    public bool HasAbkuerzungen => Current is IMitAbkuerzungen;

    /// <summary>
    /// Android's "Animationen entfernen". The head sets it; the shell's view then shows every
    /// change of state at once instead of fading or sliding into it (#129).
    /// </summary>
    [ObservableProperty]
    private bool _reduceMotion;

    /// <summary>
    /// Whether Android itself ends the window where the soft keyboard begins, as it does before
    /// Android 15. The head sets it; the shell makes the room only where Android does not.
    /// </summary>
    public bool WindowShrinksForKeyboard { get; set; }

    public bool IsKeyboardOpen => _keyboardHeight > 0;

    /// <summary>
    /// How much of the window's lower end the page leaves to the soft keyboard. From Android 15 on the
    /// app is drawn edge to edge and <c>adjustResize</c> no longer shrinks the window; without this the
    /// keyboard lies over the lower third (#129). Before that Android shrinks the window itself, and
    /// room made here would take the keyboard off the page a second time.
    /// </summary>
    public double KeyboardRoom => WindowShrinksForKeyboard ? 0 : _keyboardHeight;

    public bool IsHome => ReferenceEquals(Current, Home);

    /// <summary>Whether the title bar has the arrow: not on the overview, and not past the disclaimer.</summary>
    public bool CanGoHome => !IsHome && !IsDisclaimerOpen;

    // Until it is confirmed, no launch leads past it (#279).
    private bool IsDisclaimerOpen => Current is DisclaimerViewModel;

    // A helper that runs something only while it is on screen hears when the user comes and leaves.
    partial void OnCurrentChanged(ObservableObject? oldValue, ObservableObject newValue)
    {
        if (ReferenceEquals(oldValue, newValue))
        {
            return;
        }

        CloseAbkuerzungen();
        if (oldValue is IHelperPage left)
        {
            left.Leave();
        }

        if (newValue is IHelperPage entered)
        {
            entered.Enter();
        }
    }

    /// <summary>
    /// Takes the height the soft keyboard has now, zero without one. False when the shell knew it
    /// already: Android tells of the same keyboard more than once.
    /// </summary>
    public bool SetKeyboardHeight(double height)
    {
        height = Math.Max(0, height);
        if (Math.Abs(_keyboardHeight - height) < 0.5)
        {
            return false;
        }

        _keyboardHeight = height;
        OnPropertyChanged(nameof(IsKeyboardOpen));
        return true;
    }

    /// <summary>
    /// The head calls this each time the app comes to the front: if the user wants the Kartenpakete
    /// kept current, the app looks whether there is new data and the overview says so (#284).
    /// </summary>
    public void CheckForMapUpdates() => _maps?.CheckForUpdates();

    /// <summary>The title bar's button: opens the list, and closes it again.</summary>
    [RelayCommand]
    private void ToggleAbkuerzungen()
    {
        if (IsAbkuerzungenOpen)
        {
            CloseAbkuerzungen();
        }
        else if (Current is IMitAbkuerzungen helper)
        {
            Abkuerzungen = Abkuerzungsverzeichnis.Of(helper);
            _services.ScreenReader?.Announce(Abkuerzungsverzeichnis.Titel);
        }
    }

    [RelayCommand]
    private void CloseAbkuerzungen() => Abkuerzungen = [];

    /// <summary>Opens a helper from its tile on the home screen.</summary>
    public void Open(string helperId)
    {
        ArgumentNullException.ThrowIfNull(helperId);
        if (TryShow(helperId))
        {
            _openedFromLauncher = false;
        }
    }

    /// <summary>
    /// Opens a helper because its own launcher icon was tapped. An id no module claims — an icon
    /// left over from a helper a later version removed — lands on the home screen instead. While
    /// the disclaimer is open the helper waits until it is confirmed.
    /// </summary>
    public void OpenFromLauncher(string helperId)
    {
        ArgumentNullException.ThrowIfNull(helperId);
        if (IsDisclaimerOpen)
        {
            _openAfterDisclaimer = helperId;
            return;
        }

        if (TryShow(helperId))
        {
            _openedFromLauncher = true;
        }
        else
        {
            GoHome();
        }
    }

    /// <summary>
    /// Creates a helper's page without showing it, for a helper that has something running from
    /// before the process was killed. The page is the one <see cref="Open"/> shows later. An
    /// <paramref name="helperId"/> no module claims does nothing.
    /// </summary>
    public void Prepare(string helperId)
    {
        ArgumentNullException.ThrowIfNull(helperId);
        if (TryGetModule(helperId, out var module))
        {
            _ = PageOf(helperId, module);
        }
    }

    [RelayCommand]
    public void GoHome()
    {
        if (IsDisclaimerOpen)
        {
            _openAfterDisclaimer = null;
            return;
        }

        ShowHome();
    }

    /// <summary>
    /// The system Back gesture. <see langword="true"/> when the shell handled it; <see langword="false"/>
    /// tells the platform to do its own thing, which on Android sends the app to the background.
    /// The abbreviations close first, then what a helper has open on its page, however the helper was opened.
    /// </summary>
    public bool HandleSystemBack()
    {
        if (IsAbkuerzungenOpen)
        {
            CloseAbkuerzungen();
            return true;
        }

        if (Current is IHelperPage page && page.TryGoBack())
        {
            return true;
        }

        if (!CanGoHome || _openedFromLauncher)
        {
            return false;
        }

        if (ReferenceEquals(Current, _settings) && _returnTo is { } helperId && TryShow(helperId))
        {
            _openedFromLauncher = _returnToFromLauncher;
            _returnTo = null;
            return true;
        }

        GoHome();
        return true;
    }

    private void ShowHome()
    {
        Current = Home;
        Title = HomeTitle;
    }

    // Straight to the helper whose icon was tapped, without the overview in between.
    private void LeaveDisclaimer()
    {
        if (_openAfterDisclaimer is { } helperId && TryShow(helperId))
        {
            _openedFromLauncher = true;
        }
        else
        {
            ShowHome();
        }

        _openAfterDisclaimer = null;
    }

    /// <summary>Spoken when a helper opens Einstellungen at the Kartenpakete.</summary>
    public const string MapPacksAnnouncement = "Einstellungen, Kartenpakete";

    private void OpenSettings()
    {
        _returnTo = null;
        ShowSettings(atMapPacks: false);
    }

    // From the overview's hint, so system Back returns there.
    private void OpenMapPacksFromHome()
    {
        _returnTo = null;
        ShowSettings(atMapPacks: true);
        _services.ScreenReader?.Announce(MapPacksAnnouncement);
    }

    private void OpenMapPacks(string helperId)
    {
        var fromLauncher = _openedFromLauncher;
        ShowSettings(atMapPacks: true);
        _returnTo = helperId;
        _returnToFromLauncher = fromLauncher;
        _services.ScreenReader?.Announce(MapPacksAnnouncement);
    }

    private void ShowSettings(bool atMapPacks)
    {
        _openedFromLauncher = false;
        _settings.Refresh(atMapPacks);
        Current = _settings;
        Title = SettingsViewModel.PageTitle;
    }

    private void OpenAbout()
    {
        _openedFromLauncher = false;
        _about.Refresh();
        Current = _about;
        Title = AboutViewModel.PageTitle;
    }

    private bool TryShow(string helperId)
    {
        if (!TryGetModule(helperId, out var module))
        {
            return false;
        }

        // The helper's own icon, tapped while the list lies over that helper, leads to its page.
        CloseAbkuerzungen();
        Current = PageOf(helperId, module);
        Title = module.Title;
        return true;
    }

    private ObservableObject PageOf(string helperId, IHelperModule module)
    {
        if (!_opened.TryGetValue(helperId, out var page))
        {
            page = module.CreateViewModel(_services with { OpenMapPacks = () => OpenMapPacks(helperId), ExternalLinks = _externalLinks });
            _opened.Add(helperId, page);
        }

        return page;
    }

    private bool TryGetModule(string? helperId, [MaybeNullWhen(false)] out IHelperModule module)
    {
        module = null;
        return helperId is not null && _modules.TryGetValue(helperId, out module);
    }
}
