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
    public string IconPathData => "F0 M2,9 H12 V18 H2 Z M4,9 V6 A2,2 0 0 1 6,4 H10 A2,2 0 0 1 12,6 V9 H10.5 V6.5 Q10.5,5.5 9.5,5.5 H6.5 Q5.5,5.5 5.5,6.5 V9 Z M0.5,11 H2 V16 H0.5 Z M12,11 H21 A2.5,2.5 0 0 1 21,16 H12 Z M13,12.8 H21 A0.7,0.7 0 0 1 21,14.2 H13 Z M14,11 L15,9.8 L16,11 Z M17,11 L18,9.8 L19,11 Z M20,11 L21,9.8 L22,11.3 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new MotorsaegeViewModel(services.Settings ?? new InMemoryHelperSettings());
    }
}
