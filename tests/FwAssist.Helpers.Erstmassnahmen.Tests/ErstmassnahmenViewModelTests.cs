using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Testing;

namespace FwAssist.Helpers.Erstmassnahmen.Tests;

public class ErstmassnahmenViewModelTests
{
    private const string SeiteKey = "ggerstmassnahmen.seite";

    private readonly InMemoryHelperSettings _settings = new();

    private static bool[] Flags(ErstmassnahmenViewModel vm) => [vm.IsGams, vm.IsAbsperren, vm.IsErkunden];

    [Fact]
    public void Starts_on_gams()
    {
        var vm = new ErstmassnahmenViewModel(_settings);

        Assert.Equal(ErstmassnahmenSeite.Gams, vm.Seite);
        Assert.Equal([true, false, false], Flags(vm));
        Assert.Same(Erstmassnahmeninhalte.Gams, vm.Abschnitte);
    }

    [Fact]
    public void Each_tab_shows_only_its_own_sections()
    {
        var vm = new ErstmassnahmenViewModel(_settings) { IsAbsperren = true };
        Assert.Equal([false, true, false], Flags(vm));
        Assert.Same(Erstmassnahmeninhalte.Absperren, vm.Abschnitte);

        vm.IsErkunden = true;
        Assert.Equal([false, false, true], Flags(vm));
        Assert.Same(Erstmassnahmeninhalte.Erkunden, vm.Abschnitte);

        vm.IsGams = true;
        Assert.Equal([true, false, false], Flags(vm));
        Assert.Same(Erstmassnahmeninhalte.Gams, vm.Abschnitte);
    }

    [Fact]
    public void A_radio_button_unchecking_itself_leaves_the_tab_alone()
    {
        var vm = new ErstmassnahmenViewModel(_settings) { IsErkunden = true };

        vm.IsGams = false;
        vm.IsAbsperren = false;
        vm.IsErkunden = false;

        Assert.Equal(ErstmassnahmenSeite.Erkunden, vm.Seite);
    }

    [Fact]
    public void Changing_the_tab_announces_the_flags_and_the_sections()
    {
        var vm = new ErstmassnahmenViewModel(_settings);
        var changed = new List<string?>();
        vm.PropertyChanged += (_, e) => changed.Add(e.PropertyName);

        vm.IsAbsperren = true;

        Assert.Contains(nameof(vm.IsGams), changed);
        Assert.Contains(nameof(vm.IsAbsperren), changed);
        Assert.Contains(nameof(vm.IsErkunden), changed);
        Assert.Contains(nameof(vm.Abschnitte), changed);
    }

    [Fact]
    public void The_tab_survives_a_process_death()
    {
        _ = new ErstmassnahmenViewModel(_settings) { IsErkunden = true };

        Assert.Equal("Erkunden", _settings.Get(SeiteKey));
        Assert.Equal(ErstmassnahmenSeite.Erkunden, new ErstmassnahmenViewModel(_settings).Seite);
    }

    [Theory]
    [InlineData("Unbekannt")]
    [InlineData("7")]
    [InlineData("")]
    public void A_stored_tab_it_does_not_know_falls_back_to_gams(string stored)
    {
        _settings.Set(SeiteKey, stored);

        Assert.Equal(ErstmassnahmenSeite.Gams, new ErstmassnahmenViewModel(_settings).Seite);
    }

    [Fact]
    public void The_module_is_in_the_gefahrgut_category_and_keeps_its_id()
    {
        var module = new ErstmassnahmenModule();

        Assert.Equal("ggerstmassnahmen", module.Id);
        Assert.Equal("Gefahrgut - Erstmaßnahmen", module.Title);
        Assert.Same(HelperCategory.Gefahrgut, module.Category);
    }

    [Fact]
    public void The_module_keeps_the_tab_in_the_helper_settings()
    {
        var vm = Assert.IsType<ErstmassnahmenViewModel>(
            new ErstmassnahmenModule().CreateViewModel(new HelperServices(new FakeTimeProvider(), new ManualTicker(), _settings)));

        vm.IsAbsperren = true;

        Assert.Equal("Absperren", _settings.Get(SeiteKey));
    }
}
