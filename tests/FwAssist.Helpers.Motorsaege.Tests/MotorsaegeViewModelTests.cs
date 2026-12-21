using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Motorsaege.Tests;

public class MotorsaegeViewModelTests
{
    private const string SeiteKey = "motorsaege.seite";

    private readonly InMemoryHelperSettings _settings = new();

    private static bool[] Flags(MotorsaegeViewModel vm) =>
        [vm.IsModulA, vm.IsModulB, vm.IsModulC, vm.IsModulD, vm.IsSicherheit, vm.IsEinsatz];

    [Fact]
    public void Starts_on_modul_a()
    {
        var vm = new MotorsaegeViewModel(_settings);

        Assert.Equal(MotorsaegeSeite.ModulA, vm.Seite);
        Assert.Equal([true, false, false, false, false, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.ModulA, vm.Abschnitte);
    }

    [Fact]
    public void Each_tab_shows_only_its_own_sections()
    {
        var vm = new MotorsaegeViewModel(_settings) { IsModulB = true };
        Assert.Equal([false, true, false, false, false, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.ModulB, vm.Abschnitte);

        vm.IsModulC = true;
        Assert.Equal([false, false, true, false, false, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.ModulC, vm.Abschnitte);

        vm.IsModulD = true;
        Assert.Equal([false, false, false, true, false, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.ModulD, vm.Abschnitte);

        vm.IsSicherheit = true;
        Assert.Equal([false, false, false, false, true, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.Sicherheit, vm.Abschnitte);

        vm.IsEinsatz = true;
        Assert.Equal([false, false, false, false, false, true], Flags(vm));
        Assert.Same(Motorsaegeinhalte.Einsatz, vm.Abschnitte);

        vm.IsModulA = true;
        Assert.Equal([true, false, false, false, false, false], Flags(vm));
        Assert.Same(Motorsaegeinhalte.ModulA, vm.Abschnitte);
    }

    [Fact]
    public void A_radio_button_unchecking_itself_leaves_the_tab_alone()
    {
        var vm = new MotorsaegeViewModel(_settings) { IsModulD = true };

        vm.IsModulA = false;
        vm.IsModulB = false;
        vm.IsModulC = false;
        vm.IsModulD = false;
        vm.IsSicherheit = false;
        vm.IsEinsatz = false;

        Assert.Equal(MotorsaegeSeite.ModulD, vm.Seite);
    }

    [Fact]
    public void Changing_the_tab_announces_the_flags_and_the_sections()
    {
        var vm = new MotorsaegeViewModel(_settings);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsEinsatz = true;

        Assert.Contains(nameof(vm.IsModulA), changed);
        Assert.Contains(nameof(vm.IsModulB), changed);
        Assert.Contains(nameof(vm.IsModulC), changed);
        Assert.Contains(nameof(vm.IsModulD), changed);
        Assert.Contains(nameof(vm.IsSicherheit), changed);
        Assert.Contains(nameof(vm.IsEinsatz), changed);
        Assert.Contains(nameof(vm.Abschnitte), changed);
    }

    [Fact]
    public void The_tab_survives_a_process_death()
    {
        _ = new MotorsaegeViewModel(_settings) { IsSicherheit = true };

        Assert.Equal("Sicherheit", _settings.Get(SeiteKey));
        Assert.Equal(MotorsaegeSeite.Sicherheit, new MotorsaegeViewModel(_settings).Seite);
    }

    [Theory]
    [InlineData("Unbekannt")]
    [InlineData("7")]
    [InlineData("")]
    public void A_stored_tab_it_does_not_know_falls_back_to_modul_a(string stored)
    {
        _settings.Set(SeiteKey, stored);

        Assert.Equal(MotorsaegeSeite.ModulA, new MotorsaegeViewModel(_settings).Seite);
    }

    [Fact]
    public void The_module_is_in_the_thl_category_and_keeps_its_id()
    {
        var module = new MotorsaegeModule();

        Assert.Equal("motorsaege", module.Id);
        Assert.Equal("Motorsäge", module.Title);
        Assert.Equal("Fälltechniken Modul A, B und C/D.", module.Summary);
        Assert.Same(HelperCategory.Thl, module.Category);
        Assert.StartsWith("F0 M", module.IconPathData, StringComparison.Ordinal);
    }

    [Fact]
    public void The_module_keeps_the_tab_in_the_helper_settings()
    {
        var vm = Assert.IsType<MotorsaegeViewModel>(
            new MotorsaegeModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings)));

        vm.IsModulC = true;

        Assert.Equal("ModulC", _settings.Get(SeiteKey));
    }
}
