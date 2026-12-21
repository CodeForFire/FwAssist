using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Elektro.Tests;

public class ElektroViewModelTests
{
    private const string SeiteKey = "elektro.seite";

    private readonly InMemoryHelperSettings _settings = new();

    private static bool[] Flags(ElektroViewModel vm) =>
        [vm.IsRegeln, vm.IsAbstand, vm.IsLoeschen, vm.IsFreileitung, vm.IsPvSpeicher, vm.IsEFahrzeug, vm.IsEinsatz];

    private static bool[] Only(int index) => [.. Enumerable.Range(0, 7).Select(i => i == index)];

    [Fact]
    public void Starts_on_regeln()
    {
        var vm = new ElektroViewModel(_settings);

        Assert.Equal(ElektroSeite.Regeln, vm.Seite);
        Assert.Equal(Only(0), Flags(vm));
        Assert.Same(Elektroinhalte.Regeln, vm.Abschnitte);
    }

    [Fact]
    public void Each_tab_shows_only_its_own_sections()
    {
        var vm = new ElektroViewModel(_settings) { IsAbstand = true };
        Assert.Equal(Only(1), Flags(vm));
        Assert.Same(Elektroinhalte.Abstand, vm.Abschnitte);

        vm.IsLoeschen = true;
        Assert.Equal(Only(2), Flags(vm));
        Assert.Same(Elektroinhalte.Loeschen, vm.Abschnitte);

        vm.IsFreileitung = true;
        Assert.Equal(Only(3), Flags(vm));
        Assert.Same(Elektroinhalte.Freileitung, vm.Abschnitte);

        vm.IsPvSpeicher = true;
        Assert.Equal(Only(4), Flags(vm));
        Assert.Same(Elektroinhalte.PvSpeicher, vm.Abschnitte);

        vm.IsEFahrzeug = true;
        Assert.Equal(Only(5), Flags(vm));
        Assert.Same(Elektroinhalte.EFahrzeug, vm.Abschnitte);

        vm.IsEinsatz = true;
        Assert.Equal(Only(6), Flags(vm));
        Assert.Same(Elektroinhalte.Einsatz, vm.Abschnitte);

        vm.IsRegeln = true;
        Assert.Equal(Only(0), Flags(vm));
        Assert.Same(Elektroinhalte.Regeln, vm.Abschnitte);
    }

    [Fact]
    public void A_radio_button_unchecking_itself_leaves_the_tab_alone()
    {
        var vm = new ElektroViewModel(_settings) { IsPvSpeicher = true };

        vm.IsRegeln = false;
        vm.IsAbstand = false;
        vm.IsLoeschen = false;
        vm.IsFreileitung = false;
        vm.IsPvSpeicher = false;
        vm.IsEFahrzeug = false;
        vm.IsEinsatz = false;

        Assert.Equal(ElektroSeite.PvSpeicher, vm.Seite);
    }

    [Fact]
    public void Changing_the_tab_announces_the_flags_and_the_sections()
    {
        var vm = new ElektroViewModel(_settings);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsEinsatz = true;

        Assert.Contains(nameof(vm.IsRegeln), changed);
        Assert.Contains(nameof(vm.IsAbstand), changed);
        Assert.Contains(nameof(vm.IsLoeschen), changed);
        Assert.Contains(nameof(vm.IsFreileitung), changed);
        Assert.Contains(nameof(vm.IsPvSpeicher), changed);
        Assert.Contains(nameof(vm.IsEFahrzeug), changed);
        Assert.Contains(nameof(vm.IsEinsatz), changed);
        Assert.Contains(nameof(vm.Abschnitte), changed);
    }

    [Fact]
    public void The_tab_survives_a_process_death()
    {
        _ = new ElektroViewModel(_settings) { IsEFahrzeug = true };

        Assert.Equal("EFahrzeug", _settings.Get(SeiteKey));
        Assert.Equal(ElektroSeite.EFahrzeug, new ElektroViewModel(_settings).Seite);
    }

    [Theory]
    [InlineData("Unbekannt")]
    [InlineData("9")]
    [InlineData("")]
    public void A_stored_tab_it_does_not_know_falls_back_to_regeln(string stored)
    {
        _settings.Set(SeiteKey, stored);

        Assert.Equal(ElektroSeite.Regeln, new ElektroViewModel(_settings).Seite);
    }

    [Fact]
    public void The_module_is_in_the_thl_category_and_keeps_its_id()
    {
        var module = new ElektroModule();

        Assert.Equal("elektro", module.Id);
        Assert.Equal("Elektro", module.Title);
        Assert.Equal("Sicherheitsregeln, Abstände, PV, Speicher, E-Fahrzeuge.", module.Summary);
        Assert.Same(HelperCategory.Thl, module.Category);
        Assert.StartsWith("M13,2 ", module.IconPathData, StringComparison.Ordinal);
    }

    [Fact]
    public void The_module_keeps_the_tab_in_the_helper_settings()
    {
        var vm = Assert.IsType<ElektroViewModel>(
            new ElektroModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings)));

        vm.IsLoeschen = true;

        Assert.Equal("Loeschen", _settings.Get(SeiteKey));
    }
}
