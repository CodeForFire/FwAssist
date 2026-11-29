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
/// It is the only text scale the app has. Avalonia does not apply Android's own font scale, so
/// nothing multiplies this choice a second time.
/// </para>
/// </summary>
public sealed partial class TextSizeSection : ObservableObject
{
    /// <summary>The settings key. It belongs to the shell, not a helper, so it starts with <c>shell</c>.</summary>
    public const string SettingsKey = "shell.textsize";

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

    /// <summary>What every type size is multiplied by: 1 at <see cref="TextSize.Mittel"/>, today's size.</summary>
    public double Scale => ScaleOf(Selected);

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
