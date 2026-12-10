using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>An <see cref="IQrScanner"/> that returns <see cref="Result"/>, or throws <see cref="Failure"/> when set.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakeQrScanner : IQrScanner
{
    public string? Result { get; set; }

    public Exception? Failure { get; set; }

    public int Calls { get; private set; }

    public Task<string?> ScanAsync(CancellationToken cancellationToken = default)
    {
        Calls++;
        return Failure is null ? Task.FromResult(Result) : Task.FromException<string?>(Failure);
    }
}
