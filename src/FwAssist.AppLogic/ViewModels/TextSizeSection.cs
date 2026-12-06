using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Services;

namespace FwAssist.AppLogic.ViewModels;

/// <summary>The choices of SCHRIFTGRÖSSE in Einstellungen.</summary>
public enum TextSize
{
    Klein,
    Mittel,
    Gross,
}

/// <summary>
/// SCHRIFTGRÖSSE in Einstellungen: how large the app's text is, for every helper at once. It is
/// kept in <see cref="IHelperSettings"/>, so the app starts at the size it was left at.
/// <para>
/// Avalonia does not apply Android's own font size, so the host hands it over as
/// <see cref="SystemScale"/> and <see cref="Scale"/> multiplies the two. Someone who set a large
/// font for the whole phone gets it here without finding this setting first.
/// </para>
/// </summary>
public sealed partial class TextSizeSection : ObservableObject
{
    /// <summary>The settings key. It belongs to the shell, not a helper, so it starts with <c>shell</c>.</summary>
    public const string SettingsKey = "shell.textsize";

    /// <summary>
    /// The most <see cref="Scale"/> ever is: Android's largest font size, 200 %. GROSS on top of it
    /// would leave a phone no room for anything but the title.
    /// </summary>
    public const double MaxScale = 2.0;

    private readonly IHelperSettings _settings;

    public TextSizeSection(IHelperSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _selected = Enum.TryParse<TextSize>(settings.Get(SettingsKey), out var stored) && Enum.IsDefined(stored)
            ? stored
            : TextSize.Mittel;
    }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsKlein))]
    [NotifyPropertyChangedFor(nameof(IsMittel))]
    [NotifyPropertyChangedFor(nameof(IsGross))]
    [NotifyPropertyChangedFor(nameof(Scale))]
    private TextSize _selected;

    /// <summary>
    /// The font size chosen for the whole phone, as a factor: 1 is Android's default. It belongs
    /// to the system, so it is never stored here. A value that is no size counts as 1.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Scale))]
    private double _systemScale = 1.0;

    /// <summary>
    /// What every type size is multiplied by: the chosen size times <see cref="SystemScale"/>, at
    /// most <see cref="MaxScale"/>. It is 1 at <see cref="TextSize.Mittel"/> on a phone left at
    /// its default.
    /// </summary>
    public double Scale => Math.Min(
        ScaleOf(Selected) * (double.IsFinite(SystemScale) && SystemScale > 0 ? SystemScale : 1.0),
        MaxScale);

    // A RadioButton also writes false when another one is chosen, and that must not change the size.
    public bool IsKlein
    {
        get => Selected == TextSize.Klein;
        set => Choose(value, TextSize.Klein);
    }

    public bool IsMittel
    {
        get => Selected == TextSize.Mittel;
        set => Choose(value, TextSize.Mittel);
    }

    public bool IsGross
    {
        get => Selected == TextSize.Gross;
        set => Choose(value, TextSize.Gross);
    }

    /// <summary>The factor of <paramref name="size"/>.</summary>
    public static double ScaleOf(TextSize size) => size switch
    {
        TextSize.Klein => 0.875,
        TextSize.Gross => 1.25,
        _ => 1.0,
    };

    partial void OnSelectedChanged(TextSize value) => _settings.Set(SettingsKey, value.ToString());

    private void Choose(bool isChosen, TextSize size)
    {
        if (isChosen)
        {
            Selected = size;
        }
    }
}
