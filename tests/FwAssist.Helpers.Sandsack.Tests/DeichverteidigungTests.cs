using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Sandsack.Tests;

public class DeichverteidigungTests
{
    [Fact]
    public void The_dam_table_has_every_row_of_the_card()
    {
        Assert.Equal(
            [
                (1m, 0.5m, 1m, 1m, 30, 45),
                (1m, 1.0m, 2m, 3m, 120, 160),
                (1m, 1.5m, 4m, 6m, 260, 350),
                (1m, 2.0m, 7m, 9m, 450, 580),
                (5m, 0.5m, 3m, 4m, 160, 220),
                (5m, 1.0m, 10m, 13m, 600, 800),
                (5m, 1.5m, 21m, 28m, 1300, 1750),
                (5m, 2.0m, 35m, 48m, 2250, 2900),
                (100m, 0.5m, 55m, 70m, 3200, 4300),
                (100m, 1.0m, 190m, 260m, 11800, 15800),
                (100m, 1.5m, 420m, 560m, 25800, 34500),
                (100m, 2.0m, 700m, 930m, 45000, 57500),
            ],
            Sandsackvorgaben.Dammtabelle.Select(z =>
                (z.LaengeMeter, z.HoeheMeter, z.SandMinKubikmeter, z.SandMaxKubikmeter, z.SaeckeLaengs, z.SaeckeQuer)));
    }

    // What the RECHNER plans with is read off the table the DEICHVERTEIDIGUNG tab shows, so the two
    // tabs cannot drift apart.
    [Fact]
    public void Each_dam_stufe_is_the_largest_per_metre_figure_of_its_height_in_the_table()
    {
        foreach (var stufe in Sandsackvorgaben.Dammstufen)
        {
            var zeilen = Sandsackvorgaben.Dammtabelle.Where(z => z.HoeheMeter == stufe.HoeheMeter).ToList();

            Assert.Equal(3, zeilen.Count);
            Assert.Equal(zeilen.Max(z => z.SaeckeQuer / z.LaengeMeter), stufe.SaeckeJeMeter);
            Assert.Equal(zeilen.Max(z => z.SandMaxKubikmeter / z.LaengeMeter), stufe.SandKubikmeterJeMeter);
        }
    }

    [Fact]
    public void Every_lage_of_a_deichfusssicherung_adds_8_to_10_sacks_and_10_cm()
    {
        Assert.Equal([1, 2, 3, 4, 5], Sandsackvorgaben.Fusslagen.Select(l => l.Lagen));
        foreach (var lage in Sandsackvorgaben.Fusslagen)
        {
            Assert.Equal(lage.Lagen * 0.1m, lage.HoeheMeter);
            Assert.Equal(lage.Lagen * 8, lage.SaeckeMin);
            Assert.Equal(lage.Lagen * 10, lage.SaeckeMax);
        }
    }

    [Fact]
    public void A_table_row_reads_as_the_card_prints_it()
    {
        var eins = Sandsackvorgaben.Dammtabelle[0];
        var gross = Sandsackvorgaben.Dammtabelle[9];

        Assert.Equal(("1", "0,5", "1", "30", "45"), (eins.Laenge, eins.Hoehe, eins.Sand, eins.Laengs, eins.Quer));
        Assert.Equal(("100", "1,0", "190–260", "11.800", "15.800"), (gross.Laenge, gross.Hoehe, gross.Sand, gross.Laengs, gross.Quer));
        Assert.Equal(("5", "0,5", "40–50"), (Sandsackvorgaben.Fusslagen[4].Anzahl, Sandsackvorgaben.Fusslagen[4].Hoehe, Sandsackvorgaben.Fusslagen[4].Saecke));
    }

    [Fact]
    public void The_figures_the_rechner_shares_come_from_its_vorgaben()
    {
        Assert.Contains(new ResultLine("Je Helfer und Stunde", "40–60"), Deichverteidigung.SandsackWerte);
        Assert.Contains("40 bis 60 Säcke je Helfer und Stunde", Deichverteidigung.Leistung, StringComparison.Ordinal);
        Assert.Contains("b ≥ 2·h", Deichverteidigung.DammNormal, StringComparison.Ordinal);

        var sand = Assert.Single(Deichverteidigung.Materialien, m => m.Name == "Sand");
        Assert.Contains("Trocken 1.200–1.600 kg je m³, nass 2.000 kg je m³.", sand.Text, StringComparison.Ordinal);
    }

    [Fact]
    public void A_quellkade_of_80_cm_takes_800_to_1000_sacks()
    {
        Assert.Equal(new ResultLine("Säcke für 80 cm Höhe", "800–1.000"), Deichverteidigung.QuellkadeBedarf);
    }

    [Fact]
    public void Only_the_folie_is_marked_as_a_warning()
    {
        Assert.Equal(["Folie, wasserundurchlässig"], Deichverteidigung.Materialien.Where(m => m.Warnung).Select(m => m.Name));
    }

    // The helper works offline and names no supplier (#83).
    [Fact]
    public void No_text_names_a_web_address_or_a_supplier()
    {
        var texts = Deichverteidigung.Materialien.SelectMany(m => new[] { m.Name, m.Text })
            .Concat(Deichverteidigung.Begriffe)
            .Concat(Deichverteidigung.SandsackWerte.Select(w => w.Label + w.Value))
            .Concat(typeof(Deichverteidigung).GetFields().Where(f => f.IsLiteral).Select(f => f.GetRawConstantValue() as string ?? string.Empty));

        foreach (var text in texts)
        {
            Assert.DoesNotContain("www", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("Naue", text, StringComparison.Ordinal);
            Assert.DoesNotContain("pema", text, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public void The_tab_starts_on_the_rechner_with_every_section_folded()
    {
        var vm = new SandsackViewModel(new InMemoryHelperSettings(), new InMemoryHelperSettings());

        Assert.True(vm.IsRechner);
        Assert.False(vm.IsDeichverteidigung);
        Assert.False(vm.SandsackOffen || vm.DammOffen || vm.QuellkadeOffen || vm.DeichfussOffen || vm.AmDeichOffen || vm.MaterialOffen);
    }

    [Fact]
    public void The_chosen_tab_comes_back_after_the_process_was_killed()
    {
        var settings = new InMemoryHelperSettings();
        new SandsackViewModel(settings, new InMemoryHelperSettings()).IsDeichverteidigung = true;

        var again = new SandsackViewModel(settings, new InMemoryHelperSettings());

        Assert.True(again.IsDeichverteidigung);
        Assert.Equal("Deichverteidigung", settings.Get("sandsack.seite"));
    }

    [Fact]
    public void An_open_section_is_not_kept_across_a_new_page()
    {
        var settings = new InMemoryHelperSettings();
        var first = new SandsackViewModel(settings, new InMemoryHelperSettings()) { QuellkadeOffen = true };

        Assert.True(first.QuellkadeOffen);
        Assert.False(new SandsackViewModel(settings, new InMemoryHelperSettings()).QuellkadeOffen);
    }

    [Fact]
    public void A_stored_tab_that_is_no_tab_falls_back_to_the_rechner()
    {
        var settings = new InMemoryHelperSettings();
        settings.Set("sandsack.seite", "7");

        Assert.True(new SandsackViewModel(settings, new InMemoryHelperSettings()).IsRechner);
    }

    [Fact]
    public void A_tab_button_letting_go_does_not_change_the_tab()
    {
        var vm = new SandsackViewModel(new InMemoryHelperSettings(), new InMemoryHelperSettings()) { IsDeichverteidigung = true };

        vm.IsRechner = false;

        Assert.True(vm.IsDeichverteidigung);
    }
}
