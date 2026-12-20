using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Erstmassnahmen;

public sealed class ErstmassnahmenModule : IHelperModule
{
    public const string HelperId = "ggerstmassnahmen";

    public string Id => HelperId;

    public string Title => "Gefahrgut - Erstmaßnahmen";

    public string Summary => "GAMS, Absperren, Erkunden.";

    public HelperCategory Category => HelperCategory.Gefahrgut;

    // Drawn for this app: a road barrier with a warning light on top, its stripes cut out even-odd,
    // on two legs with feet. The launcher icon in the Android head draws the same path.
    public string IconPathData => "F0 M10,4 A2,2 0 1 0 14,4 A2,2 0 1 0 10,4 Z M2,7 H22 V12 H2 Z M6,7 H9 L6,12 H3 Z M12,7 H15 L12,12 H9 Z M18,7 H21 L18,12 H15 Z M4,12 H6 V20 H4 Z M18,12 H20 V20 H18 Z M2,20 H8 V22 H2 Z M16,20 H22 V22 H16 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new ErstmassnahmenViewModel(services.Settings ?? new InMemoryHelperSettings());
    }
}
