using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Zmz;

public sealed class ZmzModule : IHelperModule
{
    public const string HelperId = "zmz";

    public string Id => HelperId;

    public string Title => "ZMZ";

    public string Summary => "Zivil-Militärische Zusammenarbeit: Einsätze mit der Bundeswehr, Flugunfall, Feldjäger, Warnsignale.";

    public HelperCategory Category => HelperCategory.Allgemein;

    // Drawn for this app: a shield with a bar across it, cut out even-odd. The launcher icon in the
    // Android head draws the same path.
    public string IconPathData => "F0 M12,1 L21,4.5 V11 C21,17 17,21 12,23 C7,21 3,17 3,11 V4.5 Z M7,10 H17 V13 H7 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new ZmzViewModel(services.Settings ?? new InMemoryHelperSettings(), services.Dialer, services.ScreenReader);
    }
}
