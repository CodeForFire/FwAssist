using FwAssist.AppLogic.Referenz;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Funkalphabet.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static FunkalphabetViewModel Page() =>
        new(new InMemoryHelperSettings());

    [Fact]
    public void Every_abbreviation_is_on_the_one_page()
    {
        IMitAbkuerzungen page = Page();

        Assert.Null(page.AktuelleSeite);
        Assert.Contains(page.Abkuerzungen, a => a.Kurz == "BOS");
        Assert.All(page.Abkuerzungen, a => Assert.True(a.IsAuf(page.AktuelleSeite), a.Kurz));
    }
}
