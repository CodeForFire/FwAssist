using FwAssist.AppLogic.Services;

namespace FwAssist.Helpers.Hydranten.Tests;

/// <summary>An <see cref="ISystemSettings"/> that counts what it was asked to open; <see cref="Opens"/> is its answer.</summary>
internal sealed class FakeSystemSettings : ISystemSettings
{
    /// <summary>Whether a page opens; false stands for a device that has none.</summary>
    public bool Opens { get; set; } = true;

    public int AppSettings { get; private set; }

    public int LocationSettings { get; private set; }

    public bool OpenAppSettings()
    {
        AppSettings++;
        return Opens;
    }

    public bool OpenLocationSettings()
    {
        LocationSettings++;
        return Opens;
    }
}
