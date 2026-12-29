using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// How large the text is, whether the app is light or dark, which helpers get an icon of their own on the phone's home screen, the
/// order of the helpers on the overview, the Kartenpakete on the device, and whether the web app is ready without a network: one tab
/// each, ANZEIGE, ÜBERSICHT, SYMBOLE, KARTEN and STATUS (#247).
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public const string PageTitle = "Einstellungen";

    private readonly IOfflineStatus? _offlineStatus;

    public SettingsViewModel(IReadOnlyList<IHelperModule> modules, ILauncherIcons? launcherIcons, MapPacksSection? maps = null, HelperOrderSection? order = null, TextSizeSection? textSize = null, IScreenReader? screenReader = null, ThemeSection? theme = null, LauncherIconsSection? icons = null, IOfflineStatus? offlineStatus = null)
    {
        ArgumentNullException.ThrowIfNull(modules);
        HasSymbole = launcherIcons is not null;
        LauncherIcons = launcherIcons is null ? [] : modules.Select(m => new LauncherIconToggleViewModel(m.Id, m.Title, launcherIcons, this)).ToList();
        _offlineStatus = offlineStatus;
        Maps = maps;
        Order = order;
        TextSize = textSize;
        Theme = theme;
        Icons = icons;
        Page = FirstPage;

        // Turning every icon off or on again changes what each helper's switch has to show.
        icons?.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(LauncherIconsSection.ShowsIcons))
            {
                OnPropertyChanged(nameof(ShowsHelperIcons));
                foreach (var toggle in LauncherIcons)
                {
                    toggle.Refresh();
                }
            }
        };
    }

    public IReadOnlyList<LauncherIconToggleViewModel> LauncherIcons { get; }

    /// <summary>
    /// The switches above the helpers in SYMBOLE, all icons and new helpers, or null where the
    /// shell keeps none.
    /// </summary>
    public LauncherIconsSection? Icons { get; }

    /// <summary>Whether SYMBOLE lists the helpers: not while every icon is turned off.</summary>
    public bool ShowsHelperIcons => Icons?.ShowsIcons ?? true;

    /// <summary>SCHRIFTGRÖSSE, or null where the shell keeps none.</summary>
    public TextSizeSection? TextSize { get; }

    /// <summary>DARSTELLUNG, or null where the shell keeps none.</summary>
    public ThemeSection? Theme { get; }

    /// <summary>The order of the helpers on the overview, or null where the shell keeps none.</summary>
    public HelperOrderSection? Order { get; }

    /// <summary>
    /// The Kartenpakete, or null where the platform offers none. The list of packs on offer is
    /// fetched when KARTEN is shown with a pack installed and the user lets the app look for updates,
    /// and otherwise only when the user asks for it (#284).
    /// </summary>
    public MapPacksSection? Maps { get; }

    /// <summary>
    /// The tab on show. The page has one tab per section, so it no longer grows by two rows with
    /// every helper (#247). A tab whose section the shell keeps none of is not shown.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsAnzeige))]
    [NotifyPropertyChangedFor(nameof(IsUebersicht))]
    [NotifyPropertyChangedFor(nameof(IsSymbole))]
    [NotifyPropertyChangedFor(nameof(IsKarten))]
    [NotifyPropertyChangedFor(nameof(IsStatus))]
    private SettingsPage _page;

    // A RadioButton also writes false when another one is chosen, and that must not change anything.
    public bool IsAnzeige
    {
        get => Page == SettingsPage.Anzeige;
        set => Choose(value, SettingsPage.Anzeige);
    }

    public bool IsUebersicht
    {
        get => Page == SettingsPage.Uebersicht;
        set => Choose(value, SettingsPage.Uebersicht);
    }

    public bool IsSymbole
    {
        get => Page == SettingsPage.Symbole;
        set => Choose(value, SettingsPage.Symbole);
    }

    public bool IsKarten
    {
        get => Page == SettingsPage.Karten;
        set => Choose(value, SettingsPage.Karten);
    }

    public bool IsStatus
    {
        get => Page == SettingsPage.Status;
        set => Choose(value, SettingsPage.Status);
    }

    /// <summary>ANZEIGE is shown when the shell keeps SCHRIFTGRÖSSE or DARSTELLUNG.</summary>
    public bool HasAnzeige => TextSize is not null || Theme is not null;

    /// <summary>ÜBERSICHT is shown when the shell keeps an order of the helpers.</summary>
    public bool HasUebersicht => Order is not null;

    /// <summary>SYMBOLE is shown when the platform can give a helper an icon of its own; a web app cannot.</summary>
    public bool HasSymbole { get; }

    /// <summary>KARTEN is shown when the platform offers Kartenpakete.</summary>
    public bool HasKarten => Maps is not null;

    /// <summary>STATUS is shown when the platform has a page that says whether the app is ready without a network.</summary>
    public bool HasStatus => _offlineStatus is not null;

    /// <summary>Why the last switch did not take, in German; <see langword="null"/> when it did.</summary>
    [ObservableProperty]
    private string? _error;

    /// <summary>
    /// Reads the icons' state again: the launcher may have changed it while we were away. The page
    /// opens at KARTEN when <paramref name="atMapPacks"/>, as a helper that needs a Kartenpaket
    /// sent the user here for one (#215), and otherwise at its first tab: a visit starts afresh.
    /// </summary>
    public void Refresh(bool atMapPacks = false)
    {
        Page = atMapPacks && HasKarten ? SettingsPage.Karten : FirstPage;

        // Also when the page still stood at KARTEN: a visit after a failure asks again.
        CheckMapPacks();
        Error = null;
        foreach (var toggle in LauncherIcons)
        {
            toggle.Refresh();
        }
    }

    // Every shell keeps SCHRIFTGRÖSSE and the order; SYMBOLE is what a page without both has left.
    private SettingsPage FirstPage
    {
        get
        {
            if (HasAnzeige)
            {
                return SettingsPage.Anzeige;
            }

            return HasUebersicht ? SettingsPage.Uebersicht : SettingsPage.Symbole;
        }
    }

    [RelayCommand]
    private void ShowStatus() => _offlineStatus?.Show();

    partial void OnPageChanged(SettingsPage value) => CheckMapPacks();

    private void CheckMapPacks()
    {
        if (IsKarten)
        {
            Maps?.EnsureCatalogLoaded();
        }
    }

    private void Choose(bool isChosen, SettingsPage page)
    {
        if (isChosen)
        {
            Page = page;
        }
    }
}
