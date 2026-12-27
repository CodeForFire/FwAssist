namespace FwAssist.AppLogic.Services;

/// <summary>Saves a file where the user picks a place for it, outside the app.</summary>
public interface IFileSaver
{
    /// <summary>
    /// Shows the platform's own save dialog, with <paramref name="suggestedName"/> to start from, and
    /// writes <paramref name="content"/> there. False when the user backed out.
    /// </summary>
    /// <exception cref="FileSaveException">The file was not saved, or not as a whole.</exception>
    Task<bool> SaveAsync(string suggestedName, byte[] content, CancellationToken cancellationToken = default);
}
