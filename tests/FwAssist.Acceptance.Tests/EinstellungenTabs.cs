using Avalonia.Controls;
using Avalonia.VisualTree;

namespace FwAssist.Acceptance.Tests;

/// <summary>
/// Einstellungen shows one section per tab (#247), so a walk over every page that looks at what is
/// on screen opens each tab in turn, or it would see ANZEIGE alone.
/// </summary>
internal static class EinstellungenTabs
{
    /// <summary>Opens Einstellungen and calls <paramref name="check"/> on each tab, with its name.</summary>
    public static void Visit(PhoneRender phone, Action<string> check)
    {
        ArgumentNullException.ThrowIfNull(phone);
        ArgumentNullException.ThrowIfNull(check);
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab") && r.IsVisible).ToList();
        Assert.Equal(4, tabs.Count);
        foreach (var tab in tabs)
        {
            tab.IsChecked = true;
            PhoneRender.Settle();
            check($"Einstellungen, {tab.Content}");
        }
    }
}
