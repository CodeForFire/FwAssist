using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Motorsaege;

public sealed class MotorsaegeModule : IHelperModule
{
    public const string HelperId = "motorsaege";

    public string Id => HelperId;

    public string Title => "Motorsäge";

    public string Summary => "Fälltechniken Modul A, B und C/D.";

    public HelperCategory Category => HelperCategory.Thl;

    // Drawn for this app: a Motorsäge from the side, the body with its top handle and rear grip,
    // the bar with its chain groove cut out even-odd and three teeth on top. The launcher icon in
    // the Android head draws the same path.
    public string IconPathData => "F0 M3.3,10.26 H12 V18.09 H3.3 Z M5.04,10.26 V7.65 A1.74,1.74 0 0 1 6.78,5.91 H10.26 A1.74,1.74 0 0 1 12,7.65 V10.26 H10.7 V8.09 Q10.7,7.22 9.83,7.22 H7.22 Q6.35,7.22 6.35,8.09 V10.26 Z M2,12 H3.3 V16.35 H2 Z M12,12 H19.83 A2.17,2.17 0 0 1 19.83,16.35 H12 Z M12.87,13.57 H19.83 A0.61,0.61 0 0 1 19.83,14.78 H12.87 Z M13.74,12 L14.61,10.96 L15.48,12 Z M16.35,12 L17.22,10.96 L18.09,12 Z M18.96,12 L19.83,10.96 L20.7,12.26 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new MotorsaegeViewModel(services.Settings ?? new InMemoryHelperSettings());
    }
}
