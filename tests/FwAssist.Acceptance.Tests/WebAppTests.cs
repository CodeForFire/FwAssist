using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using FwAssist.Helpers.Stoppuhr;

namespace FwAssist.Acceptance.Tests;

// What the shared views show differently where the platform is a browser. The browser itself is
// tested in tests/web-offline.
public class WebAppTests
{
    private static List<Control> Visible(PhoneRender phone) =>
        phone.Window.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible).ToList();

    [AvaloniaFact]
    public void Einstellungen_has_a_status_tab_and_no_symbole_tab()
    {
        var phone = new PhoneRender(web: true);
        phone.Shell.Home.OpenSettingsCommand.Execute(null);
        PhoneRender.Settle();
        var tabs = Visible(phone).OfType<RadioButton>().Where(r => r.Classes.Contains("tab")).ToList();
        Assert.Equal(["ANZEIGE", "ÜBERSICHT", "KARTEN", "STATUS"], tabs.Select(t => t.Content));

        tabs[^1].IsChecked = true;
        PhoneRender.Settle();
        phone.Capture("web-einstellungen-status.png");
        var button = Visible(phone).OfType<Button>().Single(b => b.Name == "ShowStatus");
        Assert.True(button.Bounds.Height >= 48);
        button.Command?.Execute(null);

        Assert.Equal(1, phone.OfflineStatus.Shown);
    }

    [AvaloniaTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_stoppuhr_says_when_no_tone_comes_only_in_a_browser(bool web)
    {
        var phone = new PhoneRender(web: web);
        phone.Shell.Open(StoppuhrModule.HelperId);
        PhoneRender.Settle();
        phone.Capture(web ? "web-stoppuhr.png" : "stoppuhr.png");

        Assert.Equal(web, Visible(phone).OfType<TextBlock>().Any(t => t.Text == StoppuhrViewModel.TonNurVorneText));
    }
}
