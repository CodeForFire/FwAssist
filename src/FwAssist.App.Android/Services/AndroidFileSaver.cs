using Android.Content;
using Android.Webkit;
using FwAssist.AppLogic.Services;
using AndroidUri = Android.Net.Uri;

namespace FwAssist.App.Android.Services;

/// <summary>
/// Saves a file through Android's own save dialog (Storage Access Framework): the user picks the
/// place, and the app may write that one file and nothing else, so it needs no permission. One per
/// process, like the shell; MainActivity sets <see cref="Activity"/> on every create and passes the
/// dialog's result on.
/// </summary>
internal sealed class AndroidFileSaver : IFileSaver
{
    /// <summary>The request code MainActivity hands back in OnActivityResult.</summary>
    public const int SaveRequestCode = 4204;

    private const string NoDialog = "Auf diesem Gerät lässt sich keine Datei speichern.";
    private const string NotWritten = "Datei nicht gespeichert. Anderen Ordner wählen und noch einmal speichern.";
    private const string Interrupted = "Datei nicht gespeichert, Speichern unterbrochen. Bitte noch einmal speichern.";

    private readonly Context _context;
    private TaskCompletionSource<AndroidUri?>? _pick;

    public AndroidFileSaver(Context context)
    {
        ArgumentNullException.ThrowIfNull(context);
        _context = context;
    }

    /// <summary>The activity that opens the dialog; set on every create.</summary>
    public Activity? Activity { get; set; }

    public async Task<bool> SaveAsync(string suggestedName, byte[] content, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrEmpty(suggestedName);
        ArgumentNullException.ThrowIfNull(content);

        // One dialog at a time: a second tap while the first is open counts as backed out.
        if (_pick is not null)
        {
            return false;
        }

        if (Activity is not { } activity)
        {
            throw new FileSaveException(NoDialog);
        }

        var pick = new TaskCompletionSource<AndroidUri?>(TaskCreationOptions.RunContinuationsAsynchronously);
        _pick = pick;
        try
        {
            using var intent = new Intent(Intent.ActionCreateDocument);
            intent.AddCategory(Intent.CategoryOpenable);
            intent.SetType(TypeOf(suggestedName));
            intent.PutExtra(Intent.ExtraTitle, suggestedName);
            activity.StartActivityForResult(intent, SaveRequestCode);
            using (cancellationToken.Register(() => pick.TrySetCanceled(cancellationToken)))
            {
                using var place = await pick.Task;
                if (place is null)
                {
                    return false;
                }

                // The place may belong to a cloud app, which takes its time.
                await Task.Run(() => Write(place, content), cancellationToken);
                return true;
            }
        }
        catch (ActivityNotFoundException e)
        {
            throw new FileSaveException(NoDialog, e);
        }
        finally
        {
            if (ReferenceEquals(_pick, pick))
            {
                _pick = null;
            }
        }
    }

    /// <summary>
    /// The dialog's result, handed on by MainActivity. After the process was killed while the dialog
    /// was open nothing waits for it any more. A new file is there, but empty, and the
    /// user is told so.
    /// </summary>
    public void OnActivityResult(int requestCode, Result resultCode, Intent? data)
    {
        if (requestCode != SaveRequestCode)
        {
            return;
        }

        var place = resultCode == Result.Ok ? data?.Data : null;
        var pending = _pick;
        _pick = null;
        if (pending is not null)
        {
            pending.TrySetResult(place);
        }
        else if (place is not null)
        {
            Toast.MakeText(_context, Interrupted, ToastLength.Long)?.Show();
        }
    }

    // The type Android itself knows the extension by, not the registered one: given a type it cannot
    // match to ".gpx", it names a second file "x.gpx (1)", which no program recognises any more.
    private static string TypeOf(string name) =>
        MimeTypeMap.Singleton?.GetMimeTypeFromExtension(Path.GetExtension(name).TrimStart('.')) ?? "application/octet-stream";

    // Any app can be behind the place, and throws what it likes.
    private void Write(AndroidUri place, byte[] content)
    {
        try
        {
            // "wt" empties a file the user chose to overwrite; "w" alone may leave the end of a longer one.
            using var file = _context.ContentResolver?.OpenOutputStream(place, "wt") ?? throw new IOException("The place gave no stream.");
            file.Write(content);
        }
        catch (Java.Lang.Exception e)
        {
            throw new FileSaveException(NotWritten, e);
        }
        catch (IOException e)
        {
            throw new FileSaveException(NotWritten, e);
        }
    }
}
