using FwAssist.AppLogic.Services.Documents;

namespace FwAssist.Helpers.Dokumente;

/// <summary>A file as listed: the Wehr it belongs to, its name and "1,2 MB · 01.12.2026" (just the size when the date is unknown).</summary>
public sealed record DocumentRow(string WehrId, SharedDocument Document, string Name, string Detail)
{
    /// <summary>What a screen reader says for the row: both lines as one stop.</summary>
    public string AccessibleName => $"{Name}. {Detail}";
}
