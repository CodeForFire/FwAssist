using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;
using FwAssist.Core.Map;
using FwAssist.Testing;

namespace FwAssist.Helpers.Hydranten.Tests;

// The vehicle stands where a real Einsatz is, so it lives in the settings Android never backs up.
public class HydrantenModuleTests
{
    private const string Key = HydrantenkarteViewModel.FahrzeugKey;

    private static readonly GeoPoint Marktplatz = new(48.1785, 11.2555);
    private static readonly GeoPoint Bahnhof = new(48.1702, 11.2489);

    private readonly InMemoryHelperSettings _backedUp = new();
    private readonly InMemoryHelperSettings _deviceOnly = new();

    // As the app does: the backup is cleared at the start, then the page opens.
    private HydrantenkarteViewModel Open()
    {
        var module = new HydrantenModule();
        HelperSettingsMigration.MoveOutOfBackup(_backedUp, _deviceOnly, module.DeviceOnlyKeys);
        return Assert.IsType<HydrantenkarteViewModel>(module.CreateViewModel(
            new HelperServices(new FakeTimeProvider(), new ManualTicker(), _backedUp, DeviceOnlySettings: _deviceOnly)));
    }

    private static string? Shown(HydrantenkarteViewModel vm) =>
        vm.Fahrzeug is { } at ? HydrantenkarteViewModel.Persisted(at) : null;

    [Fact]
    public void The_vehicle_comes_from_the_device_only_settings()
    {
        _deviceOnly.Set(Key, HydrantenkarteViewModel.Persisted(Marktplatz));

        Assert.Equal(HydrantenkarteViewModel.Persisted(Marktplatz), Shown(Open()));
    }

    [Fact]
    public void Clearing_the_vehicle_writes_only_the_device_only_settings()
    {
        _deviceOnly.Set(Key, HydrantenkarteViewModel.Persisted(Marktplatz));
        var vm = Open();

        vm.FahrzeugLoeschenCommand.Execute(null);
        Assert.Equal(HydrantenkarteViewModel.Persisted(Marktplatz), _deviceOnly.Get(Key));
        vm.FahrzeugWirklichLoeschenCommand.Execute(null);

        Assert.Equal(string.Empty, _deviceOnly.Get(Key));
        Assert.Null(_backedUp.Get(Key));
    }

    // Once the start of every distance was the Einsatzstelle: another spot than the vehicle's,
    // so it is not taken over, and as Einsatz data nobody can delete any more it does not stay behind.
    [Fact]
    public void An_einsatzstelle_from_before_the_update_is_erased_from_both_settings_and_sets_no_vehicle()
    {
        _backedUp.Set(HydrantenModule.AlteEinsatzstelleKey, HydrantenkarteViewModel.Persisted(Marktplatz));
        _deviceOnly.Set(HydrantenModule.AlteEinsatzstelleKey, HydrantenkarteViewModel.Persisted(Bahnhof));

        var vm = Open();

        Assert.Null(vm.Fahrzeug);
        Assert.True(vm.IsPlacing);
        Assert.Equal(string.Empty, _backedUp.Get(HydrantenModule.AlteEinsatzstelleKey));
        Assert.Equal(string.Empty, _deviceOnly.Get(HydrantenModule.AlteEinsatzstelleKey));
    }

    [Fact]
    public void An_einsatzstelle_only_in_the_backup_is_gone_from_the_phone_too_once_the_page_opens()
    {
        _backedUp.Set(HydrantenModule.AlteEinsatzstelleKey, HydrantenkarteViewModel.Persisted(Marktplatz));

        Assert.Null(Open().Fahrzeug);

        Assert.Equal(string.Empty, _backedUp.Get(HydrantenModule.AlteEinsatzstelleKey));
        Assert.Equal(string.Empty, _deviceOnly.Get(HydrantenModule.AlteEinsatzstelleKey));
    }

    [Fact]
    public void Without_an_old_einsatzstelle_nothing_is_written()
    {
        Open();

        Assert.Null(_backedUp.Get(HydrantenModule.AlteEinsatzstelleKey));
        Assert.Null(_deviceOnly.Get(HydrantenModule.AlteEinsatzstelleKey));
    }

    [Fact]
    public void Erasing_the_old_einsatzstelle_leaves_the_vehicle_alone()
    {
        _deviceOnly.Set(HydrantenModule.AlteEinsatzstelleKey, HydrantenkarteViewModel.Persisted(Bahnhof));
        _deviceOnly.Set(Key, HydrantenkarteViewModel.Persisted(Marktplatz));

        Assert.Equal(HydrantenkarteViewModel.Persisted(Marktplatz), Shown(Open()));
    }
}
