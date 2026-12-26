using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Schneelast;

public sealed class SchneelastModule : IHelperModule
{
    public const string HelperId = "schneelast";

    public string Id => HelperId;

    public string Title => "Schneelast";

    public string Summary => "Last auf dem Dach, messen, räumen.";

    public HelperCategory Category => HelperCategory.Thl;

    // Drawn for this app: an arrow pressing on the snow that lies on a roof. The launcher icon in the
    // Android head draws the same path.
    public string IconPathData => "M11,1 H13 V5 H15.5 L12,8.5 L8.5,5 H11 Z M12,10 L22,16 V19 L12,13 L2,19 V16 Z M5,19.4 L12,15.2 L19,19.4 V23 H5 Z";

    public IReadOnlyList<string> DeviceOnlyKeys => SchneelastViewModel.DeviceOnlyKeys;

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var settings = services.Settings ?? new InMemoryHelperSettings();
        var deviceOnly = services.DeviceOnlySettings ?? new InMemoryHelperSettings();

        return new SchneelastViewModel(settings, deviceOnly, services.ScreenReader, services.ExternalLinks);
    }
}
