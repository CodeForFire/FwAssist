using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung;

public sealed class WasserfoerderungModule : IHelperModule
{
    public const string HelperId = "wasserfoerderung";

    public string Id => HelperId;

    public string Title => "Wasserförderung";

    public string Summary => "Schlauchstrecke planen oder abfahren.";

    public HelperCategory Category => HelperCategory.Brand;

    // Drawn for this app: a hose line rising over two pumps, a drop at its start. The launcher icon
    // in the Android head draws the same path.
    public string IconPathData => "M5,2 C7,5 8.5,6.8 8.5,8.8 A3.5,3.5 0 1 1 1.5,8.8 C1.5,6.8 3,5 5,2 Z M4,14 H6 V18 H9 V20 H4 Z M12,15 A4,4 0 1 1 12,23 A4,4 0 1 1 12,15 Z M12,17 A2,2 0 1 0 12,21 A2,2 0 1 0 12,17 Z M15,18 H18 V9 H20 V20 H15 Z M16,2 H22 V8 H16 Z M18,4 V6 H20 V4 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new WasserfoerderungViewModel(services with
        {
            DeviceOnlySettings = services.DeviceOnlySettings ?? new InMemoryHelperSettings(),
        });
    }
}
