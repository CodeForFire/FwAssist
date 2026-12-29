using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Stoppuhr.Tests;

/// <summary>A signal that only counts how often it was played.</summary>
internal sealed class FakeAttentionSignal : IAttentionSignal
{
    public bool OnlyInFront { get; init; }

    public int Played { get; private set; }

    public void Play() => Played++;
}
