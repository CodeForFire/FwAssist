using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Referenz;
using FwAssist.Testing;

namespace FwAssist.Helpers.Hydranten.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static HydrantenkarteViewModel Page() =>
        Assert.IsType<HydrantenkarteViewModel>(new HydrantenModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker())));

    [Fact]
    public void Every_abbreviation_is_on_the_one_page()
    {
        IMitAbkuerzungen page = Page();

        Assert.Null(page.AktuelleSeite);
        Assert.Contains(page.Abkuerzungen, a => a.Kurz == "DN");
        Assert.All(page.Abkuerzungen, a => Assert.True(a.IsAuf(page.AktuelleSeite), a.Kurz));
    }
}
