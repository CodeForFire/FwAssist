using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.ViewModels;
using FwAssist.Testing;

namespace FwAssist.Helpers.Sandsack.Tests;

public class SandsackViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    [Fact]
    public void A_new_page_has_nothing_to_show()
    {
        var vm = Page();

        Assert.False(vm.HasResults);
        Assert.Equal(string.Empty, vm.Laenge.Text);
        Assert.Equal(string.Empty, vm.Hoehe.Text);
        Assert.Equal(string.Empty, vm.Helfer.Text);
    }

    [Fact]
    public void Length_and_height_give_sacks_and_sand()
    {
        var vm = Page();

        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";

        Assert.Equal(
            [("Sandsäcke", "16.000"), ("Sand", "300,0 m³"), ("Sand, nass", "600,0 t")],
            Lines(vm));
    }

    [Fact]
    public void Helfer_add_the_working_time()
    {
        var vm = Page();

        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";
        vm.Helfer.Text = "10";

        Assert.Equal(("Arbeitszeit", "80 h"), Lines(vm)[^1]);
    }

    [Fact]
    public void A_time_with_minutes_shows_them()
    {
        var vm = Page();

        vm.Laenge.Text = "10";
        vm.Hoehe.Text = "0,5";
        vm.Helfer.Text = "4";

        // 450 sacks, twice at 40 an hour, by 4 Helfer: 5,625 h, so 5 h 45 min.
        Assert.Equal(("Arbeitszeit", "5 h 45 min"), Lines(vm)[^1]);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Sacks_need_both_length_and_height(bool clearLaenge)
    {
        var vm = Page();
        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";

        (clearLaenge ? vm.Laenge : vm.Hoehe).Text = string.Empty;

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void The_hint_names_the_row_used_and_the_base()
    {
        var vm = Page();

        vm.Hoehe.Text = "0,8";

        Assert.StartsWith("Gerechnet für 1,0 m Höhe. Basisbreite mindestens 1,6 m.", vm.Hinweis, StringComparison.Ordinal);
    }

    [Fact]
    public void Without_a_height_the_hint_still_says_how_to_build()
    {
        var vm = Page();

        Assert.StartsWith("Dichter Verbund", vm.Hinweis, StringComparison.Ordinal);
    }

    [Fact]
    public void A_new_page_explains_the_rules_before_anything_is_entered()
    {
        var vm = Page();

        Assert.Equal(SandsackRechenweg.Zeilen(null, null, null), vm.Rechenweg);
        Assert.Contains(vm.Rechenweg, z => z.Contains("40 Säcke je Helfer und Stunde", StringComparison.Ordinal));
    }

    [Fact]
    public void The_explanation_follows_what_is_typed()
    {
        var vm = Page();

        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";
        vm.Helfer.Text = "10";

        Assert.Equal(SandsackRechenweg.Zeilen(100m, 1m, 10m), vm.Rechenweg);
        Assert.Contains("Sandsäcke: 100 m × 160 je m = 16.000.", vm.Rechenweg);
    }

    [Fact]
    public void The_rate_of_work_is_explained_once_not_also_in_the_hint()
    {
        var vm = Page();

        vm.Hoehe.Text = "1";

        Assert.DoesNotContain("je Helfer und Stunde", vm.Hinweis, StringComparison.Ordinal);
    }

    [Fact]
    public void A_dam_above_two_metres_is_refused_with_its_range()
    {
        var vm = Page();

        vm.Hoehe.Text = "2,5";

        Assert.Equal("Von 0,1 bis 2,0 m möglich.", vm.Hoehe.Error);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void No_helfer_is_refused_with_its_range()
    {
        var vm = Page();

        vm.Helfer.Text = "0";

        Assert.Equal("Von 1 bis 1.000 möglich.", vm.Helfer.Error);
    }

    [Fact]
    public void Reset_clears_every_field()
    {
        var vm = Page();
        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";
        vm.Helfer.Text = "10";

        vm.ResetCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Laenge.Text);
        Assert.Equal(string.Empty, vm.Hoehe.Text);
        Assert.Equal(string.Empty, vm.Helfer.Text);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void The_values_come_back_after_the_process_was_killed()
    {
        var first = Page();
        first.Laenge.Text = "100";
        first.Hoehe.Text = "1";
        first.Helfer.Text = "10";

        var second = Page();

        Assert.Equal(Lines(first), Lines(second));
    }

    [Fact]
    public void The_module_keeps_its_values_in_the_store_it_is_given()
    {
        var page = (SandsackViewModel)new SandsackModule()
            .CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly));

        page.Laenge.Text = "25";

        Assert.Equal("25", _deviceOnly.Get("sandsack.laenge"));
    }

    [Fact]
    public void The_sources_are_named_on_screen() =>
        Assert.Contains("Taschenkarte Deichverteidigung", SandsackViewModel.Quellen, StringComparison.Ordinal);

    private static (string Label, string Value)[] Lines(SandsackViewModel vm) =>
        [.. vm.Results.Select(r => (r.Label, r.Value))];

    private SandsackViewModel Page() => new(_settings, _deviceOnly);

    private sealed class NoTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => throw new NotSupportedException();
    }

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public void Typing_a_number_says_the_result_and_opening_the_page_says_nothing()
    {
        var reader = new FakeScreenReader();
        _deviceOnly.Set("sandsack.hoehe", "1");
        var vm = new SandsackViewModel(_settings, _deviceOnly, reader);
        Assert.Empty(reader.Said);

        vm.Laenge.Text = "100";

        Assert.Equal(["Sandsäcke 16.000. Sand 300,0 m³. Sand, nass 600,0 t."], reader.Said);
    }

    [Fact]
    public void A_wrong_number_says_which_field_and_why()
    {
        var reader = new FakeScreenReader();
        var vm = new SandsackViewModel(_settings, _deviceOnly, reader);

        vm.Laenge.Text = "abc";

        Assert.Equal(["Länge des Damms in m: Zahl eingeben."], reader.Said);
    }

    [Fact]
    public void The_module_hands_on_the_screen_reader()
    {
        var reader = new FakeScreenReader();
        var vm = Assert.IsType<SandsackViewModel>(new SandsackModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly, ScreenReader: reader)));

        vm.Laenge.Text = "abc";

        Assert.Single(reader.Said);
    }

    // A glove on ZURÜCKSETZEN cost every number on the page (#129).
    [Fact]
    public void Zuruecksetzen_can_be_taken_back_until_the_next_number_is_typed()
    {
        var reader = new FakeScreenReader();
        var vm = new SandsackViewModel(_settings, _deviceOnly, reader);
        vm.Laenge.Text = "100";
        vm.Hoehe.Text = "1";
        vm.Helfer.Text = "20";
        var results = vm.Results;
        Assert.False(vm.Undo.CanUndo);

        vm.ResetCommand.Execute(null);

        Assert.False(vm.HasResults);
        Assert.True(vm.Undo.CanUndo);
        Assert.Equal(ResetUndo.ResetText, reader.Said[^1]);

        vm.Undo.UndoCommand.Execute(null);

        Assert.Equal("100", vm.Laenge.Text);
        Assert.Equal("1", vm.Hoehe.Text);
        Assert.Equal("20", vm.Helfer.Text);
        Assert.Equal(results, vm.Results);
        Assert.Equal("20", _deviceOnly.Get("sandsack.helfer"));
        Assert.False(vm.Undo.CanUndo);

        vm.ResetCommand.Execute(null);
        vm.Laenge.Text = "5";

        Assert.False(vm.Undo.CanUndo);
    }

    // What is measured at an Einsatz never goes into Android's backup: the module names the keys, the
    // shell moves an old value out of it at startup, a newer one on the phone wins, and what is typed
    // stays on the phone (#226, #237).
    [Fact]
    public void The_measurements_move_out_of_the_backup_and_stay_on_the_phone()
    {
        Assert.Equal(["sandsack.laenge", "sandsack.hoehe", "sandsack.helfer"], SandsackViewModel.DeviceOnlyKeys);
        _settings.Set("sandsack.laenge", "12");
        _settings.Set("sandsack.helfer", "7");
        _deviceOnly.Set("sandsack.helfer", "9");

        HelperSettingsMigration.MoveOutOfBackup(_settings, _deviceOnly, new SandsackModule().DeviceOnlyKeys);
        var vm = Assert.IsType<SandsackViewModel>(new SandsackModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly)));

        Assert.Equal("12", vm.Laenge.Text);
        Assert.Equal("9", vm.Helfer.Text);
        Assert.Equal("12", _deviceOnly.Get("sandsack.laenge"));
        Assert.All(SandsackViewModel.DeviceOnlyKeys, key => Assert.True(string.IsNullOrEmpty(_settings.Get(key)), key));

        vm.Helfer.Text = "8";
        Assert.Equal("8", _deviceOnly.Get("sandsack.helfer"));
        Assert.Equal(string.Empty, _settings.Get("sandsack.helfer"));
    }
}
