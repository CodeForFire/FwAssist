using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Baustoffe;

public sealed class BaustoffeModule : IHelperModule
{
    public const string HelperId = "baustoffe";

    public string Id => HelperId;

    public string Title => "Baustoffe im Brand";

    public string Summary => "Holzabbrand; Stahl, Beton, Mauerwerk.";

    public HelperCategory Category => HelperCategory.Brand;

    // Drawn for this app: a beam's cross-section with its charred ring cut out even-odd, over three
    // flames. The launcher icon in the Android head draws the same path.
    public string IconPathData => "F0 M6,1 H18 V17 H6 Z M9,4 H15 V14 H9 Z M4,23 L6.5,19 L9,23 Z M9.5,23 L12,19 L14.5,23 Z M15,23 L17.5,19 L20,23 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var settings = services.Settings ?? new InMemoryHelperSettings();
        var deviceOnly = services.DeviceOnlySettings ?? new InMemoryHelperSettings();

        // The measurements used to sit in the settings Android backs up (#226).
        HelperSettingsMigration.MoveOutOfBackup(settings, deviceOnly, BaustoffeViewModel.DeviceOnlyKeys);
        return new BaustoffeViewModel(settings, deviceOnly, services.ScreenReader);
    }
}
