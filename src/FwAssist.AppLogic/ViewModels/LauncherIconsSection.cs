using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>
/// The two switches above the helpers in SYMBOLE: whether the helpers have icons of their own at
/// all, and whether a helper an update brings gets one. Both are kept in <see cref="IHelperSettings"/>.
/// The icons themselves live on the launcher, so turning them all off remembers which were on and
/// turning them on again puts back exactly those.
/// </summary>
public sealed partial class LauncherIconsSection : ObservableObject
{
    /// <summary>"False" while no helper may have an icon of its own.</summary>
    public const string AllKey = "shell.icons.all";

    /// <summary>"False" when a helper an update brings starts without an icon.</summary>
    public const string NewKey = "shell.icons.new";

    /// <summary>The helpers this device has seen, so a new one can be told apart.</summary>
    public const string KnownKey = "shell.icons.known";

    /// <summary>The helpers whose icon comes back when the icons are turned on again.</summary>
    public const string KeptKey = "shell.icons.kept";

    /// <summary>Said when an icon could not be changed.</summary>
    public const string FailureText = "Nicht jedes Symbol konnte geändert werden.";

    private readonly IReadOnlyList<IHelperModule> _modules;
    private readonly ILauncherIcons _icons;
    private readonly IHelperSettings _settings;

    public LauncherIconsSection(IReadOnlyList<IHelperModule> modules, ILauncherIcons icons, IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(settings);
        _modules = modules;
        _icons = icons;
        _settings = settings;
        _showsIcons = IsOn(settings, AllKey);
        _newHelpersGetIcon = IsOn(settings, NewKey);
    }

    /// <summary>Whether the helpers have icons of their own; off, the list of helpers is hidden.</summary>
    [ObservableProperty]
    private bool _showsIcons;

    /// <summary>Whether a helper an update brings starts with an icon of its own.</summary>
    [ObservableProperty]
    private bool _newHelpersGetIcon;

    /// <summary>Why the last switch did not fully take, in German; <see langword="null"/> when it did.</summary>
    [ObservableProperty]
    private string? _error;

    /// <summary>
    /// Brings the launcher in line with the two switches, at every start before a page opens. A
    /// helper not seen before gets no icon while they are off; with every icon off, none is put back
    /// either, such as after the settings came back from a backup onto a new phone. The first start
    /// with this method takes every helper as known: nothing has been chosen yet to apply.
    /// </summary>
    public static void ApplyAtStart(IReadOnlyList<IHelperModule> modules, ILauncherIcons icons, IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(modules);
        ArgumentNullException.ThrowIfNull(icons);
        ArgumentNullException.ThrowIfNull(settings);
        var known = settings.Get(KnownKey) is { } stored ? Ids(stored) : null;
        var added = known is null ? [] : modules.Where(m => !known.Contains(m.Id)).Select(m => m.Id).ToList();
        var writes = new List<KeyValuePair<string, string>> { new(KnownKey, Join(modules.Select(m => m.Id))) };

        // A refusal is not reported here: there is no page yet to show it on, and the switch of the
        // helper shows the icon's real state when SYMBOLE is opened.
        if (!IsOn(settings, AllKey))
        {
            foreach (var module in modules.Where(m => icons.IsEnabled(m.Id)))
            {
                _ = icons.TrySetEnabled(module.Id, false);
            }

            if (IsOn(settings, NewKey) && added.Count > 0)
            {
                writes.Add(new(KeptKey, Join(Ids(settings.Get(KeptKey) ?? string.Empty).Concat(added))));
            }
        }
        else if (!IsOn(settings, NewKey))
        {
            foreach (var id in added)
            {
                _ = icons.TrySetEnabled(id, false);
            }
        }

        settings.Set(writes);
    }

    partial void OnShowsIconsChanged(bool value)
    {
        var failed = false;
        if (value)
        {
            var kept = Ids(_settings.Get(KeptKey) ?? string.Empty);
            foreach (var module in _modules.Where(m => kept.Contains(m.Id)))
            {
                failed |= !_icons.TrySetEnabled(module.Id, true);
            }

            _settings.Set(AllKey, bool.TrueString);
        }
        else
        {
            var on = _modules.Where(m => _icons.IsEnabled(m.Id)).Select(m => m.Id).ToList();
            foreach (var id in on)
            {
                failed |= !_icons.TrySetEnabled(id, false);
            }

            _settings.Set([new(AllKey, bool.FalseString), new(KeptKey, Join(on))]);
        }

        Error = failed ? FailureText : null;
    }

    partial void OnNewHelpersGetIconChanged(bool value) =>
        _settings.Set(NewKey, value ? bool.TrueString : bool.FalseString);

    // Both switches are on until someone turns them off: that is how the app has always been.
    private static bool IsOn(IHelperSettings settings, string key) =>
        !string.Equals(settings.Get(key), bool.FalseString, StringComparison.Ordinal);

    private static HashSet<string> Ids(string stored) =>
        new(stored.Split(',', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);

    private static string Join(IEnumerable<string> ids) => string.Join(',', ids.Distinct(StringComparer.Ordinal));
}
