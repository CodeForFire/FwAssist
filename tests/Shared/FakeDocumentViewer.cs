using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services;

namespace FwAssist.Testing;

/// <summary>Records the documents the app opened; <see cref="Result"/> decides whether they open.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "Shared into several test projects; the Dokumente view model tests that construct it follow in the next change.")]
internal sealed class FakeDocumentViewer : IDocumentViewer
{
    private readonly List<(string LocalPath, string DisplayName)> _opened = [];

    public bool Result { get; set; } = true;

    public IReadOnlyList<(string LocalPath, string DisplayName)> Opened => _opened;

    public bool TryOpen(string localPath, string displayName)
    {
        _opened.Add((localPath, displayName));
        return Result;
    }
}
