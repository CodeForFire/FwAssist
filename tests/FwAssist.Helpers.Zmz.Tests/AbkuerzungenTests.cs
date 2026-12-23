using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Zmz.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static ZmzViewModel Page() =>
        new(new InMemoryHelperSettings());

    [Fact]
    public void An_abbreviation_is_on_the_page_only_while_its_tab_is_chosen()
    {
        var page = Page();
        var kurz = Assert.Single(page.Abkuerzungen, a => a.Kurz == "INSARAG");

        page.IsSignale = true;
        Assert.True(kurz.IsAuf(page.AktuelleSeite));

        page.IsLagen = true;
        Assert.False(kurz.IsAuf(page.AktuelleSeite));
    }
}
