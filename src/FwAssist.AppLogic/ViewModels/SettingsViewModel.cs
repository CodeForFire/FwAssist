using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Map;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// How large the text is, whether the app is light or dark, which helpers get an icon of their own on the phone's home screen, the
/// order of the helpers on the overview, and the Kartenpakete on the device.
/// </summary>
public sealed partial class SettingsViewModel : ObservableObject
{
    public const string PageTitle = "Einstellungen";

    public SettingsViewModel(IReadOnlyList<IHelperModule> modules, ILauncherIcons launcherIcons, IRegionPackLibrary? maps = null, HelperOrderSection? order = null, TextSizeSection? textSize = null, IScreenReader? screenReader = null, ThemeSection? theme = null)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(launcherIcons);
        LauncherIcons = modules.Select(m => new LauncherIconToggleViewModel(m.Id, m.Title, launcherIcons, this)).ToList();
        Maps = maps is null ? null : new MapPacksSection(maps, screenReader);
        Order = order;
        TextSize = textSize;
        Theme = theme;
    }

    public IReadOnlyList<LauncherIconToggleViewModel> LauncherIcons { get; }

    /// <summary>SCHRIFTGRÖSSE, or null where the shell keeps none.</summary>
    public TextSizeSection? TextSize { get; }

    /// <summary>DARSTELLUNG, or null where the shell keeps none.</summary>
    public ThemeSection? Theme { get; }

    /// <summary>The order of the helpers on the overview, or null where the shell keeps none.</summary>
    public HelperOrderSection? Order { get; }

    /// <summary>
    /// The Kartenpakete, or null where the platform offers none. The list of packs on offer is
    /// fetched only when the user asks for it, so opening Einstellungen never goes online.
    /// </summary>
    public MapPacksSection? Maps { get; }

    /// <summary>
    /// The page opens at the KARTENPAKETE, not at the top: a helper that needs a Kartenpaket sent
    /// the user here for one (#215).
    /// </summary>
    public bool StartsAtMapPacks { get; private set; }

    /// <summary>Why the last switch did not take, in German; <see langword="null"/> when it did.</summary>
    [ObservableProperty]
    private string? _error;

    /// <summary>
    /// Reads the icons' state again: the launcher may have changed it while we were away. The page
    /// opens at the KARTENPAKETE when <paramref name="atMapPacks"/>, otherwise at the top.
    /// </summary>
    public void Refresh(bool atMapPacks = false)
    {
        StartsAtMapPacks = atMapPacks;
        Error = null;
        foreach (var toggle in LauncherIcons)
        {
            toggle.Refresh();
        }
    }
}
