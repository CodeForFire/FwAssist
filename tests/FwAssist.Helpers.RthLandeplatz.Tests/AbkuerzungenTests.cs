using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.RthLandeplatz.Tests;

// What the title bar's list of abbreviations takes from this helper (#280).
public class AbkuerzungenTests
{
    private static RthLandeplatzViewModel Page() =>
        new(new InMemoryHelperSettings());

    [Fact]
    public void The_page_on_screen_is_the_one_of_the_chosen_tab()
    {
        var page = Page();

        page.IsNacht = true;
        Assert.Equal(RthLandeplatzViewModel.NachtSeite, page.AktuelleSeite);

        page.IsTag = true;
        Assert.Equal(RthLandeplatzViewModel.TagSeite, page.AktuelleSeite);
        Assert.Contains(page.Abkuerzungen, a => a.Kurz == "TMO" && a.IsAuf(page.AktuelleSeite));
    }
}
