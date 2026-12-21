using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Composition;

namespace FwAssist.Acceptance.Tests;

// SCHRIFTGRÖSSE and DARSTELLUNG were three fixed columns each: at GROSS with Android's font size
// raised on a narrow phone, "MITTEL" lost its L and "DUNKEL" its EL (#250). #200 fixed the same for
// the tab labels only, so this walks every radio button on every page and tab.
public class RadioLabelTests
{
    [AvaloniaFact]
    public void At_the_largest_text_on_a_320_dp_phone_no_radio_button_label_is_cut_off()
    {
        var phone = new PhoneRender();
        phone.Window.Width = 320;
        phone.Shell.TextSize.Selected = TextSize.Gross;
        phone.Shell.TextSize.SystemScale = 2.0;
        PhoneRender.Settle();
        var problems = new List<string>();

        foreach (var module in CompositionRoot.Modules)
        {
            phone.Shell.Open(module.Id);
            PhoneRender.Settle();
            var tabs = phone.Window.GetVisualDescendants().OfType<RadioButton>().Where(r => r.Classes.Contains("tab")).ToList();
            if (tabs.Count == 0)
            {
                problems.AddRange(Cut(phone.Window).Select(p => $"{module.Title}: {p}"));
            }

            foreach (var tab in tabs)
            {
                tab.IsChecked = true;
                PhoneRender.Settle();
                problems.AddRange(Cut(phone.Window).Select(p => $"{module.Title}, {tab.Content}: {p}"));
            }

            tabs.FirstOrDefault()?.IsChecked = true;
            phone.Shell.GoHome();
        }

        EinstellungenTabs.Visit(phone, page => problems.AddRange(Cut(phone.Window).Select(p => $"{page}: {p}")));
        phone.Capture("radio-320-200-einstellungen.png");

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems.Distinct()));
    }

    // Every label of a radio button on screen that needs more room than it has, across or down.
    private static IEnumerable<string> Cut(Window window) =>
        window.GetVisualDescendants().OfType<RadioButton>()
            .Where(r => r.IsEffectivelyVisible)
            .SelectMany(r => r.GetVisualDescendants().OfType<TextBlock>())
            .Where(t => t.IsEffectivelyVisible
                && (t.TextLayout.WidthIncludingTrailingWhitespace > t.Bounds.Width + 0.5
                    || t.TextLayout.Height > t.Bounds.Height + 0.5))
            .Select(t => $"{t.Text} needs {t.TextLayout.WidthIncludingTrailingWhitespace:0} x {t.TextLayout.Height:0} but has {t.Bounds.Width:0} x {t.Bounds.Height:0}");
}
