using FwAssist.AppLogic.Services.Location;
using FwAssist.Core.Map;

namespace FwAssist.Helpers.Hydranten.Tests;

/// <summary>A position source a test moves by hand; <see cref="Access"/> is what starting it answers.</summary>
internal sealed class FakeLocationSource : ILocationSource
{
    public event EventHandler<GeoFixEventArgs>? FixChanged;

    public LocationAccess Access { get; set; } = LocationAccess.Granted;

    public bool IsGranted { get; set; } = true;

    public bool NeedsExplanation { get; set; }

    public bool IsApproximate { get; set; }

    /// <summary>What <see cref="NeedsExplanation"/> becomes once a start was refused: null leaves it.</summary>
    public bool? NeedsExplanationAfterDenial { get; set; }

    /// <summary>When set, starting waits for it, as the permission dialog does.</summary>
    public TaskCompletionSource? PermissionGate { get; set; }

    public bool IsRunning { get; private set; }

    public int Starts { get; private set; }

    public int Stops { get; private set; }

    public async Task<LocationAccess> StartAsync(CancellationToken cancellationToken = default)
    {
        Starts++;
        if (PermissionGate is { } gate)
        {
            await gate.Task;
        }

        IsRunning = Access == LocationAccess.Granted;
        if (Access == LocationAccess.Denied && NeedsExplanationAfterDenial is { } after)
        {
            NeedsExplanation = after;
        }

        return Access;
    }

    public void Stop()
    {
        Stops++;
        IsRunning = false;
    }

    public void Move(GeoPoint position, DateTimeOffset at, double accuracy = 5, bool isEarlier = false) =>
        FixChanged?.Invoke(this, new GeoFixEventArgs(new GeoFix(position, accuracy, at, isEarlier)));
}
