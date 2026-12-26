using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Wasserfoerderung.Tests;

/// <summary>An alarm that is not heard, only counted.</summary>
internal sealed class FakeAlarmSignal : IAlarmSignal
{
    public bool IsOn { get; private set; }

    public int Starts { get; private set; }

    public void Start()
    {
        if (!IsOn)
        {
            IsOn = true;
            Starts++;
        }
    }

    public void Stop() => IsOn = false;
}
