using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>An <see cref="IScreenReader"/> that keeps what it was asked to say, in order.</summary>
internal sealed class FakeScreenReader : IScreenReader
{
    public List<string> Said { get; } = [];

    /// <summary>The texts of <see cref="Said"/> that were not to wait.</summary>
    public List<string> SaidAtOnce { get; } = [];

    public void Announce(string text, bool atOnce = false)
    {
        Said.Add(text);
        if (atOnce)
        {
            SaidAtOnce.Add(text);
        }
    }
}
