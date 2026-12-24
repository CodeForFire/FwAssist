using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

public class WasserfoerderungViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    private static string? Line(WasserfoerderungViewModel vm, string label) =>
        vm.Results.SingleOrDefault(r => r.Label == label)?.Value;

    private WasserfoerderungViewModel Filled()
    {
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly);
        vm.Strecke.Text = "1260";
        vm.Steigung.Text = "43,2";
        return vm;
    }

    [Fact]
    public void Starts_at_800_litres_and_8_bar_with_the_rules_and_no_result()
    {
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly);

        Assert.Equal("800", vm.Foerderstrom.Text);
        Assert.Equal("8", vm.Ausgangsdruck.Text);
        Assert.Equal("0,5", vm.Reserve.Text);
        Assert.Empty(vm.Strecke.Text);
        Assert.Empty(vm.Steigung.Text);
        Assert.Empty(vm.Gefaelle.Text);
        Assert.False(vm.HasResults);
        Assert.Empty(vm.ResultNote);
        Assert.Equal(WasserfoerderungRechenweg.Foerderstrecke(null, 0m, 0m, 800m, 8m, 0.5m), vm.Rechenweg);
    }

    [Fact]
    public void Shows_the_druckverlust_the_pumps_and_the_distance_between_them()
    {
        var vm = Filled();

        Assert.True(vm.HasResults);
        Assert.Equal(["Druckverlust", "Pumpen", "Pumpenabstand"], vm.Results.Select(r => r.Label));
        Assert.Equal("19,44 bar", Line(vm, "Druckverlust"));
        Assert.Equal("4", Line(vm, "Pumpen"));
        Assert.Equal("380 m", Line(vm, "Pumpenabstand"));
        Assert.Equal(
            "Eine Pumpe an der Wasserentnahme, 3 als Verstärkerpumpe im Pumpenabstand. "
                + "Die Pumpe an der Einsatzstelle kommt dazu.",
            vm.ResultNote);
    }

    [Fact]
    public void A_short_way_takes_the_one_pump_at_the_wasserentnahme()
    {
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly);

        vm.Strecke.Text = "400";

        Assert.Equal("4,80 bar", Line(vm, "Druckverlust"));
        Assert.Equal("1", Line(vm, "Pumpen"));
        Assert.Equal("400 m", Line(vm, "Pumpenabstand"));
        Assert.Equal(
            "Eine Pumpe an der Wasserentnahme reicht. Die Pumpe an der Einsatzstelle kommt dazu.",
            vm.ResultNote);
    }

    [Fact]
    public void A_way_too_steep_shows_the_druckverlust_and_says_why_there_are_no_pumps()
    {
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly);

        vm.Strecke.Text = "100";
        vm.Steigung.Text = "1000";

        Assert.Equal(["Druckverlust"], vm.Results.Select(r => r.Label));
        Assert.Equal("101,20 bar", Line(vm, "Druckverlust"));
        Assert.Equal(WasserfoerderungViewModel.ZuSteil, vm.ResultNote);
    }

    // Every figure on screen stands in the explanation, as the result of its step (#103).
    [Theory]
    [InlineData("1260", "43,2", "", "800", "8")]
    [InlineData("5000", "", "", "1200", "10")]
    [InlineData("3333", "77", "12,5", "650", "8")]
    [InlineData("1000", "", "20", "800", "8")]
    public void Every_result_is_worked_through_in_the_explanation(
        string strecke, string steigung, string gefaelle, string foerderstrom, string ausgangsdruck)
    {
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly);
        vm.Strecke.Text = strecke;
        vm.Steigung.Text = steigung;
        vm.Gefaelle.Text = gefaelle;
        vm.Foerderstrom.Text = foerderstrom;
        vm.Ausgangsdruck.Text = ausgangsdruck;

        Assert.Equal(3, vm.Results.Count);
        Assert.All(vm.Results, r => Assert.Contains(vm.Rechenweg, z => z.Contains($"= {r.Value}", StringComparison.Ordinal)));
    }

    [Fact]
    public void The_explanation_follows_what_is_typed()
    {
        var vm = Filled();
        vm.Gefaelle.Text = "3";
        vm.Foerderstrom.Text = "1000";
        vm.Ausgangsdruck.Text = "10";

        Assert.Equal(WasserfoerderungRechenweg.Foerderstrecke(1260m, 43.2m, 3m, 1000m, 10m, 0.5m), vm.Rechenweg);
    }

    [Fact]
    public void An_empty_height_counts_as_none_and_a_bad_one_takes_the_result_away()
    {
        var vm = Filled();

        vm.Steigung.Text = string.Empty;
        Assert.Equal("15,12 bar", Line(vm, "Druckverlust"));
        Assert.Contains("Höhe: (0 m Steigung − 0 m Gefälle) ÷ 10 m je bar = 0,00 bar.", vm.Rechenweg);

        vm.Steigung.Text = "abc";
        Assert.False(vm.HasResults);
        Assert.Empty(vm.ResultNote);
        Assert.Contains("Höhe: (Steigung − 0 m Gefälle) ÷ 10 m je bar, aufgerundet auf 0,01 bar.", vm.Rechenweg);

        vm.Steigung.Text = "5";
        vm.Gefaelle.Text = "2001";
        Assert.False(vm.HasResults);
        Assert.Equal("Von 0 bis 2.000 m möglich.", vm.Gefaelle.Error);
    }

    // The Reserve is the app's own assumption: the user can take it away and gets the source's figures.
    [Fact]
    public void Without_a_reserve_the_whole_available_pressure_is_used()
    {
        var vm = Filled();

        vm.Reserve.Text = "0";
        Assert.Equal("3", Line(vm, "Pumpen"));
        Assert.Equal("420 m", Line(vm, "Pumpenabstand"));

        vm.Reserve.Text = string.Empty;
        Assert.Equal("3", Line(vm, "Pumpen"));
        Assert.Contains(vm.Rechenweg, z => z.Contains("− 0 bar Reserve = 6,5 bar.", StringComparison.Ordinal));
    }

    [Fact]
    public void A_bad_reserve_says_so_and_shows_no_result()
    {
        var vm = Filled();

        vm.Reserve.Text = "2,1";
        Assert.Equal("Von 0 bis 2 bar möglich.", vm.Reserve.Error);
        Assert.False(vm.HasResults);

        vm.Reserve.Text = "2";
        Assert.True(vm.HasResults);
        Assert.Contains(vm.Rechenweg, z => z.Contains("− 2 bar Reserve = 4,5 bar.", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("19")]
    [InlineData("20001")]
    public void A_foerderstrecke_out_of_range_says_so_and_shows_no_result(string strecke)
    {
        var vm = Filled();

        vm.Strecke.Text = strecke;

        Assert.Equal("Von 20 bis 20.000 m möglich.", vm.Strecke.Error);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void A_foerderstrom_above_the_table_says_so_and_shows_no_result()
    {
        var vm = Filled();

        vm.Foerderstrom.Text = "1201";

        Assert.Equal("Von 1 bis 1.200 l/min je B-Leitung möglich.", vm.Foerderstrom.Error);
        Assert.False(vm.HasResults);

        vm.Foerderstrom.Text = "1200";
        Assert.True(vm.Foerderstrom.IsValid);
        Assert.Equal("7", Line(vm, "Pumpen"));
    }

    [Theory]
    [InlineData("3,9")]
    [InlineData("10,1")]
    public void An_ausgangsdruck_out_of_range_says_so_and_shows_no_result(string bar)
    {
        var vm = Filled();

        vm.Ausgangsdruck.Text = bar;

        Assert.Equal("Von 4 bis 10 bar möglich.", vm.Ausgangsdruck.Error);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void The_presets_fill_their_fields()
    {
        var vm = Filled();

        vm.SetFoerderstromCommand.Execute("600");
        vm.SetAusgangsdruckCommand.Execute("10");

        Assert.Equal("600", vm.Foerderstrom.Text);
        Assert.Equal("10", vm.Ausgangsdruck.Text);
        Assert.Equal("13,14 bar", Line(vm, "Druckverlust"));
        Assert.Equal("2", Line(vm, "Pumpen"));
        Assert.Equal("760 m", Line(vm, "Pumpenabstand"));
    }

    [Fact]
    public void Zuruecksetzen_clears_what_was_measured_and_keeps_the_pumps_and_rueckgaengig_brings_it_back()
    {
        var vm = Filled();
        vm.Gefaelle.Text = "3";
        vm.Foerderstrom.Text = "1000";
        vm.Ausgangsdruck.Text = "10";
        vm.Reserve.Text = "1";

        vm.ResetCommand.Execute(null);

        Assert.Empty(vm.Strecke.Text);
        Assert.Empty(vm.Steigung.Text);
        Assert.Empty(vm.Gefaelle.Text);
        Assert.Equal("1000", vm.Foerderstrom.Text);
        Assert.Equal("10", vm.Ausgangsdruck.Text);
        Assert.Equal("1", vm.Reserve.Text);
        Assert.False(vm.HasResults);
        Assert.True(vm.Undo.CanUndo);

        vm.Undo.UndoCommand.Execute(null);

        Assert.Equal("1260", vm.Strecke.Text);
        Assert.Equal("43,2", vm.Steigung.Text);
        Assert.Equal("3", vm.Gefaelle.Text);
        Assert.True(vm.HasResults);
    }

    [Fact]
    public void What_is_measured_stays_on_the_phone_and_the_equipment_may_be_backed_up()
    {
        var vm = Filled();
        vm.Gefaelle.Text = "3";
        vm.Foerderstrom.Text = "1000";
        vm.Ausgangsdruck.Text = "10";
        vm.Reserve.Text = "1";

        Assert.Equal(
            ["wasserfoerderung.strecke", "wasserfoerderung.steigung", "wasserfoerderung.gefaelle"],
            WasserfoerderungViewModel.DeviceOnlyKeys);
        Assert.Equal("1260", _deviceOnly.Get("wasserfoerderung.strecke"));
        Assert.Equal("43,2", _deviceOnly.Get("wasserfoerderung.steigung"));
        Assert.Equal("3", _deviceOnly.Get("wasserfoerderung.gefaelle"));
        Assert.Null(_settings.Get("wasserfoerderung.strecke"));
        Assert.Equal("1000", _settings.Get("wasserfoerderung.foerderstrom"));
        Assert.Equal("10", _settings.Get("wasserfoerderung.ausgangsdruck"));
        Assert.Equal("1", _settings.Get("wasserfoerderung.reserve"));
        Assert.Null(_deviceOnly.Get("wasserfoerderung.foerderstrom"));
    }

    [Fact]
    public void A_phone_killed_in_the_background_comes_back_with_everything_typed()
    {
        var first = Filled();
        first.Ausgangsdruck.Text = "10";

        var second = new WasserfoerderungViewModel(_settings, _deviceOnly);

        Assert.Equal("1260", second.Strecke.Text);
        Assert.Equal("43,2", second.Steigung.Text);
        Assert.Equal("10", second.Ausgangsdruck.Text);
        Assert.Equal(first.Results, second.Results);
    }

    [Fact]
    public void A_change_is_said_to_a_screen_reader_and_the_first_calculation_is_not()
    {
        var reader = new FakeScreenReader();
        var vm = new WasserfoerderungViewModel(_settings, _deviceOnly, reader);
        Assert.Empty(reader.Said);

        vm.Strecke.Text = "1260";

        Assert.Contains(reader.Said, s => s.Contains("Pumpen 3", StringComparison.Ordinal));
    }

    [Fact]
    public void The_module_names_the_helper_and_builds_a_page_that_works_without_a_settings_store()
    {
        var module = new WasserfoerderungModule();

        Assert.Equal("wasserfoerderung", module.Id);
        Assert.Equal("Wasserförderung", module.Title);
        Assert.Equal(HelperCategory.Brand, module.Category);
        Assert.NotEmpty(module.Summary);
        Assert.NotEmpty(module.IconPathData);
        Assert.Equal(WasserfoerderungViewModel.DeviceOnlyKeys, module.DeviceOnlyKeys);
        Assert.IsType<WasserfoerderungViewModel>(
            module.CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker())));
    }

    [Fact]
    public void The_module_keeps_its_values_in_the_stores_it_is_given_and_says_its_results()
    {
        var reader = new FakeScreenReader();
        var page = Assert.IsType<WasserfoerderungViewModel>(new WasserfoerderungModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly, ScreenReader: reader)));

        page.Strecke.Text = "1260";
        page.Ausgangsdruck.Text = "10";

        Assert.Equal("1260", _deviceOnly.Get("wasserfoerderung.strecke"));
        Assert.Equal("10", _settings.Get("wasserfoerderung.ausgangsdruck"));
        Assert.NotEmpty(reader.Said);
    }

    private sealed class NoTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => throw new NotSupportedException();
    }
}
