using FwAssist.AppLogic.Helpers;
using FwAssist.Testing;

namespace FwAssist.Helpers.Motorsaege.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static MotorsaegeViewModel Page() =>
        Assert.IsType<MotorsaegeViewModel>(new MotorsaegeModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker())));

    [Fact]
    public void An_abbreviation_is_on_the_page_only_while_its_tab_is_chosen()
    {
        var page = Page();
        var kurz = Assert.Single(page.Abkuerzungen, a => a.Kurz == "HMS");

        page.IsModulD = true;
        Assert.True(kurz.IsAuf(page.AktuelleSeite));

        page.IsModulA = true;
        Assert.False(kurz.IsAuf(page.AktuelleSeite));
    }
}
