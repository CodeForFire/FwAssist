using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class EinstellungenTests
{
    private readonly InMemoryHelperSettings _speicher = new();

    [Fact]
    public void It_opens_with_one_b_line_800_litres_and_10_bar()
    {
        var auftrag = new EinstellungenViewModel(_speicher).Auftrag;

        Assert.Equal(Schlauchart.B, auftrag.Schlauch.Art);
        Assert.Equal((1, 800, 10m, 1.5m), (auftrag.Leitungen, auftrag.Foerderstrom, auftrag.Ausgangsdruck, auftrag.Eingangsdruck));
    }

    [Fact]
    public void Every_choice_is_kept_and_exactly_one_button_of_each_is_selected()
    {
        var seite = new EinstellungenViewModel(_speicher);
        seite.Schlaeuche[1].IsSelected = true;
        seite.Leitungszahlen[1].IsSelected = true;
        seite.Foerderstroeme[^1].IsSelected = true;
        seite.Druecke[1].IsSelected = true;
        seite.Eingangsdruck.Text = "2";

        var neu = new EinstellungenViewModel(_speicher);

        Assert.Equal(seite.Auftrag, neu.Auftrag);
        Assert.Equal(Schlauchart.A, neu.Auftrag.Schlauch.Art);
        Assert.Equal(2, neu.Auftrag.Leitungen);
        Assert.Equal(2m, neu.Auftrag.Eingangsdruck);
        Assert.All(new[] { seite, neu }, s =>
        {
            Assert.Single(s.Schlaeuche, w => w.IsSelected);
            Assert.Single(s.Leitungszahlen, w => w.IsSelected);
            Assert.Single(s.Foerderstroeme, w => w.IsSelected);
            Assert.Single(s.Druecke, w => w.IsSelected);
        });
    }

    [Fact]
    public void Every_combination_on_offer_can_be_calculated()
    {
        var seite = new EinstellungenViewModel(_speicher);
        for (var s = 0; s < 3; s++)
        {
            seite.Schlaeuche[s].IsSelected = true;
            for (var n = 0; n < Foerdervorgaben.HoechstensLeitungen; n++)
            {
                seite.Leitungszahlen[n].IsSelected = true;
                for (var l = 0; l < seite.Foerderstroeme.Count; l++)
                {
                    seite.Foerderstroeme[l].IsSelected = true;
                    Assert.Equal(seite.Foerderstroeme[l].Wert, seite.Auftrag.Foerderstrom);
                    Assert.True(seite.Auftrag.AbstandInDerEbene > 0);
                }
            }
        }
    }

    [Fact]
    public void A_wrong_eingangsdruck_calculates_with_the_minimum()
    {
        var seite = new EinstellungenViewModel(_speicher);

        seite.Eingangsdruck.Text = "0,2";

        Assert.NotNull(seite.Eingangsdruck.Error);
        Assert.Equal(Foerdervorgaben.Eingangsdruck, seite.Auftrag.Eingangsdruck);
    }

    [Fact]
    public void Damaged_settings_open_with_something_to_calculate_with()
    {
        _speicher.Set("wasserfoerderung.schlauch", "99");
        _speicher.Set("wasserfoerderung.leitungen", "77");
        _speicher.Set("wasserfoerderung.foerderstrom", "1");

        var auftrag = new EinstellungenViewModel(_speicher).Auftrag;

        Assert.Equal(Foerdervorgaben.HoechstensLeitungen, auftrag.Leitungen);
        Assert.True(auftrag.AbstandInDerEbene > 0);
    }

    [Fact]
    public void The_buttons_say_what_they_stand_for()
    {
        var seite = new EinstellungenViewModel(_speicher);

        Assert.Equal(("B", "75 mm", "B-Schlauch, 75 Millimeter"), (seite.Schlaeuche[0].Label, seite.Schlaeuche[0].Untertitel, seite.Schlaeuche[0].Name));
        Assert.Equal(["Eine Schlauchstrecke", "2 parallele Schlauchstrecken"], seite.Leitungszahlen.Take(2).Select(w => w.Name));
        Assert.False(seite.Leitungszahlen[0].HasUntertitel);
        Assert.True(seite.Druecke[0].HasUntertitel);
        Assert.Equal(["10 bar, Pumpe nach EN 1028-1", "8 bar, Pumpe nach DIN 14420"], seite.Druecke.Select(w => w.Name));
        Assert.Contains("800 Liter pro Minute", seite.Foerderstroeme.Select(w => w.Name));
        Assert.Equal("700\u00A0m", seite.AbstandText);
        Assert.Equal("8,5 bar verfügbar, 1,2 bar Reibungsverlust je 100 m. Bergauf stehen die Pumpen enger.", seite.AbstandErklaerung);
        Assert.Equal(WasserfoerderungRechenweg.Zeilen(seite.Auftrag, null), seite.Rechenweg);
        Assert.False(seite.HasHinweise);
    }

    [Fact]
    public void While_a_drive_is_recorded_nothing_can_be_changed()
    {
        var seite = new EinstellungenViewModel(_speicher);
        var vorher = seite.Auftrag;
        seite.IsFrei = false;

        seite.Druecke[1].IsSelected = true;

        Assert.True(seite.IsGesperrt);
        Assert.Equal(vorher, seite.Auftrag);
        Assert.Null(_speicher.Get("wasserfoerderung.ausgangsdruck"));
    }

    [Fact]
    public void A_choice_keeps_the_buttons_and_only_other_values_bring_new_ones()
    {
        var seite = new EinstellungenViewModel(_speicher);
        var (druecke, stroeme) = (seite.Druecke, seite.Foerderstroeme);

        seite.Druecke[1].IsSelected = true;
        Assert.Same(druecke, seite.Druecke);
        Assert.Same(stroeme, seite.Foerderstroeme);
        seite.Schlaeuche[^1].IsSelected = true;

        Assert.NotSame(stroeme, seite.Foerderstroeme);
        Assert.Equal(Foerdervorgaben.Foerderstroeme(seite.Auftrag.Schlauch, 1), seite.Foerderstroeme.Select(w => w.Wert));
    }
}
