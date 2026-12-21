using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Elektro;

public sealed class ElektroModule : IHelperModule
{
    public const string HelperId = "elektro";

    public string Id => HelperId;

    public string Title => "Elektro";

    public string Summary => "Sicherheitsregeln, Abstände, PV, Speicher, E-Fahrzeuge.";

    public HelperCategory Category => HelperCategory.Thl;

    // Drawn for this app: a lightning bolt, the sign for electrical danger, inside the 20 dp live area
    // of the 24 dp grid. The launcher icon in the Android head draws the same path.
    public string IconPathData => "M13,2 L4,13.5 H11 L10,22 L20,9.5 H13 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);
        return new ElektroViewModel(services.Settings ?? new InMemoryHelperSettings());
    }
}
