using Android.Content;
using AndroidX.Core.Content;
using FwAssist.AppLogic.Services;
using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Opens a synced document in whichever app the user has for its type, through a FileProvider
/// that exposes only <c>files/documents/</c> (document_paths.xml). Needs no permission. Only a PDF,
/// image or video is handed over, always with its type from <see cref="DocumentTypes"/>, never one
/// guessed by the system.
/// </summary>
internal sealed class AndroidDocumentViewer : IDocumentViewer
{
    internal const string Authority = "de.codeforfire.fwassist.documents";

    private readonly Context _context;

    public AndroidDocumentViewer(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    public bool TryOpen(string localPath, string displayName)
    {
        ArgumentException.ThrowIfNullOrEmpty(localPath);
        ArgumentException.ThrowIfNullOrEmpty(displayName);
        if (!DocumentTypes.TryGetMimeType(displayName, out var mime))
        {
            // Another type never reaches a viewer: the false return surfaces as the view model's error.
            return false;
        }

        try
        {
            using var file = new Java.IO.File(localPath);

            // The file on disk has a hashed name; the viewer shows the document's own name instead.
            using var uri = FileProvider.GetUriForFile(_context, Authority, file, displayName)
                ?? throw new Java.Lang.IllegalArgumentException("The FileProvider gave no URI.");
            using var intent = new Intent(Intent.ActionView);
            intent.SetDataAndType(uri, mime);

            // The application context has no task of its own; the viewer reads the file by this grant.
            intent.AddFlags(ActivityFlags.GrantReadUriPermission | ActivityFlags.NewTask);
            _context.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException)
        {
            // No app for this type: the false return surfaces as the view model's German error.
            return false;
        }
        catch (Java.Lang.IllegalArgumentException)
        {
            // A path outside the FileProvider's roots: the false return surfaces the same way.
            return false;
        }
    }
}
