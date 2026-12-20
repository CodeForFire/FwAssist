using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Seilwinde;

public sealed class SeilwindeModule : IHelperModule
{
    public const string HelperId = "seilwinde";

    public string Id => HelperId;

    public string Title => "Seilwinde";

    public string Summary => "Zugkraft, lose Rollen, Anschlagmittel.";

    public HelperCategory Category => HelperCategory.Thl;

    // Drawn for this app: a winch drum with its Seil running out to a hook. The launcher icon in the
    // Android head draws the same path.
    public string IconPathData => "M2,6 H10 V18 H2 Z M4,8 V16 H8 V8 Z M10,11 H17 V13 H10 Z M17,9 A3,3 0 0 1 20,12 V15 A4,4 0 0 1 12,15 H14 A2,2 0 0 0 18,15 V12 A1,1 0 0 0 17,11 Z M1,19 H11 V21 H1 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var settings = services.Settings ?? new InMemoryHelperSettings();
        var deviceOnly = services.DeviceOnlySettings ?? new InMemoryHelperSettings();

        // The measurements used to sit in the settings Android backs up (#226).
        HelperSettingsMigration.MoveOutOfBackup(settings, deviceOnly, SeilwindeViewModel.DeviceOnlyKeys);
        return new SeilwindeViewModel(settings, deviceOnly, services.ScreenReader);
    }
}
