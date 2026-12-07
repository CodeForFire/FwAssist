using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>The choices of DARSTELLUNG in Einstellungen.</summary>
public enum AppTheme
{
    /// <summary>Light or dark, as the phone is set.</summary>
    System,
    Hell,
    Dunkel,
}

/// <summary>
/// DARSTELLUNG in Einstellungen: whether the app is light or dark, for every helper at once. It is
/// kept in <see cref="IHelperSettings"/>, so the app starts the way it was left. Until someone
/// chooses, the app follows the phone (#167).
/// </summary>
public sealed partial class ThemeSection : ObservableObject
{
    /// <summary>The settings key. It belongs to the shell, not a helper, so it starts with <c>shell</c>.</summary>
    public const string SettingsKey = "shell.theme";

    private readonly IHelperSettings _settings;

    public ThemeSection(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _selected = Enum.TryParse<AppTheme>(settings.Get(SettingsKey), out var stored) && Enum.IsDefined(stored)
            ? stored
            : AppTheme.System;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSystem))]
    [NotifyPropertyChangedFor(nameof(IsHell))]
    [NotifyPropertyChangedFor(nameof(IsDunkel))]
    private AppTheme _selected;

    // A RadioButton also writes false when another one is chosen, and that must not change the theme.
    public bool IsSystem
    {
        get => Selected == AppTheme.System;
        set => Choose(value, AppTheme.System);
    }

    public bool IsHell
    {
        get => Selected == AppTheme.Hell;
        set => Choose(value, AppTheme.Hell);
    }

    public bool IsDunkel
    {
        get => Selected == AppTheme.Dunkel;
        set => Choose(value, AppTheme.Dunkel);
    }

    partial void OnSelectedChanged(AppTheme value) => _settings.Set(SettingsKey, value.ToString());

    private void Choose(bool isChosen, AppTheme theme)
    {
        if (isChosen)
        {
            Selected = theme;
        }
    }
}
