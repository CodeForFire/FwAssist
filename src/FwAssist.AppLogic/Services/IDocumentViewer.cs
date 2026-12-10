namespace FwAssist.AppLogic.Services;

/// <summary>Hands a local file to whatever opens it on the device.</summary>
public interface IDocumentViewer
{
    /// <summary>
    /// Opens the file at <paramref name="localPath"/>, shown to the user as <paramref name="displayName"/>.
    /// Returns false when nothing on the device can open it.
    /// </summary>
    bool TryOpen(string localPath, string displayName);
}
