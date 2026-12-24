using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung;

public sealed class WasserfoerderungModule : IHelperModule
{
    public const string HelperId = "wasserfoerderung";

    public string Id => HelperId;

    public string Title => "Wasserförderung";

    public string Summary => "Pumpen und Abstände für lange Wege.";

    public HelperCategory Category => HelperCategory.Brand;

    // Drawn for this app: two pumps with the B-Leitung between them, filled even-odd so each ring
    // stays hollow. The launcher icon in the Android head draws the same path.
    public string IconPathData => "F0 M6,7 A5,5 0 1 0 6,17 A5,5 0 1 0 6,7 Z M6,9 A3,3 0 1 1 6,15 A3,3 0 1 1 6,9 Z M11,11 H13 V13 H11 Z M18,7 A5,5 0 1 0 18,17 A5,5 0 1 0 18,7 Z M18,9 A3,3 0 1 1 18,15 A3,3 0 1 1 18,9 Z";

    // What is measured along the Förderstrecke never goes into a backup (#226).
    public IReadOnlyList<string> DeviceOnlyKeys => WasserfoerderungViewModel.DeviceOnlyKeys;

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        var settings = services.Settings ?? new InMemoryHelperSettings();
        var deviceOnly = services.DeviceOnlySettings ?? new InMemoryHelperSettings();

        return new WasserfoerderungViewModel(settings, deviceOnly, services.ScreenReader);
    }
}
