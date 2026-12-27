using System.Runtime.InteropServices.JavaScript;
using FwAssist.AppLogic.Services;

namespace FwAssist.App.Browser;

/// <summary>
/// STATUS, drawn by main.js as a page of its own over the app: it can also be read when the app
/// does not start, and only main.js knows what the browser has stored.
/// </summary>
internal sealed partial class BrowserOfflineStatus : IOfflineStatus
{
    public void Show() => ShowStatus();

    [JSImport("showStatus", BrowserServicesModule.Name)]
    private static partial void ShowStatus();
}
