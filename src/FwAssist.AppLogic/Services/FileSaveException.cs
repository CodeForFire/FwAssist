namespace FwAssist.AppLogic.Services;

/// <summary>
/// Thrown by <see cref="IFileSaver"/> when a file could not be saved. <see cref="Exception.Message"/>
/// is the German text the user reads.
/// </summary>
public sealed class FileSaveException : Exception
{
    public FileSaveException()
    {
    }

    public FileSaveException(string message)
        : base(message)
    {
    }

    public FileSaveException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
