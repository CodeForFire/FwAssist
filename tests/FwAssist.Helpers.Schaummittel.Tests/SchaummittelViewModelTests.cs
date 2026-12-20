using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Schaummittel.Tests;

public class SchaummittelViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    private static string? Line(SchaummittelViewModel vm, string label) =>
        vm.Results.SingleOrDefault(r => r.Label == label)?.Value;

    private SchaummittelViewModel FilledVorrat()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly) { IsVorrat = true };
        vm.Verschaeumungszahl.Text = "10";
        vm.SchaummittelVorrat.Text = "100";
        return vm;
    }

    private SchaummittelViewModel FilledRaum()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly) { IsRaum = true };
        vm.Verschaeumungszahl.Text = "10";
        vm.Laenge.Text = "10";
        vm.Breite.Text = "5";
        vm.Hoehe.Text = "3";
        return vm;
    }

    [Fact]
    public void Starts_on_the_room_at_three_percent_with_no_result()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly);

        Assert.True(vm.IsRaum);
        Assert.False(vm.IsVorrat);
        Assert.Equal("3", vm.Zumischrate.Text);
        Assert.Equal("0", vm.Zuschlag.Text);
        Assert.Empty(vm.Verschaeumungszahl.Text);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void Vorrat_shows_what_the_supplies_make()
    {
        var vm = FilledVorrat();

        Assert.True(vm.HasResults);
        Assert.Equal("33,3 m³", Line(vm, "Schaum"));
        Assert.Equal("3.333 l", Line(vm, "Gemisch"));
        Assert.Equal("100 l", Line(vm, "Schaummittel"));
        Assert.Equal("3.234 l", Line(vm, "Wasser"));
        Assert.Equal("Reicht bis das Schaummittel leer ist.", vm.ResultNote);
    }

    [Fact]
    public void Before_anything_is_typed_the_explanation_shows_the_rules_at_the_zumischrate_set() =>
        Assert.Equal(
            SchaumRechenweg.Raum(null, null, null, 0m, 3m, null),
            new SchaummittelViewModel(_settings, _deviceOnly).Rechenweg);

    [Fact]
    public void Every_vorrat_result_is_worked_through_in_the_explanation()
    {
        var vm = FilledVorrat();
        vm.WasserVorrat.Text = "2000";

        Assert.Equal(SchaumRechenweg.Vorrat(100m, 2000m, 3m, 10m), vm.Rechenweg);
        Assert.All(vm.Results, r => Assert.Contains(vm.Rechenweg, z => z.Contains($"= {r.Value}", StringComparison.Ordinal)));
    }

    [Fact]
    public void Every_raum_result_is_worked_through_in_the_explanation()
    {
        var vm = FilledRaum();
        vm.Zuschlag.Text = "10";

        Assert.Equal(SchaumRechenweg.Raum(10m, 5m, 3m, 10m, 3m, 10m), vm.Rechenweg);
        Assert.All(vm.Results, r => Assert.Contains(vm.Rechenweg, z => z.Contains($"= {r.Value}", StringComparison.Ordinal)));
    }

    [Fact]
    public void An_empty_zuschlag_is_explained_as_none_and_a_bad_one_by_its_name()
    {
        var vm = FilledRaum();

        vm.Zuschlag.Text = string.Empty;
        Assert.Equal("Schaum: 150,0 m³ × (100 % + 0 % Zuschlag) = 150,0 m³.", vm.Rechenweg[1]);

        vm.Zuschlag.Text = "abc";
        Assert.Equal("Schaum: 150,0 m³ × (100 % + Zuschlag), aufgerundet auf 0,1 m³.", vm.Rechenweg[1]);
    }

    [Fact]
    public void Switching_mode_switches_the_explanation()
    {
        var vm = FilledRaum();

        vm.IsVorrat = true;

        Assert.Equal(SchaumRechenweg.Vorrat(null, null, 3m, 10m), vm.Rechenweg);
    }

    [Fact]
    public void Vorrat_names_the_water_when_the_tank_runs_out_first()
    {
        var vm = FilledVorrat();

        vm.WasserVorrat.Text = "970";

        Assert.Equal("30 l", Line(vm, "Schaummittel"));
        Assert.Equal("Reicht bis das Wasser leer ist.", vm.ResultNote);
    }

    [Fact]
    public void Raum_shows_what_the_room_needs_and_names_the_zuschlag()
    {
        var vm = FilledRaum();

        Assert.Equal("150,0 m³", Line(vm, "Raum"));
        Assert.Equal("150,0 m³", Line(vm, "Schaum"));
        Assert.Equal("15.000 l", Line(vm, "Gemisch"));
        Assert.Equal("450 l", Line(vm, "Schaummittel"));
        Assert.Equal("14.550 l", Line(vm, "Wasser"));
        Assert.Equal("Mit 0 % Zuschlag für Verluste.", vm.ResultNote);
    }

    [Fact]
    public void A_zuschlag_raises_the_need_and_the_note_says_so()
    {
        var vm = FilledRaum();

        vm.Zuschlag.Text = "50";

        Assert.Equal("225,0 m³", Line(vm, "Schaum"));
        Assert.Equal("Mit 50 % Zuschlag für Verluste.", vm.ResultNote);
    }

    [Fact]
    public void An_empty_zuschlag_counts_as_none()
    {
        var vm = FilledRaum();

        vm.Zuschlag.Text = string.Empty;

        Assert.True(vm.HasResults);
        Assert.Equal("Mit 0 % Zuschlag für Verluste.", vm.ResultNote);
    }

    [Fact]
    public void A_decimal_comma_works()
    {
        var vm = FilledRaum();

        vm.Hoehe.Text = "2,5";

        Assert.Equal("125,0 m³", Line(vm, "Raum"));
    }

    [Fact]
    public void A_missing_field_shows_no_result_and_no_error()
    {
        var vm = FilledRaum();

        vm.Breite.Text = string.Empty;

        Assert.False(vm.HasResults);
        Assert.Null(vm.Breite.Error);
    }

    [Fact]
    public void Each_mode_needs_only_its_own_fields()
    {
        var vm = FilledRaum();

        vm.SchaummittelVorrat.Text = "kaputt";

        Assert.True(vm.HasResults);

        vm.IsRaum = false;

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void Switching_mode_recalculates()
    {
        var vm = FilledVorrat();
        vm.Laenge.Text = "1";
        vm.Breite.Text = "1";
        vm.Hoehe.Text = "1";

        vm.IsVorrat = false;

        Assert.True(vm.IsRaum);
        Assert.Equal("1,0 m³", Line(vm, "Raum"));
    }

    [Theory]
    [InlineData("abc", "Zahl eingeben.")]
    [InlineData("0", "Von 0,1 bis 50 % möglich.")]
    [InlineData("0,09", "Von 0,1 bis 50 % möglich.")]
    [InlineData("50,1", "Von 0,1 bis 50 % möglich.")]
    [InlineData("300", "Von 0,1 bis 50 % möglich.")]
    public void A_bad_zumischrate_says_why_and_shows_no_result(string text, string error)
    {
        var vm = FilledVorrat();

        vm.Zumischrate.Text = text;

        Assert.Equal(error, vm.Zumischrate.Error);
        Assert.False(vm.HasResults);
    }

    [Theory]
    [InlineData("0,1")]
    [InlineData("50")]
    public void The_ends_of_the_zumischrate_range_are_allowed(string text)
    {
        var vm = FilledVorrat();

        vm.Zumischrate.Text = text;

        Assert.Null(vm.Zumischrate.Error);
        Assert.True(vm.HasResults);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("1001")]
    public void A_bad_verschaeumungszahl_shows_no_result(string text)
    {
        var vm = FilledVorrat();

        vm.Verschaeumungszahl.Text = text;

        Assert.Equal("Von 1 bis 1.000 möglich.", vm.Verschaeumungszahl.Error);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void A_bad_optional_water_shows_no_result()
    {
        var vm = FilledVorrat();

        vm.WasserVorrat.Text = "abc";

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void A_bad_zuschlag_shows_no_result()
    {
        var vm = FilledRaum();

        vm.Zuschlag.Text = "501";

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void Correcting_a_bad_value_clears_its_error()
    {
        var vm = FilledVorrat();
        vm.Zumischrate.Text = "abc";

        vm.Zumischrate.Text = "3";

        Assert.Null(vm.Zumischrate.Error);
        Assert.True(vm.HasResults);
    }

    [Fact]
    public void A_bad_value_tells_the_view_to_show_the_error()
    {
        var vm = FilledVorrat();
        var changed = new List<string?>();
        vm.Zumischrate.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.Zumischrate.Text = "abc";

        Assert.Contains(nameof(vm.Zumischrate.Error), changed);
        Assert.Contains(nameof(vm.Zumischrate.IsValid), changed);
        Assert.False(vm.Zumischrate.IsValid);
    }

    [Fact]
    public void A_null_from_the_binding_reads_as_empty()
    {
        var vm = FilledVorrat();

        foreach (var field in new[]
        {
            vm.Zumischrate, vm.Verschaeumungszahl, vm.SchaummittelVorrat, vm.WasserVorrat,
            vm.Laenge, vm.Breite, vm.Hoehe, vm.Zuschlag,
        })
        {
            field.Text = null;

            Assert.Equal(string.Empty, field.Text);
            Assert.Null(field.Error);
        }

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void The_quick_buttons_fill_the_fields()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly);

        vm.SetZumischrateCommand.Execute("6");
        vm.SetVerschaeumungszahlCommand.Execute("75");

        Assert.Equal("6", vm.Zumischrate.Text);
        Assert.Equal("75", vm.Verschaeumungszahl.Text);
    }

    [Fact]
    public void One_keystroke_calculates_once()
    {
        var vm = FilledVorrat();
        var changes = 0;
        vm.PropertyChanged += (_, e) => changes += e.PropertyName == nameof(vm.Results) ? 1 : 0;

        vm.SchaummittelVorrat.Text = "200";

        Assert.Equal(1, changes);
    }

    [Fact]
    public void Reset_clears_the_amounts_and_keeps_the_foam_settings()
    {
        var vm = FilledRaum();
        vm.WasserVorrat.Text = "970";
        vm.SchaummittelVorrat.Text = "100";
        vm.Zuschlag.Text = "50";
        vm.Zumischrate.Text = "6";

        vm.ResetCommand.Execute(null);

        Assert.Empty(vm.Laenge.Text);
        Assert.Empty(vm.Breite.Text);
        Assert.Empty(vm.Hoehe.Text);
        Assert.Empty(vm.SchaummittelVorrat.Text);
        Assert.Empty(vm.WasserVorrat.Text);
        Assert.Equal("0", vm.Zuschlag.Text);
        Assert.Equal("6", vm.Zumischrate.Text);
        Assert.Equal("10", vm.Verschaeumungszahl.Text);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void Everything_typed_survives_a_process_death()
    {
        var before = FilledRaum();
        before.Zumischrate.Text = "6";
        before.Zuschlag.Text = "50";
        before.SchaummittelVorrat.Text = "100";
        before.WasserVorrat.Text = "970";

        var after = new SchaummittelViewModel(_settings, _deviceOnly);

        Assert.True(after.IsRaum);
        Assert.Equal("6", after.Zumischrate.Text);
        Assert.Equal("10", after.Verschaeumungszahl.Text);
        Assert.Equal("50", after.Zuschlag.Text);
        Assert.Equal("10", after.Laenge.Text);
        Assert.Equal("5", after.Breite.Text);
        Assert.Equal("3", after.Hoehe.Text);
        Assert.Equal("100", after.SchaummittelVorrat.Text);
        Assert.Equal("970", after.WasserVorrat.Text);
        Assert.Equal(before.Results, after.Results);
    }

    [Fact]
    public void Switching_mode_survives_a_process_death_in_both_directions()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly) { IsRaum = true };
        Assert.True(new SchaummittelViewModel(_settings, _deviceOnly).IsRaum);

        vm.IsRaum = false;

        Assert.False(new SchaummittelViewModel(_settings, _deviceOnly).IsRaum);
    }

    [Theory]
    [InlineData("False", false)]
    [InlineData("True", true)]
    [InlineData("kaputt", true)]
    public void A_mode_stored_before_the_rename_opens_the_same_mode(string stored, bool raum)
    {
        _settings.Set("schaummittel.raum", stored);

        var vm = new SchaummittelViewModel(_settings, _deviceOnly);

        Assert.Equal(raum, vm.IsRaum);
        Assert.Equal(!raum, vm.IsVorrat);
    }

    [Fact]
    public void A_corrupt_stored_value_shows_the_normal_error()
    {
        _settings.Set("schaummittel.zumischrate", "kaputt");

        var vm = new SchaummittelViewModel(_settings, _deviceOnly);

        Assert.Equal("kaputt", vm.Zumischrate.Text);
        Assert.Equal("Zahl eingeben.", vm.Zumischrate.Error);
    }

    [Fact]
    public void The_module_builds_a_page_that_works_without_a_settings_store()
    {
        var module = new SchaummittelModule();

        var page = module.CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker()));

        Assert.IsType<SchaummittelViewModel>(page);
        Assert.Equal("schaummittel", module.Id);
    }

    [Fact]
    public void The_module_keeps_its_values_in_the_store_it_is_given()
    {
        var page = (SchaummittelViewModel)new SchaummittelModule()
            .CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly));

        page.Verschaeumungszahl.Text = "75";

        Assert.Equal("75", _settings.Get("schaummittel.verschaeumungszahl"));
    }

    private sealed class NoTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => throw new NotSupportedException();
    }

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public void Typing_says_the_result_of_the_page_that_is_open()
    {
        var reader = new FakeScreenReader();
        var vm = Assert.IsType<SchaummittelViewModel>(new SchaummittelModule()
            .CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly, ScreenReader: reader)));
        vm.IsVorrat = true;
        vm.Zumischrate.Text = "3";
        vm.Verschaeumungszahl.Text = "10";
        vm.SchaummittelVorrat.Text = "60";
        reader.Said.Clear();

        vm.WasserVorrat.Text = "2000";

        var said = Assert.Single(reader.Said);
        Assert.Equal(string.Join(" ", vm.Results.Select(r => $"{r.Label} {r.Value}.")), said);
        Assert.NotEmpty(vm.Results);
    }

    [Fact]
    public void A_wrong_number_on_the_other_page_is_not_said()
    {
        var reader = new FakeScreenReader();
        var vm = new SchaummittelViewModel(_settings, _deviceOnly, reader) { IsRaum = true };
        vm.Laenge.Text = "abc";
        Assert.Equal([$"{vm.Laenge.Label}: Zahl eingeben."], reader.Said);
        reader.Said.Clear();

        vm.IsVorrat = true;
        vm.Zumischrate.Text = "3";

        Assert.DoesNotContain(reader.Said, text => text.Contains(vm.Laenge.Label, StringComparison.Ordinal));
    }

    // The amounts of both pages go with ZURÜCKSETZEN, so both come back (#129).
    [Fact]
    public void Zuruecksetzen_can_be_taken_back_on_both_pages_until_something_is_typed()
    {
        var vm = new SchaummittelViewModel(_settings, _deviceOnly) { IsRaum = true };
        vm.Verschaeumungszahl.Text = "75";
        vm.Laenge.Text = "10";
        vm.Breite.Text = "8";
        vm.Hoehe.Text = "3";
        vm.Zuschlag.Text = "20";
        vm.SchaummittelVorrat.Text = "200";
        vm.WasserVorrat.Text = "5000";
        var results = vm.Results;

        vm.ResetCommand.Execute(null);

        Assert.True(vm.Undo.CanUndo);
        Assert.Equal("0", vm.Zuschlag.Text);

        vm.Undo.UndoCommand.Execute(null);

        Assert.Equal(["10", "8", "3", "20", "200", "5000"], new[] { vm.Laenge.Text, vm.Breite.Text, vm.Hoehe.Text, vm.Zuschlag.Text, vm.SchaummittelVorrat.Text, vm.WasserVorrat.Text });
        Assert.Equal(results, vm.Results);
        Assert.False(vm.Undo.CanUndo);

        vm.ResetCommand.Execute(null);
        vm.SetZumischrateCommand.Execute("6");

        Assert.False(vm.Undo.CanUndo);
    }

    // What is measured at an Einsatz never goes into Android's backup: the module names the keys, the
    // shell moves an old value out of it at startup, a newer one on the phone wins, and what is typed
    // stays on the phone (#226, #237).
    [Fact]
    public void The_measurements_move_out_of_the_backup_and_stay_on_the_phone()
    {
        Assert.Equal(["schaummittel.schaummittel", "schaummittel.wasser", "schaummittel.laenge", "schaummittel.breite", "schaummittel.hoehe", "schaummittel.zuschlag"], SchaummittelViewModel.DeviceOnlyKeys);
        _settings.Set("schaummittel.schaummittel", "12");
        _settings.Set("schaummittel.zuschlag", "7");
        _deviceOnly.Set("schaummittel.zuschlag", "9");

        HelperSettingsMigration.MoveOutOfBackup(_settings, _deviceOnly, new SchaummittelModule().DeviceOnlyKeys);
        var vm = Assert.IsType<SchaummittelViewModel>(new SchaummittelModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly)));

        Assert.Equal("12", vm.SchaummittelVorrat.Text);
        Assert.Equal("9", vm.Zuschlag.Text);
        Assert.Equal("12", _deviceOnly.Get("schaummittel.schaummittel"));
        Assert.All(SchaummittelViewModel.DeviceOnlyKeys, key => Assert.True(string.IsNullOrEmpty(_settings.Get(key)), key));

        vm.Zuschlag.Text = "8";
        Assert.Equal("8", _deviceOnly.Get("schaummittel.zuschlag"));
        Assert.Equal(string.Empty, _settings.Get("schaummittel.zuschlag"));

        // The crew's own equipment may still go into the backup.
        vm.Zumischrate.Text = "5";
        Assert.Equal("5", _settings.Get("schaummittel.zumischrate"));
        Assert.Null(_deviceOnly.Get("schaummittel.zumischrate"));
    }
}
