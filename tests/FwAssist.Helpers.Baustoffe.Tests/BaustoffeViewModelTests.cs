using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Baustoffe.Tests;

public class BaustoffeViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    private static bool[] Tabs(BaustoffeViewModel vm) => [vm.IsHolz, vm.IsStahl, vm.IsBeton, vm.IsMauerwerk];

    private static bool[] Woods(BaustoffeViewModel vm) => [vm.IsVollholz, vm.IsBrettschichtholz, vm.IsLaubholz];

    private static bool[] Sides(BaustoffeViewModel vm) => [vm.IsUntenUndSeiten, vm.IsAlleSeiten, vm.IsEineSeite];

    private static string[] Shown(BaustoffeViewModel vm) => [.. vm.Results.SelectMany(r => new[] { r.Label, r.Value })];

    private static BaustoffeViewModel Beam(BaustoffeViewModel vm)
    {
        vm.Breite.Text = "14";
        vm.Hoehe.Text = "24";
        vm.Brenndauer.Text = "30";
        return vm;
    }

    [Fact]
    public void Starts_on_holz_with_vollholz_burning_from_below_and_the_sides()
    {
        var vm = new BaustoffeViewModel(_settings, _deviceOnly);

        Assert.Equal([true, false, false, false], Tabs(vm));
        Assert.Equal([true, false, false], Woods(vm));
        Assert.Equal([true, false, false], Sides(vm));
        Assert.Same(Baustoffinhalte.Holz, vm.Abschnitte);
        Assert.False(vm.HasResults);
        Assert.Equal(string.Empty, vm.ResultHeading);
        Assert.Null(vm.Zeichnung);
        Assert.Equal(9, vm.Rechenweg.Count);
        Assert.Equal("Vollholz aus Nadelholz", vm.HolzartText);
        Assert.Equal(BaustoffeRechenweg.Name(Brandseiten.UntenUndSeiten), vm.BrandseitenText);
    }

    [Fact]
    public void Each_tab_shows_only_its_own_sections()
    {
        var vm = new BaustoffeViewModel(_settings, _deviceOnly) { IsStahl = true };
        Assert.Equal([false, true, false, false], Tabs(vm));
        Assert.Same(Baustoffinhalte.Stahl, vm.Abschnitte);

        vm.IsBeton = true;
        Assert.Equal([false, false, true, false], Tabs(vm));
        Assert.Same(Baustoffinhalte.Beton, vm.Abschnitte);

        vm.IsMauerwerk = true;
        Assert.Equal([false, false, false, true], Tabs(vm));
        Assert.Same(Baustoffinhalte.Mauerwerk, vm.Abschnitte);

        vm.IsHolz = true;
        Assert.Equal([true, false, false, false], Tabs(vm));
    }

    // A RadioButton writes false to the one it leaves: that must not move anything.
    [Fact]
    public void Unchecking_a_choice_changes_nothing()
    {
        var vm = new BaustoffeViewModel(_settings, _deviceOnly)
        {
            IsHolz = false,
            IsStahl = false,
            IsBeton = false,
            IsMauerwerk = false,
            IsVollholz = false,
            IsBrettschichtholz = false,
            IsLaubholz = false,
            IsUntenUndSeiten = false,
            IsAlleSeiten = false,
            IsEineSeite = false,
        };

        Assert.Equal(BaustoffeSeite.Holz, vm.Seite);
        Assert.Equal(Holzart.Vollholz, vm.Holzart);
        Assert.Equal(Brandseiten.UntenUndSeiten, vm.Brandseiten);
    }

    [Fact]
    public void A_beam_shows_its_results_under_the_time_they_hold_for()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));

        Assert.True(vm.HasResults);
        Assert.Equal("NACH 30 MINUTEN BRAND", vm.ResultHeading);
        Assert.Equal(
            ["Abbrandtiefe", "2,4 cm", "Mit durchwärmter Schicht", "3,1 cm", "Restquerschnitt", "7,8 × 20,9 cm", "Restfläche", "48 %", "Rest-Biegewiderstand", "42 %"],
            Shown(vm));
        Assert.Equal(string.Empty, vm.ResultNote);
        Assert.False(vm.HasResultNote);
        Assert.NotNull(vm.Zeichnung);
        Assert.Equal("verkohlt, 2,4 cm", vm.LegendeVerkohlt);
        Assert.Equal("durchwärmt, 0,7 cm", vm.LegendeDurchwaermt);
        Assert.Equal("Querschnitt 14 × 24 cm, davon trägt noch 7,8 × 20,9 cm", vm.ZeichnungName);
        Assert.Contains("Abbrand: 0,8 mm/min × 30 min = 24 mm = 2,4 cm.", vm.Rechenweg);
    }

    [Fact]
    public void One_minute_is_said_in_the_singular()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.Brenndauer.Text = "1";

        Assert.Equal("NACH 1 MINUTE BRAND", vm.ResultHeading);
    }

    [Fact]
    public void A_column_has_no_rest_biegewiderstand_and_says_why()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.IsAlleSeiten = true;

        Assert.DoesNotContain("Rest-Biegewiderstand", Shown(vm));
        Assert.Equal(BaustoffeRechenweg.Name(Brandseiten.AlleSeiten), vm.BrandseitenText);
        Assert.Equal(BaustoffeViewModel.Stuetze, vm.ResultNote);
        Assert.True(vm.HasResultNote);
    }

    [Fact]
    public void A_member_burnt_through_shows_none_left()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.Brenndauer.Text = "120";

        Assert.Equal(
            ["Abbrandtiefe", "9,6 cm", "Mit durchwärmter Schicht", "10,3 cm", "Restquerschnitt", "keiner", "Restfläche", "0 %", "Rest-Biegewiderstand", "0 %"],
            Shown(vm));
        Assert.Equal(BaustoffeViewModel.Durchgebrannt, vm.ResultNote);
        Assert.Equal("Querschnitt 14 × 24 cm, nichts trägt mehr", vm.ZeichnungName);
    }

    [Fact]
    public void The_wood_changes_the_rate()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.IsLaubholz = true;
        Assert.Equal("1,7 cm", vm.Results[0].Value);

        vm.IsBrettschichtholz = true;
        Assert.Equal("2,1 cm", vm.Results[0].Value);
        Assert.Equal("Brettschichtholz aus Nadelholz", vm.HolzartText);
    }

    [Fact]
    public void A_missing_or_wrong_value_clears_the_results()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.Brenndauer.Text = "300";

        Assert.False(vm.HasResults);
        Assert.Equal(string.Empty, vm.ResultHeading);
        Assert.Equal(string.Empty, vm.ResultNote);
        Assert.Null(vm.Zeichnung);
        Assert.Equal(string.Empty, vm.ZeichnungName);
        Assert.Equal(string.Empty, vm.LegendeVerkohlt);
        Assert.Equal(string.Empty, vm.LegendeDurchwaermt);
        Assert.Equal("Von 1 bis 240 min möglich.", vm.Brenndauer.Error);
    }

    [Theory]
    [InlineData("0,5")]
    [InlineData("301")]
    public void A_measurement_outside_1_to_300_cm_is_refused(string text)
    {
        var vm = new BaustoffeViewModel(_settings, _deviceOnly);
        vm.Breite.Text = text;
        vm.Hoehe.Text = text;

        Assert.Equal("Von 1 bis 300 cm möglich.", vm.Breite.Error);
        Assert.Equal("Von 1 bis 300 cm möglich.", vm.Hoehe.Error);
    }

    [Fact]
    public void The_limits_themselves_are_allowed()
    {
        var vm = new BaustoffeViewModel(_settings, _deviceOnly);
        vm.Breite.Text = "1";
        vm.Hoehe.Text = "300";
        vm.Brenndauer.Text = "240";

        Assert.True(vm.Breite.IsValid);
        Assert.True(vm.Hoehe.IsValid);
        Assert.True(vm.Brenndauer.IsValid);
        vm.Brenndauer.Text = "1";
        Assert.True(vm.Brenndauer.IsValid);
    }

    [Fact]
    public void Everything_comes_back_after_a_process_death()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.IsLaubholz = true;
        vm.IsEineSeite = true;
        vm.IsBeton = true;

        var again = new BaustoffeViewModel(_settings, _deviceOnly);

        Assert.Equal(BaustoffeSeite.Beton, again.Seite);
        Assert.Equal(Holzart.Laubholz, again.Holzart);
        Assert.Equal(Brandseiten.EineSeite, again.Brandseiten);
        Assert.Equal("14", again.Breite.Text);
        Assert.Equal("24", again.Hoehe.Text);
        Assert.Equal("30", again.Brenndauer.Text);
        Assert.True(again.HasResults);
        Assert.Equal("Beton", _settings.Get("baustoffe.seite"));
        Assert.Equal("Laubholz", _settings.Get("baustoffe.holz"));
        Assert.Equal("EineSeite", _settings.Get("baustoffe.brandseiten"));
    }

    [Theory]
    [InlineData("Unsinn")]
    [InlineData("99")]
    public void Something_unreadable_stored_falls_back_to_the_start(string stored)
    {
        _settings.Set("baustoffe.seite", stored);
        _settings.Set("baustoffe.holz", stored);
        _settings.Set("baustoffe.brandseiten", stored);

        var vm = new BaustoffeViewModel(_settings, _deviceOnly);

        Assert.Equal(BaustoffeSeite.Holz, vm.Seite);
        Assert.Equal(Holzart.Vollholz, vm.Holzart);
        Assert.Equal(Brandseiten.UntenUndSeiten, vm.Brandseiten);
    }

    [Fact]
    public void Zuruecksetzen_clears_the_numbers_keeps_the_wood_and_can_be_undone()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.IsLaubholz = true;

        vm.ResetCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Breite.Text);
        Assert.Equal(string.Empty, vm.Hoehe.Text);
        Assert.Equal(string.Empty, vm.Brenndauer.Text);
        Assert.Equal(Holzart.Laubholz, vm.Holzart);
        Assert.False(vm.HasResults);
        Assert.True(vm.Undo.CanUndo);

        vm.Undo.UndoCommand.Execute(null);

        Assert.Equal("30", vm.Brenndauer.Text);
        Assert.True(vm.HasResults);
    }

    [Fact]
    public void Typing_after_zuruecksetzen_ends_the_undo()
    {
        var vm = Beam(new BaustoffeViewModel(_settings, _deviceOnly));
        vm.ResetCommand.Execute(null);

        vm.Breite.Text = "10";

        Assert.False(vm.Undo.CanUndo);
    }

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public void A_screen_reader_hears_the_time_and_the_results_once_they_change()
    {
        var reader = new FakeScreenReader();
        var vm = new BaustoffeViewModel(_settings, _deviceOnly, reader);
        Assert.Empty(reader.Said);

        Beam(vm);

        Assert.Equal(
            "NACH 30 MINUTEN BRAND. Abbrandtiefe 2,4 cm. Mit durchwärmter Schicht 3,1 cm. Restquerschnitt 7,8 × 20,9 cm. "
                + "Restfläche 48 %. Rest-Biegewiderstand 42 %.",
            reader.Said[^1]);

        vm.IsAlleSeiten = true;
        Assert.StartsWith("NACH 30 MINUTEN BRAND.", reader.Said[^1], StringComparison.Ordinal);
        Assert.DoesNotContain("Rest-Biegewiderstand", reader.Said[^1], StringComparison.Ordinal);
    }

    [Fact]
    public void A_screen_reader_hears_what_is_wrong_with_a_field()
    {
        var reader = new FakeScreenReader();
        var vm = new BaustoffeViewModel(_settings, _deviceOnly, reader);

        vm.Brenndauer.Text = "500";

        Assert.Equal("Brennt seit in min: Von 1 bis 240 min möglich.", reader.Said[^1]);
    }

    [Fact]
    public void Choosing_a_wood_before_any_number_says_nothing()
    {
        var reader = new FakeScreenReader();
        var vm = new BaustoffeViewModel(_settings, _deviceOnly, reader) { IsLaubholz = true, IsEineSeite = true, IsStahl = true };

        Assert.Empty(reader.Said);
        Assert.Equal(BaustoffeSeite.Stahl, vm.Seite);
    }

    [Fact]
    public void The_module_names_the_helper_and_builds_its_page()
    {
        var module = new BaustoffeModule();

        Assert.Equal("baustoffe", module.Id);
        Assert.Equal("Baustoffe im Brand", module.Title);
        Assert.Equal(HelperCategory.Brand, module.Category);
        Assert.False(string.IsNullOrWhiteSpace(module.Summary));
        Assert.StartsWith("F0 ", module.IconPathData, StringComparison.Ordinal);
        var kept = Assert.IsType<BaustoffeViewModel>(module.CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings, DeviceOnlySettings: _deviceOnly)));
        kept.Hoehe.Text = "24";
        Assert.Equal("24", _deviceOnly.Get("baustoffe.hoehe"));

        // Without a settings store the page still opens, with nothing kept.
        var page = Assert.IsType<BaustoffeViewModel>(module.CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker())));
        page.Breite.Text = "14";
        Assert.Null(_deviceOnly.Get("baustoffe.breite"));
    }

    // What is measured at an Einsatz never goes into Android's backup: the module names the keys, the
    // shell moves an old value out of it at startup, a newer one on the phone wins, and what is typed
    // stays on the phone (#226, #237).
    [Fact]
    public void The_measurements_move_out_of_the_backup_and_stay_on_the_phone()
    {
        Assert.Equal(["baustoffe.breite", "baustoffe.hoehe", "baustoffe.brenndauer"], BaustoffeViewModel.DeviceOnlyKeys);
        _settings.Set("baustoffe.breite", "12");
        _settings.Set("baustoffe.brenndauer", "7");
        _deviceOnly.Set("baustoffe.brenndauer", "9");

        HelperSettingsMigration.MoveOutOfBackup(_settings, _deviceOnly, new BaustoffeModule().DeviceOnlyKeys);
        var vm = Assert.IsType<BaustoffeViewModel>(new BaustoffeModule().CreateViewModel(
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings, DeviceOnlySettings: _deviceOnly)));

        Assert.Equal("12", vm.Breite.Text);
        Assert.Equal("9", vm.Brenndauer.Text);
        Assert.Equal("12", _deviceOnly.Get("baustoffe.breite"));
        Assert.All(BaustoffeViewModel.DeviceOnlyKeys, key => Assert.True(string.IsNullOrEmpty(_settings.Get(key)), key));

        vm.Brenndauer.Text = "8";
        Assert.Equal("8", _deviceOnly.Get("baustoffe.brenndauer"));
        Assert.Equal(string.Empty, _settings.Get("baustoffe.brenndauer"));
    }
}
