using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>A STATUS page that only counts how often it was opened.</summary>
internal sealed class FakeOfflineStatus : IOfflineStatus
{
    public int Shown { get; private set; }

    public void Show() => Shown++;
}
