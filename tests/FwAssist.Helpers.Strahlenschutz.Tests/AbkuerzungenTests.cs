using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Strahlenschutz.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static StrahlenschutzViewModel Page() =>
        new(new InMemoryHelperSettings(), new InMemoryHelperSettings());

    [Fact]
    public void An_abbreviation_is_on_the_page_only_while_its_tab_is_chosen()
    {
        var page = Page();
        var kurz = Assert.Single(page.Abkuerzungen, a => a.Kurz == "Gy");

        page.IsStrahlung = true;
        Assert.True(kurz.IsAuf(page.AktuelleSeite));

        page.IsEinsatz = true;
        Assert.False(kurz.IsAuf(page.AktuelleSeite));
    }
}
