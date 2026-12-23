using FwAssist.AppLogic.Helpers;
using FwAssist.Testing;

namespace FwAssist.Helpers.Erstmassnahmen.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static ErstmassnahmenViewModel Page() =>
        Assert.IsType<ErstmassnahmenViewModel>(new ErstmassnahmenModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker())));

    [Fact]
    public void An_abbreviation_is_on_the_page_only_while_its_tab_is_chosen()
    {
        var page = Page();
        var kurz = Assert.Single(page.Abkuerzungen, a => a.Kurz == "UEG");

        page.IsAbsperren = true;
        Assert.True(kurz.IsAuf(page.AktuelleSeite));

        page.IsGams = true;
        Assert.False(kurz.IsAuf(page.AktuelleSeite));
    }
}
