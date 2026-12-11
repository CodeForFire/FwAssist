using CommunityToolkit.Mvvm.ComponentModel;

namespace FwAssist.Helpers.Dokumente;

/// <summary>
/// A Wehr as listed under QUELLE: its name, its server (the link holds a secret and is never shown),
/// what it takes on the phone and when it was updated. <see cref="IsConfirming"/> is set while its
/// ENTFERNEN waits for the second tap.
/// </summary>
public sealed partial class WehrSourceRow(string id, string name, string host, string sizeText, string standText) : ObservableObject
{
    public string Id { get; } = id;

    public string Name { get; } = name;

    public string Host { get; } = host;

    public string SizeText { get; } = sizeText;

    public string StandText { get; } = standText;

    /// <summary>The text asked before the copy goes.</summary>
    public string ConfirmText => $"{Name} vom Telefon löschen? Zum erneuten Laden wird Netz gebraucht.";

    [ObservableProperty]
    private bool _isConfirming;
}
