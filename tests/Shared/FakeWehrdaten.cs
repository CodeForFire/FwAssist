using System.Diagnostics.CodeAnalysis;

using FwAssist.AppLogic.Services.Wehrdaten;

namespace FwAssist.Testing;

/// <summary>Wehrdaten held in memory: what a test puts there is what a helper reads.</summary>
[SuppressMessage("Performance", "CA1812", Justification = "AppLogic.Tests compiles every Shared file without using this one.")]
internal sealed class FakeWehrdaten : IWehrdaten
{
    private readonly List<WehrKontakte> _kontakte = [];
    private readonly Dictionary<string, string> _status = new(StringComparer.Ordinal);

    public event EventHandler? Changed;

    public IReadOnlyList<WehrKontakte> Kontakte => _kontakte;

    public string? StatusOf(string wehrId) => _status.GetValueOrDefault(wehrId);

    /// <summary>Adds a Wehr's Kontaktliste, without raising <see cref="Changed"/>.</summary>
    public void Put(WehrKontakte kontakte) => _kontakte.Add(kontakte);

    /// <summary>Sets what QUELLE says for a Wehr, without raising <see cref="Changed"/>.</summary>
    public void SetStatus(string wehrId, string? status)
    {
        if (status is null)
        {
            _status.Remove(wehrId);
        }
        else
        {
            _status[wehrId] = status;
        }
    }

    public void Clear() => _kontakte.Clear();

    public void RaiseChanged() => Changed?.Invoke(this, EventArgs.Empty);
}
