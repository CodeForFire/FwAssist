using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Strahlenschutz.Tests;

public class StrahlenschutzViewModelTests
{
    private readonly InMemoryHelperSettings _settings = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    [Fact]
    public void A_new_page_opens_on_einsatz_with_no_tkz_result()
    {
        var vm = Page();

        Assert.True(vm.IsEinsatz);
        Assert.False(vm.HasResults);
        Assert.Equal("1", vm.TkzAbstand.Text);
        Assert.Equal(Strahlenschutzreferenz.Of(Modus.Einsatz), vm.Abschnitte);
    }

    [Fact]
    public void Tkz_explains_its_result_with_the_values_typed()
    {
        var vm = Page();
        Assert.Equal(StrahlenRechenweg.Tkz(null, 1m), vm.Rechenweg);

        vm.Tkz.Text = "2";
        vm.TkzAbstand.Text = "2";

        Assert.Equal(StrahlenRechenweg.Tkz(2m, 2m), vm.Rechenweg);
        Assert.All(vm.Results, r => Assert.Contains(vm.Rechenweg, z => z.Contains($"= {r.Value}", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_tkz_at_one_metre_gives_one_line()
    {
        var vm = Page();

        vm.Tkz.Text = "1";

        Assert.Equal([("In 1 m", "10 µSv/h")], Lines(vm));
    }

    [Fact]
    public void A_tkz_at_another_distance_adds_that_distance()
    {
        var vm = Page();

        vm.Tkz.Text = "1";
        vm.TkzAbstand.Text = "2";

        Assert.Equal([("In 1 m", "10 µSv/h"), ("In 2 m", "2,5 µSv/h")], Lines(vm));
    }

    [Fact]
    public void A_typed_distance_reads_as_typed()
    {
        var vm = Page();

        vm.Tkz.Text = "1";
        vm.TkzAbstand.Text = "2,5";

        Assert.Equal([("In 1 m", "10 µSv/h"), ("In 2,5 m", "1,6 µSv/h")], Lines(vm));
    }

    [Fact]
    public void From_one_thousand_microsievert_the_result_reads_in_millisievert()
    {
        var vm = Page();

        vm.Tkz.Text = "200";

        Assert.Equal([("In 1 m", "2,0 mSv/h")], Lines(vm));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Tkz_needs_both_of_its_values(bool clearTkz)
    {
        var vm = Page();
        vm.Tkz.Text = "1";

        (clearTkz ? vm.Tkz : vm.TkzAbstand).Text = string.Empty;

        Assert.False(vm.HasResults);
    }

    [Fact]
    public void A_wrong_distance_shows_no_result_and_says_why()
    {
        var vm = Page();
        vm.Tkz.Text = "1";

        vm.TkzAbstand.Text = "0";

        Assert.False(vm.HasResults);
        Assert.False(vm.TkzAbstand.IsValid);
    }

    [Theory]
    [InlineData(Modus.Tkz)]
    [InlineData(Modus.Einsatz)]
    [InlineData(Modus.Strahlung)]
    public void Each_tab_shows_its_own_reference_sections(Modus modus)
    {
        var vm = Page();

        vm.Modus = modus;

        Assert.Equal(Strahlenschutzreferenz.Of(modus), vm.Abschnitte);
    }

    [Theory]
    [InlineData(Modus.Tkz)]
    [InlineData(Modus.Einsatz)]
    [InlineData(Modus.Strahlung)]
    public void Only_the_chosen_tab_button_is_checked(Modus modus)
    {
        var vm = Page();

        vm.Modus = modus;

        Assert.Equal(
            (modus == Modus.Tkz, modus == Modus.Einsatz, modus == Modus.Strahlung),
            (vm.IsTkz, vm.IsEinsatz, vm.IsStrahlung));
    }

    [Fact]
    public void Switching_tab_announces_every_tab_button_and_the_sections()
    {
        var vm = Page();
        var announced = new List<string?>();
        vm.PropertyChanged += (_, e) => announced.Add(e.PropertyName);

        vm.IsStrahlung = true;

        Assert.Contains(nameof(StrahlenschutzViewModel.IsTkz), announced);
        Assert.Contains(nameof(StrahlenschutzViewModel.IsEinsatz), announced);
        Assert.Contains(nameof(StrahlenschutzViewModel.IsStrahlung), announced);
        Assert.Contains(nameof(StrahlenschutzViewModel.Abschnitte), announced);
    }

    [Fact]
    public void Switching_tab_keeps_the_tkz_result()
    {
        var vm = Page();
        vm.Tkz.Text = "1";

        vm.IsStrahlung = true;
        vm.IsTkz = true;

        Assert.Equal([("In 1 m", "10 µSv/h")], Lines(vm));
        Assert.False(vm.IsStrahlung);
    }

    [Fact]
    public void Clearing_a_tab_button_leaves_the_tab_alone()
    {
        var vm = Page();
        vm.IsEinsatz = true;

        vm.IsEinsatz = false;
        vm.IsTkz = false;
        vm.IsStrahlung = false;

        Assert.Equal(Modus.Einsatz, vm.Modus);
    }

    [Fact]
    public void Tab_and_values_survive_a_new_page_over_the_same_settings()
    {
        var first = Page();
        first.Tkz.Text = "2";
        first.IsStrahlung = true;

        var second = Page();

        Assert.True(second.IsStrahlung);
        Assert.Equal("2", second.Tkz.Text);
        Assert.Equal("Strahlung", _settings.Get("strahlenschutz.modus"));
    }

    // ABSTAND and ABSPERRUNG were tabs until #113. A phone that was left on one opens on EINSATZ.
    [Theory]
    [InlineData("Abstand")]
    [InlineData("Absperrung")]
    [InlineData("99")]
    [InlineData("Unsinn")]
    public void A_stored_tab_that_is_gone_or_means_nothing_opens_on_einsatz(string stored)
    {
        _settings.Set("strahlenschutz.modus", stored);

        Assert.True(Page().IsEinsatz);
    }

    [Fact]
    public void A_stored_tkz_tab_still_opens_on_tkz()
    {
        _settings.Set("strahlenschutz.modus", "Tkz");

        Assert.True(Page().IsTkz);
    }

    [Fact]
    public void Reset_clears_the_tkz_and_returns_to_one_metre()
    {
        var vm = Page();
        vm.Tkz.Text = "1";
        vm.TkzAbstand.Text = "3";

        vm.ResetCommand.Execute(null);

        Assert.Equal(string.Empty, vm.Tkz.Text);
        Assert.Equal("1", vm.TkzAbstand.Text);
        Assert.False(vm.HasResults);
    }

    [Fact]
    public void The_tkz_says_what_its_result_does_not_know() =>
        Assert.Equal("Gilt nur für ein unbeschädigtes Versandstück. TKZ 0 zählt als 0,05.", StrahlenschutzViewModel.Hinweis);

    [Fact]
    public void The_sources_are_named()
    {
        Assert.Contains("ADR 5.1.5.3.1", StrahlenschutzViewModel.Quellen, StringComparison.Ordinal);
        Assert.Contains("5.2.2.1.11.1 und 5.2.2.2.2 (Gefahrzettel)", StrahlenschutzViewModel.Quellen, StringComparison.Ordinal);
        Assert.Contains("5.4.1.2.5.1 (Beförderungspapier)", StrahlenschutzViewModel.Quellen, StringComparison.Ordinal);
    }

    [Fact]
    public void The_module_keeps_its_values_in_the_store_it_is_given()
    {
        var page = (StrahlenschutzViewModel)new StrahlenschutzModule()
            .CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly));

        page.Tkz.Text = "2";

        Assert.Equal("2", _deviceOnly.Get("strahlenschutz.tkz"));
    }

    private static (string Label, string Value)[] Lines(StrahlenschutzViewModel vm) =>
        [.. vm.Results.Select(r => (r.Label, r.Value))];

    private StrahlenschutzViewModel Page() => new(_settings, _deviceOnly);

    private sealed class NoTicker : ITicker
    {
        public IDisposable Subscribe(Action onTick) => throw new NotSupportedException();
    }

    // TalkBack is told through IScreenReader: Avalonia passes no live region on for a text (#129).
    [Fact]
    public void A_tkz_says_the_dose_rate_and_a_wrong_one_says_why()
    {
        var reader = new FakeScreenReader();
        var vm = Assert.IsType<StrahlenschutzViewModel>(new StrahlenschutzModule()
            .CreateViewModel(new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly, ScreenReader: reader)));
        vm.IsTkz = true;
        Assert.Empty(reader.Said);

        vm.Tkz.Text = "abc";
        vm.Tkz.Text = "2";

        Assert.Equal(2, reader.Said.Count);
        Assert.Equal($"{vm.Tkz.Label}: Zahl eingeben.", reader.Said[0]);
        Assert.Equal(string.Join(" ", vm.Results.Select(r => $"{r.Label} {r.Value}.")), reader.Said[1]);
        Assert.NotEmpty(vm.Results);
    }

    [Fact]
    public void Zuruecksetzen_can_be_taken_back_until_the_next_number_is_typed()
    {
        var vm = new StrahlenschutzViewModel(_settings, _deviceOnly) { IsTkz = true };
        vm.Tkz.Text = "5";
        vm.TkzAbstand.Text = "3";
        var results = vm.Results;

        vm.ResetCommand.Execute(null);

        Assert.True(vm.Undo.CanUndo);

        vm.Undo.UndoCommand.Execute(null);

        Assert.Equal("5", vm.Tkz.Text);
        Assert.Equal("3", vm.TkzAbstand.Text);
        Assert.Equal(results, vm.Results);
        Assert.False(vm.Undo.CanUndo);

        vm.ResetCommand.Execute(null);
        vm.Tkz.Text = "2";

        Assert.False(vm.Undo.CanUndo);
    }

    // What is measured at an Einsatz never goes into Android's backup: the module names the keys, the
    // shell moves an old value out of it at startup, a newer one on the phone wins, and what is typed
    // stays on the phone (#226, #237).
    [Fact]
    public void The_measurements_move_out_of_the_backup_and_stay_on_the_phone()
    {
        Assert.Equal(["strahlenschutz.tkz", "strahlenschutz.tkz.abstand"], StrahlenschutzViewModel.DeviceOnlyKeys);
        _settings.Set("strahlenschutz.tkz", "12");
        _settings.Set("strahlenschutz.tkz.abstand", "7");
        _deviceOnly.Set("strahlenschutz.tkz.abstand", "9");

        HelperSettingsMigration.MoveOutOfBackup(_settings, _deviceOnly, new StrahlenschutzModule().DeviceOnlyKeys);
        var vm = Assert.IsType<StrahlenschutzViewModel>(new StrahlenschutzModule().CreateViewModel(
            new HelperServices(TimeProvider.System, new NoTicker(), _settings, DeviceOnlySettings: _deviceOnly)));

        Assert.Equal("12", vm.Tkz.Text);
        Assert.Equal("9", vm.TkzAbstand.Text);
        Assert.Equal("12", _deviceOnly.Get("strahlenschutz.tkz"));
        Assert.All(StrahlenschutzViewModel.DeviceOnlyKeys, key => Assert.True(string.IsNullOrEmpty(_settings.Get(key)), key));

        vm.TkzAbstand.Text = "8";
        Assert.Equal("8", _deviceOnly.Get("strahlenschutz.tkz.abstand"));
        Assert.Equal(string.Empty, _settings.Get("strahlenschutz.tkz.abstand"));
    }
}
