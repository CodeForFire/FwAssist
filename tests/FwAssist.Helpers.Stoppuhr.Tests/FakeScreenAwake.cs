using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Stoppuhr.Tests;

/// <summary>An <see cref="IScreenAwake"/> that keeps who holds the screen, and counts each change.</summary>
internal sealed class FakeScreenAwake : IScreenAwake
{
    private readonly HashSet<string> _holders = new(StringComparer.Ordinal);

    /// <summary>The screen stays on.</summary>
    public bool IsOn => _holders.Count > 0;

    public IReadOnlyCollection<string> Holders => _holders;

    /// <summary>How often the screen went from free to held.</summary>
    public int Holds { get; private set; }

    /// <summary>How often a holder let go.</summary>
    public int Releases { get; private set; }

    public void Hold(string holder)
    {
        if (_holders.Add(holder))
        {
            Holds++;
        }
    }

    public void Release(string holder)
    {
        if (_holders.Remove(holder))
        {
            Releases++;
        }
    }
}
