using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>An <see cref="IQrScanner"/> that returns <see cref="Result"/>, or throws <see cref="Failure"/> when set, or waits on <see cref="Open"/>.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakeQrScanner : IQrScanner
{
    public string? Result { get; set; }

    public Exception? Failure { get; set; }

    /// <summary>When set, a scan stays open until the test completes this, as the camera screen does.</summary>
    public TaskCompletionSource<string?>? Open { get; set; }

    public int Calls { get; private set; }

    public Task<string?> ScanAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        if (Open is { } open)
        {
            return open.Task;
        }

        return Failure is null ? Task.FromResult(Result) : Task.FromException<string?>(Failure);
    }
}
