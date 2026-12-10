namespace FwAssist.AppLogic.Services.Documents;

/// <summary>
/// A Nextcloud share could not be listed or downloaded. The message is German and meant to be
/// shown as it is; it never carries a raw exception text.
/// </summary>
public sealed class ShareException : Exception
{
    public ShareException()
    {
    }

    public ShareException(string message)
        : base(message)
    {
    }

    public ShareException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
