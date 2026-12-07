using Avalonia.Styling;
using FwAssist.AppLogic.ViewModels;

namespace FwAssist.Ui.Theme;

/// <summary>What DARSTELLUNG in Einstellungen means to Avalonia.</summary>
public static class ThemeChoice
{
    /// <summary>
    /// The theme variant to ask for: <see cref="ThemeVariant.Default"/> follows the phone, the
    /// other two hold whatever the phone is set to.
    /// </summary>
    public static ThemeVariant VariantOf(AppTheme theme) => theme switch
    {
        AppTheme.Hell => ThemeVariant.Light,
        AppTheme.Dunkel => ThemeVariant.Dark,
        _ => ThemeVariant.Default,
    };
}
