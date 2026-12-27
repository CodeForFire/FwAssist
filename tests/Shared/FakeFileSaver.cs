using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>An <see cref="IFileSaver"/> that keeps what it was given, backs out, throws <see cref="Failure"/> or waits on <see cref="Open"/>.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakeFileSaver : IFileSaver
{
    public List<(string Name, byte[] Content)> Saved { get; } = [];

    public bool BacksOut { get; set; }

    public FileSaveException? Failure { get; set; }

    /// <summary>When set, the dialog stays open until the test completes this.</summary>
    public TaskCompletionSource<bool>? Open { get; set; }

    public async Task<bool> SaveAsync(string suggestedName, byte[] content, CancellationToken cancellationToken = default)
    {
        if (Open is { } open)
        {
            await open.Task;
        }

        if (Failure is not null)
        {
            throw Failure;
        }

        if (BacksOut)
        {
            return false;
        }

        Saved.Add((suggestedName, content));
        return true;
    }
}
