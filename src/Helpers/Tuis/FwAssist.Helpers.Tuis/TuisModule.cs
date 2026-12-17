using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Tuis;

public sealed class TuisModule : IHelperModule
{
    public const string HelperId = "tuis";

    public string Id => HelperId;

    public string Title => "TUIS";

    public string Summary => "Hilfe der Chemie-Werkfeuerwehren: Stufen, Rufnummern, Angaben.";

    public HelperCategory Category => HelperCategory.Gefahrgut;

    // Drawn for this app: an Erlenmeyer flask with the liquid's surface cut out even-odd. The
    // launcher icon in the Android head draws the same path.
    public string IconPathData => "F0 M9,2 H15 V4 H14 V9.2 L20.2,19.6 C20.9,20.8 20.1,22 18.7,22 H5.3 C3.9,22 3.1,20.8 3.8,19.6 L10,9.2 V4 H9 Z M7.4,15 H16.6 L17.8,17 H6.2 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new TuisViewModel(
            services.Settings ?? new InMemoryHelperSettings(),
            services.DeviceOnlySettings ?? new InMemoryHelperSettings(),
            services.Dialer,
            services.ScreenReader);
    }
}
