namespace FwAssist.AppLogic.Services.Wehrdaten;

/// <summary>A Wehr's <c>kontakte.json</c> as read: the day the Wehr last checked it, and its contacts in file order.</summary>
public sealed record Kontaktliste(DateOnly Stand, IReadOnlyList<Kontakt> Eintraege);

/// <summary>
/// One contact. <paramref name="Gruppe"/> is free text and becomes a heading; <paramref name="Themen"/>
/// holds only values of <see cref="KontaktlisteJson.Themen"/>. Every contact has at least one number or
/// an e-mail address.
/// </summary>
public sealed record Kontakt(
    string Name,
    string? Funktion,
    string? Gruppe,
    string? Funkrufname,
    string? Hinweis,
    IReadOnlyList<Telefonnummer> Telefon,
    string? Email,
    IReadOnlyList<string> Themen);

/// <summary>
/// One number of a contact: what kind it is („Mobil“, „Einsatz“), the number as the file writes it,
/// and the <c>tel:</c> URI <see cref="TelUri"/> made of it.
/// </summary>
public sealed record Telefonnummer(string? Art, string Nummer, Uri Tel);
