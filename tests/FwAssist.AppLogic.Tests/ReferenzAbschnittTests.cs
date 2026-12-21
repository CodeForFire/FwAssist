using FwAssist.AppLogic.Referenz;

namespace FwAssist.AppLogic.Tests;

public class ReferenzAbschnittTests
{
    private static readonly ReferenzZeile[] Zeilen = [new("1 mSv", "Aus- und Fortbildung")];

    [Fact]
    public void A_section_without_notes_or_drawing_shows_neither()
    {
        var abschnitt = new ReferenzAbschnitt("REFERENZWERTE", Zeilen, [], "Quelle: FwDV 500");

        Assert.False(abschnitt.HasHinweise);
        Assert.False(abschnitt.HasZeichnung);
        Assert.Null(abschnitt.Zeichnung);
    }

    [Fact]
    public void A_section_with_one_note_and_a_drawing_shows_both()
    {
        var zeichnung = new ReferenzZeichnung("Rigging", "Seil am Baum");
        var abschnitt = new ReferenzAbschnitt("RIGGING", Zeilen, ["Ein Hinweis"], "Quelle: DGUV", zeichnung);

        Assert.True(abschnitt.HasHinweise);
        Assert.True(abschnitt.HasZeichnung);
        Assert.Equal(zeichnung, abschnitt.Zeichnung);
    }

    [Fact]
    public void A_bullet_line_has_the_dot_as_its_key()
    {
        Assert.Equal("•", ReferenzZeile.Punkt);
        Assert.Equal(new ReferenzZeile("•", "Risse"), ReferenzZeile.Bullet("Risse"));
    }

    [Fact]
    public void A_bullet_line_needs_a_text()
    {
        // The null is the point of the test: it is what a caller without nullable checks could pass.
#pragma warning disable CS8625
        Assert.Throws<ArgumentNullException>(() => ReferenzZeile.Bullet(null));
#pragma warning restore CS8625
    }
}
