using CommunityToolkit.Mvvm.ComponentModel;
using FwAssist.AppLogic.Helpers;
using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Dokumente;

public sealed class DokumenteModule : IHelperModule
{
    public const string HelperId = "dokumente";

    public string Id => HelperId;

    public string Title => "Dokumente";

    public string Summary => "Unterlagen deiner Wehr – auch ohne Netz.";

    public HelperCategory Category => HelperCategory.Allgemein;

    // Drawn for this app: a folder with a document sheet standing in it, filled even-odd.
    public string IconPathData => "F0 M2,4 H9 L11,6 H22 V20 H2 Z M4,8 V18 H20 V8 Z M8,10 H16 V12 H8 Z M8,14 H14 V16 H8 Z";

    public ObservableObject CreateViewModel(HelperServices services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The head always supplies both; a host without them has no business opening this helper.
        if (services.Documents is null || services.DocumentViewer is null)
        {
            throw new InvalidOperationException("Dokumente braucht HelperServices.Documents und DocumentViewer.");
        }

        return new DokumenteViewModel(
            services.Documents,
            services.DocumentViewer,
            services.DeviceOnlySettings ?? new InMemoryHelperSettings(),
            services.ScreenReader,
            services.Time,
            services.QrScanner,
            services.Wehrdaten);
    }
}
