using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Motorsaege;

/// <summary>The abbreviations this helper shows, for the title bar's list (#280).</summary>
public static class MotorsaegeAbkuerzungen
{
    public static IReadOnlyList<Abkuerzung> Alle { get; } =
    [
        new("AFZ", "Allgemeine Forstzeitschrift", nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.Sicherheit)),
        new("BayFwG", "Bayerisches Feuerwehrgesetz", nameof(MotorsaegeSeite.Einsatz)),
        new("BaySF", "Bayerische Staatsforsten", nameof(MotorsaegeSeite.ModulA), nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.Sicherheit), nameof(MotorsaegeSeite.Einsatz)),
        new("BBV", "Bayerischer Bauernverband", nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.Sicherheit)),
        new("BHD", "Brusthöhendurchmesser: Stammdurchmesser in 1,30\u00A0m Höhe", nameof(MotorsaegeSeite.ModulA), nameof(MotorsaegeSeite.ModulB)),
        new("DGUV", "Deutsche Gesetzliche Unfallversicherung", nameof(MotorsaegeSeite.ModulA), nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.ModulC), nameof(MotorsaegeSeite.ModulD), nameof(MotorsaegeSeite.Einsatz)),
        new("FAZ", "Forstliches Ausbildungszentrum", nameof(MotorsaegeSeite.ModulB)),
        new("FBZ", "Forstliches Bildungszentrum", nameof(MotorsaegeSeite.ModulA), nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.Sicherheit)),
        new("HMS", "Halbmastwurfsicherung: Karabinerform für diesen Knoten", nameof(MotorsaegeSeite.ModulD)),
        new("IMS", "Schreiben des bayerischen Innenministeriums", nameof(MotorsaegeSeite.ModulC)),
        new("KUVB", "Kommunale Unfallversicherung Bayern", nameof(MotorsaegeSeite.ModulC), nameof(MotorsaegeSeite.ModulD), nameof(MotorsaegeSeite.Sicherheit), nameof(MotorsaegeSeite.Einsatz)),
        new("KWF", "Kuratorium für Waldarbeit und Forsttechnik, vergibt Prüfzeichen", nameof(MotorsaegeSeite.Sicherheit)),
        new("LWF", "Bayerische Landesanstalt für Wald und Forstwirtschaft", nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.ModulD), nameof(MotorsaegeSeite.Einsatz)),
        new("PSA", "Persönliche Schutzausrüstung", nameof(MotorsaegeSeite.Sicherheit)),
        new("SVLFG", "Sozialversicherung für Landwirtschaft, Forsten und Gartenbau", nameof(MotorsaegeSeite.ModulB), nameof(MotorsaegeSeite.ModulC), nameof(MotorsaegeSeite.ModulD)),
    ];
}
