using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.Helpers.Schneelast.Tests;

public class SchneelastViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    private SchneelastViewModel Page(IScreenReader? screenReader = null) => new(_settings, _deviceOnly, screenReader);

    private static SchneelastViewModel Filled(SchneelastViewModel vm)
    {
        vm.Durchmesser.Text = "10";
        vm.Eis.Text = "1";
        vm.Neigung.Text = "20";
        vm.Grundflaeche.Text = "240";
        vm.Statik.Text = "1,5";
        vm.Probe1.Text = "0,62";
        vm.Probe2.Text = "0,70";
        vm.Probe3.Text = "0,81";
        vm.Hoehe.Text = "450";
        return vm;
    }

    private static string[] Shown(SchneelastViewModel vm) => [.. vm.Results.SelectMany(r => new[] { r.Label, r.Value })];

    [Fact]
    public void Starts_on_wiegen_without_a_result_and_with_the_rule()
    {
        var vm = Page();

        Assert.True(vm.IsWiegen);
        Assert.False(vm.IsEinsatz);
        Assert.False(vm.HasResults);
        Assert.False(vm.HasResultNote);
        Assert.Equal(SchneelastRechenweg.Schritte(new([])), vm.Rechenweg);
    }

    [Fact]
    public void Three_samples_show_the_mean_the_heaviest_the_roof_and_the_share_of_the_statik()
    {
        var vm = Filled(Page());

        Assert.Equal(
            [
                "Mittel aus 3 Proben", "107 kg/m²\n1,07 kN/m²",
                "Schwerste Probe", "121 kg/m²\n1,21 kN/m²",
                "Ganzes Dach", "25,7 t",
                "Mittel, Anteil an der Statik", "72 %",
                "Schwerste, Anteil an der Statik", "81 %",
            ],
            Shown(vm));
        Assert.True(vm.HasResults);
        Assert.False(vm.HasResultNote);
    }

    // The number a Kommandant passes on has to be explained on the same page (#103).
    [Fact]
    public void Every_result_appears_in_the_explanation()
    {
        var vm = Filled(Page());
        var text = string.Join('\n', vm.Rechenweg);

        Assert.All(vm.Results.SelectMany(r => r.Value.Split('\n')), v => Assert.Contains(v, text, StringComparison.Ordinal));
    }

    [Fact]
    public void One_sample_gives_a_result_and_asks_for_the_others()
    {
        var vm = Filled(Page());
        vm.Probe1.Text = string.Empty;
        vm.Probe3.Text = string.Empty;

        // 0,70 kg / 0,00785 m² = 90 kg/m², with the ice 99, × 1,07 = 106.
        Assert.Equal(
            ["Aus 1 Probe", "106 kg/m²\n1,06 kN/m²", "Ganzes Dach", "25,5 t", "Anteil an der Statik", "71 %"],
            Shown(vm));
        Assert.Equal("Erst 1 Probe. An 3 Stellen messen.", vm.ResultNote);
    }

    [Fact]
    public void Two_samples_are_still_one_short()
    {
        var vm = Filled(Page());
        vm.Probe3.Text = string.Empty;

        Assert.Equal("Mittel aus 2 Proben", vm.Results[0].Label);
        Assert.Equal("Erst 2 Proben. An 3 Stellen messen.", vm.ResultNote);
        Assert.True(vm.HasResultNote);
    }

    [Fact]
    public void Without_grundflaeche_and_statik_only_the_loads_are_shown()
    {
        var vm = Filled(Page());
        vm.Grundflaeche.Text = string.Empty;
        vm.Statik.Text = string.Empty;

        Assert.Equal(["Mittel aus 3 Proben", "Schwerste Probe"], vm.Results.Select(r => r.Label));
    }

    // Dropping what cannot be read would make the load too low without a word.
    [Fact]
    public void A_sample_or_ice_that_cannot_be_read_withholds_the_result()
    {
        var vm = Filled(Page());
        foreach (var field in new[] { vm.Probe1, vm.Probe2, vm.Probe3, vm.Eis })
        {
            var text = field.Text;
            field.Text = "101";
            Assert.False(vm.HasResults, field.Label);
            Assert.False(vm.HasResultNote);
            Assert.Contains("Schnee je m² Dachfläche: Gewicht / Öffnung.", vm.Rechenweg);

            field.Text = text;
            Assert.True(vm.HasResults, field.Label);
        }
    }

    [Fact]
    public void Each_field_names_its_range()
    {
        var vm = Page();
        var cases = new (NumberField Field, string Low, string High, string Bad)[]
        {
            (vm.Probe1, "0,01", "50", "50,1"),
            (vm.Probe2, "0,01", "50", "0"),
            (vm.Probe3, "0,01", "50", "0"),
            (vm.Durchmesser, "5", "50", "4,9"),
            (vm.Eis, "0", "100", "101"),
            (vm.Neigung, "0", "60", "60,1"),
            (vm.Grundflaeche, "1", "100000", "0"),
            (vm.Statik, "0,1", "50", "0"),
            (vm.Hoehe, "0", "1500", "1501"),
        };
        Assert.All(cases, c =>
        {
            c.Field.Text = c.Low;
            Assert.True(c.Field.IsValid, c.Field.Label);
            c.Field.Text = c.High;
            Assert.True(c.Field.IsValid, c.Field.Label);
            c.Field.Text = c.Bad;
            Assert.StartsWith("Von ", c.Field.Error, StringComparison.Ordinal);
        });
    }

    [Fact]
    public void What_is_typed_survives_a_process_death_and_only_the_pipe_goes_into_the_backup()
    {
        Filled(Page()).IsEinsatz = true;

        var vm = Page();
        Assert.True(vm.IsEinsatz);
        Assert.Equal(5, vm.Results.Count);
        Assert.Equal("10", _settings.Get("schneelast.durchmesser"));
        Assert.Null(_deviceOnly.Get("schneelast.durchmesser"));
        Assert.Equal(8, SchneelastViewModel.DeviceOnlyKeys.Count);
        Assert.All(SchneelastViewModel.DeviceOnlyKeys, key =>
        {
            Assert.False(string.IsNullOrEmpty(_deviceOnly.Get(key)), key);
            Assert.Null(_settings.Get(key));
        });
    }

    [Fact]
    public void An_unknown_stored_tab_falls_back_to_wiegen()
    {
        _settings.Set("schneelast.seite", "7");

        Assert.True(Page().IsWiegen);
    }

    [Fact]
    public void Unchecking_a_tab_changes_nothing()
    {
        var vm = Page();
        vm.IsWiegen = false;
        vm.IsEinsatz = false;
        Assert.Equal(SchneelastSeite.Wiegen, vm.Seite);

        vm.IsEinsatz = true;
        Assert.Equal(nameof(SchneelastSeite.Einsatz), vm.AktuelleSeite);
        vm.IsWiegen = true;
        Assert.True(vm.IsWiegen);
    }

    [Fact]
    public void Zuruecksetzen_clears_the_measurements_keeps_the_pipe_and_can_be_undone()
    {
        var vm = Filled(Page());

        vm.ResetCommand.Execute(null);
        Assert.False(vm.HasResults);
        Assert.Equal("10", vm.Durchmesser.Text);
        Assert.All(
            new[] { vm.Probe1, vm.Probe2, vm.Probe3, vm.Eis, vm.Neigung, vm.Grundflaeche, vm.Statik, vm.Hoehe },
            f => Assert.Equal(string.Empty, f.Text));
        Assert.True(vm.Undo.CanUndo);

        vm.Undo.UndoCommand.Execute(null);
        Assert.Equal("0,62", vm.Probe1.Text);
        Assert.Equal(5, vm.Results.Count);
    }

    [Fact]
    public void Typing_the_next_value_ends_the_offer_to_undo()
    {
        var vm = Filled(Page());
        vm.ResetCommand.Execute(null);

        vm.Probe1.Text = "1";

        Assert.False(vm.Undo.CanUndo);
    }

    private static void Choose(SchneelastViewModel vm, string zone) => vm.Zonen.Single(z => z.Zone.Name == zone).IsChosen = true;

    [Fact]
    public void Zone_height_and_pitch_show_what_todays_norm_requires()
    {
        var vm = Page();
        vm.Hoehe.Text = "450";
        vm.Neigung.Text = "20";
        Assert.False(vm.HasNormResults);

        Choose(vm, "2");

        Assert.Equal(new ResultLine("Auf dem Dach", "112 kg/m²\n1,12 kN/m²"), Assert.Single(vm.NormResults));
        Assert.True(vm.HasNormResults);
        Assert.Contains("112 kg/m²", string.Join('\n', vm.NormRechenweg), StringComparison.Ordinal);
        Assert.Contains("1,12 kN/m²", string.Join('\n', vm.NormRechenweg), StringComparison.Ordinal);
        Assert.False(vm.HasNormHinweis);
    }

    [Fact]
    public void The_estimate_stands_beside_the_measured_load_with_the_advice_to_ask_and_without_a_share()
    {
        var vm = Filled(Page());
        vm.Statik.Text = string.Empty;
        Assert.False(vm.HasNormHinweis);

        Choose(vm, "2");

        Assert.Equal(["Mittel aus 3 Proben", "Schwerste Probe", "Ganzes Dach", "Norm heute, geschätzt"], vm.Results.Select(r => r.Label));
        Assert.Equal("112 kg/m²\n1,12 kN/m²", vm.Results[^1].Value);
        Assert.True(vm.HasNormHinweis);
        Assert.Contains("Norm heute, geschätzt: 112 kg/m² = 1,12 kN/m², gerechnet unter ZONE.", vm.Rechenweg);

        vm.Probe1.Text = "x";
        Assert.False(vm.HasNormHinweis);
    }

    [Fact]
    public void A_roof_of_60_degrees_has_no_estimate_and_says_why()
    {
        var vm = Filled(Page());
        Choose(vm, "3");
        vm.Neigung.Text = "59";
        Assert.True(vm.HasNormResults);
        Assert.False(vm.IsZuSteil);

        vm.Neigung.Text = "60";
        Assert.False(vm.HasNormResults);
        Assert.False(vm.HasNormHinweis);
        Assert.True(vm.IsZuSteil);
    }

    [Fact]
    public void The_zone_is_kept_for_the_next_roof_and_the_next_start_and_the_height_is_not()
    {
        var vm = Filled(Page());
        Choose(vm, "1a");
        Choose(vm, "2a");
        vm.ResetCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Hoehe.Text);
        Assert.Equal("2a", _settings.Get("schneelast.zone"));
        Assert.Equal("Zone 2a", Assert.Single(Page().Zonen, z => z.IsChosen).Name);
    }

    [Fact]
    public void The_link_opens_the_dibts_page_with_the_zones()
    {
        var links = new FakeExternalLinks();
        var vm = new SchneelastViewModel(_settings, _deviceOnly, links: links);

        vm.OpenZonenlisteCommand.Execute(null);

        Assert.True(vm.HasLink);
        Assert.Equal(new Uri(SchneelastViewModel.ZonenlisteAdresse), Assert.Single(links.Opened));
        Assert.Equal(("https", "www.dibt.de"), (links.Opened[0].Scheme, links.Opened[0].Host));
        Assert.Null(vm.LinkError);
    }

    [Fact]
    public void A_link_that_does_not_open_says_so_until_it_does_or_the_tab_changes()
    {
        var links = new FakeExternalLinks { Refuse = true };
        var reader = new FakeScreenReader();
        var vm = new SchneelastViewModel(_settings, _deviceOnly, reader, links) { IsZone = true };

        vm.OpenZonenlisteCommand.Execute(null);
        Assert.Equal(SchneelastViewModel.LinkFehler, vm.LinkError);
        Assert.Equal(SchneelastViewModel.LinkFehler, Assert.Single(reader.Said));

        links.Refuse = false;
        vm.OpenZonenlisteCommand.Execute(null);
        Assert.Null(vm.LinkError);
        Assert.Single(reader.Said);

        links.Refuse = true;
        vm.OpenZonenlisteCommand.Execute(null);
        vm.IsWiegen = true;
        Assert.Null(vm.LinkError);
    }

    [Fact]
    public void Without_a_browser_service_there_is_no_link() => Assert.False(Page().HasLink);

    [Fact]
    public void An_unknown_stored_zone_chooses_none()
    {
        _settings.Set("schneelast.zone", "4");

        Assert.DoesNotContain(Page().Zonen, z => z.IsChosen);
    }

    [Fact]
    public void On_the_zone_tab_a_screen_reader_hears_the_estimate()
    {
        var reader = new FakeScreenReader();
        var vm = Filled(Page(reader));
        vm.IsZone = true;
        Assert.True(vm.IsRechner);
        Assert.False(vm.IsWiegen);

        Choose(vm, "2");

        Assert.Equal($"Auf dem Dach 112 kg/m², 1,12 kN/m². {SchneelastViewModel.ZoneRichtwert}", reader.Said[^1]);
        vm.IsEinsatz = true;
        Assert.False(vm.IsRechner);
    }

    [Fact]
    public void An_error_on_the_other_tab_does_not_silence_the_result()
    {
        var reader = new FakeScreenReader();
        var vm = Filled(Page(reader));
        vm.Probe1.Text = "101";
        vm.IsZone = true;
        Choose(vm, "2");
        Assert.Equal($"Auf dem Dach 112 kg/m², 1,12 kN/m². {SchneelastViewModel.ZoneRichtwert}", reader.Said[^1]);

        vm.Neigung.Text = "61";
        Assert.Equal("Dachneigung in °: Von 0 bis 60° möglich.", reader.Said[^1]);
        vm.Neigung.Text = "20";
        vm.Hoehe.Text = "1501";
        Assert.StartsWith("Höhe über dem Meer in m: ", reader.Said[^1], StringComparison.Ordinal);

        vm.IsWiegen = true;
        vm.Probe1.Text = "0,62";
        Assert.StartsWith("Mittel aus 3 Proben 107 kg/m²", reader.Said[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_screen_reader_hears_the_result_or_what_is_wrong()
    {
        var reader = new FakeScreenReader();
        var vm = Page(reader);
        vm.Durchmesser.Text = "10";
        vm.Neigung.Text = "0";
        Assert.Empty(reader.Said);

        vm.Probe1.Text = "0,785";
        Assert.Equal($"Aus 1 Probe 100 kg/m², 1,00 kN/m². {SchneelastViewModel.Richtwert}", reader.Said[^1]);

        vm.Neigung.Text = "70";
        Assert.Equal("Dachneigung in °: Von 0 bis 60° möglich.", reader.Said[^1]);
    }

    [Fact]
    public void A_screen_reader_hears_the_advice_on_the_norm_only_with_its_estimate()
    {
        var reader = new FakeScreenReader();
        var vm = Filled(Page(reader));
        Assert.DoesNotContain(SchneelastViewModel.NormHinweis, reader.Said[^1], StringComparison.Ordinal);

        Choose(vm, "2");

        Assert.EndsWith($"Norm heute, geschätzt 112 kg/m², 1,12 kN/m². {SchneelastViewModel.NormHinweis} {SchneelastViewModel.Richtwert}", reader.Said[^1], StringComparison.Ordinal);
    }

    // The two stores swapped would put Einsatz data into the backup.
    [Fact]
    public void The_module_keeps_the_measurements_in_the_device_only_store()
    {
        var services = new HelperServices(TimeProvider.System, new ManualTicker(), _settings, DeviceOnlySettings: _deviceOnly);
        Filled(Assert.IsType<SchneelastViewModel>(new SchneelastModule().CreateViewModel(services)));

        Assert.Equal("0,62", _deviceOnly.Get("schneelast.probe1"));
        Assert.Null(_settings.Get("schneelast.probe1"));
        Assert.Equal("10", _settings.Get("schneelast.durchmesser"));
    }

    [Fact]
    public void The_module_offers_the_page_under_thl()
    {
        var module = new SchneelastModule();

        Assert.Equal("schneelast", module.Id);
        Assert.Equal(HelperCategory.Thl, module.Category);
        Assert.Same(SchneelastViewModel.DeviceOnlyKeys, module.DeviceOnlyKeys);
    }
}
