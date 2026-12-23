namespace FwAssist.Helpers.Zmz;

/// <summary>
/// What the screen says. The wording is our own and states the sources' facts in new sentences;
/// only the telephone numbers, the signal patterns and the texts of signs are taken as they stand.
/// Every line names its source:
/// <list type="bullet">
/// <item>HB: AGBF bund und DFV, Handbuch Zivil-Militärische Zusammenarbeit für Feuerwehren, Teil 1 and Teil 2 (Leitlinien und Entscheidungshilfen), Version 1.0, 2026.</item>
/// <item>TK: the Taschenkarten Phase I and the table "Militärische Begriffe und Verfahren" in Teil 2, Version 1.0 vom 16.10.2026.</item>
/// <item>FU: General Flugsicherheit in der Bundeswehr, Hilfe bei Flugunfällen, 5. Auflage 2026, the general part (pp. 1–17). Its pages per aircraft type are not taken over (#197).</item>
/// <item>GRC: Deutscher Rat für Wiederbelebung, "Wie funktioniert eine Reanimation" (web page). It decides when to resuscitate, not the brochure: the brochure waits for breathing and circulation to be absent, the GRC starts on any breathing that is not normal, Schnappatmung included (#198).</item>
/// <item>INSARAG: INSARAG Guidelines 2026, Volume 3 Operations, 6.4.8 INSARAG Signalling System, as Teil 2 (2.4) names it. The same signals stand in the 2020 Guidelines, Volume II Manual B, 6.4.</item>
/// </list>
/// </summary>
public static class Zmzinhalte
{
    /// <summary>The Feldjäger's national number, which every Taschenkarte says to call.</summary>
    public const string FeldjaegerNummer = "0800 190 9999";

    /// <summary>The Bundeswehr's Offizier vom Unfalldienst, to be told of every Flugunfall.</summary>
    public const string UnfalldienstNummer = "02203 908 6666";

    /// <summary>What a screen reader hears for the Feldjäger's ANRUFEN button.</summary>
    public const string FeldjaegerAnrufen = "Feldjäger anrufen, " + FeldjaegerNummer;

    /// <summary>What a screen reader hears for the Unfalldienst's ANRUFEN button.</summary>
    public const string UnfalldienstAnrufen = "Unfalldienst der Bundeswehr anrufen, " + UnfalldienstNummer;

    /// <summary>Shown and announced when ANRUFEN finds no dialer, such as on a tablet (#199).</summary>
    public const string KeinTelefon = "Kein Telefon: Nummer bitte selbst wählen.";

    public const string SourceNote =
        "Zusammengefasst aus diesen Unterlagen, in eigenen Worten. Keine dieser Stellen hat diese App geprüft oder herausgegeben.";

    /// <summary>Taschenkarten the handbook names but has not filled yet.</summary>
    public const string NochNichtErschienen =
        "Noch nicht erschienen, laut Handbuch in Erstellung: Transport auf Schiene, Hubschrauber, Transportflugzeug, unbemanntes Flugobjekt, Marine-Land-Anlagen, Untertageanlagen, Depots.";

    public const string PhaseHinweis =
        "Alle Karten gelten für Phase I, hybride Bedrohungen. Für die Phasen II bis IV ergänzen AGBF und DFV das Handbuch, wenn sich die Lage ändert.";

    public const string FlugunfallTypenHinweis =
        "Schritte für einzelne Muster, zum Beispiel Kabinendach, Schleudersitz sichern und Gurtschloss, stehen mit Bildern in der Broschüre \"Hilfe bei Flugunfällen\".";

    private const string FeldjaegerAlarmieren = "Feldjäger immer alarmieren: " + FeldjaegerNummer;

    private const string Presse = "Presse- und Medienarbeit macht die Bundeswehr";

    private const string Bevoelkerung = "Warnung der Bevölkerung vor Ort abstimmen";

    private const string Sicherheitsbereich =
        "Richtet das Militär einen militärischen Sicherheitsbereich ein, regelt es dort Absicherung und Zutritt";

    private const string Befehlsstelle =
        "Gemeinsame Befehlsstelle mit Truppe, Feldjägern und Polizei bilden: alle sind aufeinander angewiesen";

    private const string Ablageplatz =
        "Ablageplatz für Waffen und Munition festlegen, Mündungen in sichere Richtung (z. B. Erdwall), bewachen bis zur Übergabe an Vorgesetzte, Feldjäger oder Polizei";

    private const string Uebungsbetrieb =
        "Übungs- oder Gefechtsbetrieb erkennbar an Helm und Schutzweste, Tarnung am Fahrzeug, Antennen nicht nach unten gebunden: dann mehr Gefahr durch Waffen, Beladung, Funk und Selbstschutzanlagen";

    private const string Panzerstahl = "Panzerung verformt sich nicht, sie bricht plötzlich. Teile sind sehr schwer";

    private const string Absicht =
        "Das Ereignis kann absichtlich herbeigeführt sein. Gerade am Anfang versuchen Unbefugte, Ladung zu nehmen oder den Einsatz zu stören";

    private const string Fotoverbot = "In Kasernen gilt Fotografierverbot, auch für Einsatzkräfte";

    private const string Nennstaerke =
        "Übungen, Lehrgänge und Gäste verändern die Zahl der Personen stark: die Nennstärke beweist keine Vollzähligkeit";

    private const string Sonderraeume =
        "Waffenkammern, Munitions- und Betriebsstofflager, Schutzbauten, IT- und Fernmelderäume bringen eigene Gefahren";

    /// <summary>Named on screen, and no more than named.</summary>
    public static IReadOnlyList<string> Sources { get; } =
    [
        "AGBF bund und DFV: Handbuch Zivil-Militärische Zusammenarbeit für Feuerwehren, Teil 1 und Teil 2, Version 1.0, 2026",
        "Taschenkarten Phase I und Militärische Begriffe aus Teil 2, Version 1.0 vom 16.10.2026",
        "General Flugsicherheit in der Bundeswehr: Hilfe bei Flugunfällen, 5. Auflage 2026, allgemeine Hinweise",
        "INSARAG Guidelines 2026, Volume 3: Operations, 6.4.8 INSARAG Signalling System",
        "Deutscher Rat für Wiederbelebung (GRC): Wie funktioniert eine Reanimation (Internetseite)",
    ];

    /// <summary>The source keys a line may carry.</summary>
    public static IReadOnlyList<string> SourceKeys { get; } = ["HB", "TK", "FU", "INSARAG", "GRC"];

    /// <summary>The Taschenkarten of Phase I, in the handbook's order.</summary>
    public static IReadOnlyList<Lagekarte> Lagen { get; } =
    [
        new(
            ZmzLage.UngeschuetztesFahrzeug,
            "Ungeschütztes Fahrzeug",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Militärfahrzeug im Einzelmarsch, ohne besonderen Schutz"),
                    Tk("Zusätzliche Gefahren durch Bewaffnung, Munition, Ausrüstung der Soldaten und Funktechnik"),
                    Tk("Im Friedensbetrieb ist die Bordwaffe entladen und gesichert")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Soldaten als Berater ansprechen"),
                    Tk("Rettungskarten des Fahrzeugs anfragen"),
                    Tk("Kennzeichen den Feldjägern durchgeben, Fachberatung am Telefon holen"),
                    Tk("Dachbereich mit Satellitenfunk und die Wirkrichtung der Bordwaffe meiden"),
                    Tk("Türen prüfen: Minensperre, hydraulische Öffnung"),
                    Tk("Schutzwesten und Waffen der Insassen erkunden")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk(Presse),
                    Tk(Bevoelkerung)),
                Sec(
                    "FÜHRUNG",
                    Tk(Sicherheitsbereich),
                    Tk("Gemeinsame Befehlsstelle mit dem ranghöchsten Soldaten vor Ort, Feldjägern und Polizei")),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren),
                    Tk("Gewicht hoch: eigene Mittel zum Sichern und Unterbauen reichen evtl. nicht, Boden evtl. nicht tragfähig"),
                    Tk("Wenn nötig und die Lage es zulässt: vor der Rettung Schutzweste ablegen oder zerlegen, Handwaffen abnehmen"),
                    Tk("Minensperre nur mit militärischem Fachpersonal öffnen"),
                    Tk("Schwere Türen beim Entfernen sichern, Gefahrenbereich festlegen"),
                    Tk("Zwei Spreizer zugleich ansetzen. Am besten die Scharniere aufspreizen, sonst Trennschleifer oder Schweißbrenner"),
                    Tk(Ablageplatz)),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Uebungsbetrieb),
                    Tk(Panzerstahl)),
            ]),
        new(
            ZmzLage.GeschuetztesFahrzeug,
            "Geschütztes Fahrzeug",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Militärfahrzeug im Einzelmarsch mit geschützter Besatzungszelle oder Panzerung"),
                    Tk("Zusätzliche Gefahren durch Gewicht, Bewaffnung, Selbstschutzanlagen, Funktechnik und Munition"),
                    Tk("Nur die wirklich nötigen Kräfte direkt am Fahrzeug")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Soldaten zu Rettungsöffnungen und Besonderheiten befragen und einbinden"),
                    Tk("Militärische Rettungskarten anfragen"),
                    Tk("Kennzeichen den Feldjägern durchgeben, Beratung anfordern"),
                    Tk("Dachbereich mit Satellitenfunk, Selbstschutzanlagen und Bordwaffe meiden"),
                    Tk("Markierte Rettungsöffnungen an Türen und Luken suchen"),
                    Tk("Türen prüfen: manueller Minenriegel, hydraulische oder elektrische Öffnung"),
                    Tk("Schutzwesten und Waffen der Insassen erkunden"),
                    Tk("Umgebung beobachten: verdächtige Personen?")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk(Presse),
                    Tk(Bevoelkerung)),
                Sec(
                    "FÜHRUNG",
                    Tk("Zuständigkeit für die Gefahrenabwehr nach Landesrecht bleibt"),
                    Tk(Sicherheitsbereich),
                    Tk(Befehlsstelle)),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren),
                    Tk("Gewicht hoch: Mittel zum Sichern reichen evtl. nicht, Boden evtl. nicht tragfähig"),
                    Tk("Schwere Türen und Luken beim Öffnen sichern, Gefahrenbereich festlegen"),
                    Tk("Manuellen Minenriegel nur mit militärischem Fachpersonal öffnen"),
                    Tk("Möglichst zwei Spreizer zugleich. Am besten die Scharniere aufspreizen, sonst Trennschleifer oder Schweißbrenner"),
                    Tk(Ablageplatz),
                    Tk("Wenn nötig und die Lage es zulässt: vor der Rettung Schutzweste ablegen oder zerlegen, Handwaffen abnehmen")),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Uebungsbetrieb),
                    Tk(Panzerstahl),
                    Tk("Gewicht: geschütztes Radfahrzeug etwa 10 bis 20 t, Radpanzer 20 bis 40 t, Panzer 40 bis 70 t")),
            ]),
        new(
            ZmzLage.Kolonne,
            "Militärische Kolonne",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Mehr als drei Fahrzeuge im Verbund: blaue Flagge, das letzte Fahrzeug grüne Flagge"),
                    Tk("Die ganze Kolonne ist eine bewegte Gefahrenlage, nicht nur das Unfallfahrzeug"),
                    Tk("Einzelne Fahrzeuge können bewaffnet oder geschützt sein, Soldaten können Waffen tragen")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Kolonnenführer finden und in die Einsatzleitung holen"),
                    Tk("Anfang, Ende, Zahl und Lage der Fahrzeuge klären, auch weitergefahrene und nachrückende"),
                    Tk("Vollzähligkeit über den Kolonnenführer klären"),
                    Tk("Sonderfahrzeuge erkennen: geschützte Fahrzeuge, Tankfahrzeuge, Busse, Bergefahrzeuge, Trupp für Gefechtsschaden\u00ADinstandsetzung (GSI-Trupp)"),
                    Tk("Waffen, Munition, Pyrotechnik und Selbstschutzanlagen erfragen: Zustand, Menge, Fahrzeug, Wirkrichtung"),
                    Tk("Gefahren- und Absperrbereiche festlegen, Zutritt gemeinsam regeln"),
                    Tk("Mit der Marschkreditnummer an den Fahrertüren bei den Feldjägern Auskunft und Fachberatung holen"),
                    Tk("Umgebung beobachten: verdächtige Personen?")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk("Die Einsatzleitung bleibt bei der Feuerwehr, bis ein militärischer Sicherheitsbereich eingerichtet ist"),
                    Tk("Ob einer eingerichtet wird, entscheidet der militärische Zugführer oder die Feldjäger"),
                    Tk("Der Kolonnenführer führt den Verbund, zählt durch, hat die Fahrzeug- und Ladungsdaten und regelt Halt oder Weitermarsch mit der Feuerwehr"),
                    Tk(Presse),
                    Tk(Bevoelkerung)),
                Sec(
                    "FÜHRUNG",
                    Tk(Sicherheitsbereich),
                    Tk("Im militärischen Sicherheitsbereich führt der militärische Verantwortliche vor Ort"),
                    Tk(Befehlsstelle)),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren + ", Marschkredit bereithalten"),
                    Tk("Bergetrupp, GSI-Trupp oder Technik der Truppe einbinden"),
                    Tk("Nicht betroffene Soldaten können absperren und helfen, nach Absprache mit dem Kolonnenführer"),
                    Tk("Eigene Drohnen der Truppe vorher ankündigen")),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Absicht),
                    Tk("Verbündete Streitkräfte kennzeichnen und beladen anders. Entladene Bordwaffen, gesicherte Selbstschutzanlagen und offene Minenriegel nicht voraussetzen, sondern prüfen")),
            ]),
        new(
            ZmzLage.Munitionstransport,
            "Munitionstransport",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Fährt die Bundeswehr selbst oder eine zivile Spedition, teils in zivilen Fahrzeugen verschiedener Farben"),
                    Tk("Immer mindestens zwei Soldaten als Begleitung"),
                    Tk("Der Transportführer sichert die Munition und darf dazu unmittelbaren Zwang anwenden")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Kennzeichen und Warntafel prüfen: militärischer oder ziviler Transport?"),
                    Tk("Beim Militärfahrzeug den militärischen Führer als Berater in der Einsatzleitung behalten"),
                    Tk("Zutritt und Absperrung gemeinsam regeln, nach GAMS erkunden"),
                    Tk("Beförderungspapiere nach Gefahrgutrecht abgleichen"),
                    Tk("Niemand ansprechbar: mit dem Kennzeichen bei den Feldjägern Auskunft und Fachberatung holen"),
                    Tk("Verpackungen der Munition auf Schäden und Hitze prüfen"),
                    Tk("Umgebung erkunden: weitere Personen, verstreute Ladung?"),
                    Tk("Gefahren- und Absperrbereich einrichten und der Lage anpassen")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk("Presse: beim militärischen Transport das Militär, beim zivilen die Einsatzleitung"),
                    Tk(Bevoelkerung),
                    Tk("Beim militärischen Transport können Soldaten oder Feldjäger einen militärischen Sicherheitsbereich einrichten")),
                Sec(
                    "FÜHRUNG",
                    Tk(Sicherheitsbereich),
                    Tk("Polizei und Feuerwehr stimmen sich eng ab")),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren),
                    Tk("Verhindern, dass der Schaden auf die Ladung übergreift"),
                    Tk("Verpackung deutlich beschädigt oder heiß geworden (dauerhaft über 75 °C, kurz über 200 °C): nur Fachpersonal und Spezialkräfte bergen. GAMS"),
                    Tk("Ablageplatz für unbeschädigte Waffen und Munition festlegen, Mündungen in sichere Richtung, bewachen bis zur Übergabe"),
                    Tk("Den Absperr- und Gefahrenbereich so wenig wie möglich betreten"),
                    Tk("Verhindern, dass jemand Munition oder Teile davon mitnimmt")),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Absicht)),
            ]),
        new(
            ZmzLage.Kampfflugzeug,
            "Absturz Kampfflugzeug",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Besondere Gefahren durch Bewaffnung, Schleudersitz, Sprengschnüre an der Kabine, Betriebs- und Sonderstoffe und Kunststoff mit Glas- oder Kohlenstofffasern (GFK,\u00A0CFK)"),
                    Tk("Bei jedem Absturz die Feldjäger anrufen: " + FeldjaegerNummer),
                    Fu("Allgemeine Hinweise zum Flugunfall: Seite FLUGUNFALL")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Trümmer können weit verstreut sein: Besatzung, Schleudersitze, Zusatztanks"),
                    Tk("Davon ausgehen, dass jeder Platz besetzt war. Nach Ausschuss Fallschirme, Sitze und Überlebensausrüstung abseits des Wracks suchen"),
                    Tk("Trümmern vorsichtig nähern, möglichst mit dem Wind im Rücken: giftige Gase und Dämpfe"),
                    Tk("Waffen- oder Munitionsteile erkannt: Bereich räumen und weiträumig absperren"),
                    Tk("Schleudersitz, Kabinendach, Waffen und Munition nicht berühren und nicht bewegen, Fachkundige fragen. Auch ausgelöste Systeme gelten nicht als sicher"),
                    Tk("Bei Brand nur mit umluftunabhängigem Atemschutz und sichergestellter Dekon hinein"),
                    Tk("Gegen Unbefugte absichern, bei verstreuten Trümmern mehrere Absperrungen"),
                    Tk("Absperrung mit der Polizei abstimmen. Die Bundeswehr übernimmt nach ihrem Eintreffen"),
                    Tk("Betroffene Personen, Gebäude, Straßen und Gewässer erkunden, Ausdehnung des Trümmerfelds feststellen"),
                    Tk("Typ, Nation und Kennung feststellen, Rettungsblatt des Musters nutzen oder bei der Leitstelle erfragen")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk("Flugunfall- und Rettungsteams der Bundeswehr (SAR) werden immer alarmiert und kommen"),
                    Tk(Presse),
                    Tk(Bevoelkerung),
                    Tk("Bis die Bundeswehr da ist, führt die Feuerwehr: Gefahrenbereiche, Zugänge, Kräfte, Abschnitte"),
                    Tk("Danach richten Militär oder Feldjäger einen militärischen Sicherheitsbereich ein")),
                Sec(
                    "FÜHRUNG",
                    Tk("Nach Eintreffen der Bundeswehr übernimmt sie die Gesamtleitung"),
                    Tk("Gemeinsame Befehlsstelle mit dem militärischen Führer, Feldjägern und Polizei"),
                    Tk("Fachberatung nach Lage anfordern")),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren),
                    Tk("Eigene Drohnen nur in Absprache mit der Bundeswehr"),
                    Tk("Großräumig absichern und vom ungünstigsten plausiblen Fall ausgehen. Gefahrenbereich nach Wind und Wirkung, erst nach Fachberatung verkleinern"),
                    Tk("Menschenrettung: nur die nötigen Kräfte, im Trümmerbereich umluftunabhängiger Atemschutz und volle PSA"),
                    Tk("Intaktes Cockpit nicht berühren: keine Griffe, Schalter, Haubenentriegelungen oder Sicherungsstifte. Nicht blind hineingreifen, dort nicht schneiden"),
                    Tk("Waffen und Teile davon nicht berühren, bewegen, öffnen oder abdecken. Aus Abstand kennzeichnen, Lage melden, Spezialkräfte anfordern"),
                    Tk("Brand aus Deckung und Abstand bekämpfen, Kerosin eingrenzen, auf Druckbehälter, heiße Teile und Rückzündung achten"),
                    Tk("CFK- und GFK-Fasern: Haut- und Atemschutz, Fasern feucht binden, nicht kehren oder blasen, nicht schneiden"),
                    Tk("Sofort-Dekon der Kräfte vorsehen, verschmutzte PSA getrennt verpacken, Kanalisation schützen, Löschwasser zurückhalten")),
                Sec(
                    "BESONDERHEITEN",
                    Tk("Fremde Streitkräfte kennzeichnen und beladen anders"),
                    Tk("Keine Freigabe, kein Eingriff: Schleudersitz, Cockpit, unbekannte Munition und Pyrotechnik nur durch Fachpersonal. Menschen nur nach bewusster Abwägung retten, möglichst mit Fachberatung")),
            ]),
        new(
            ZmzLage.Truppenuebungsplatz,
            "Truppenübungsplatz",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Militärischer Bereich, Teile davon evtl. militärischer Sicherheitsbereich"),
                    Tk("Zivile Kräfte fahren die vorher festgelegten Treffpunkte an"),
                    Tk("Jeder Platz hat eine eigene Bundeswehr-Feuerwehr, zivile Kräfte werden oft nachalarmiert")),
                Sec(
                    "ERKUNDUNG",
                    Tk("Nie selbstständig auf das Gelände fahren: militärische Gefahren"),
                    Tk("Geschlossene Schranken nicht umfahren und nicht selbst öffnen"),
                    Tk("Verantwortliche der Kommandantur als Fachkundige in die Einsatzleitung holen"),
                    Tk("Klären, ob der Schießbetrieb eingestellt ist, im Bereich oder auf dem ganzen Platz"),
                    Tk("Rote Flagge oder hochgezogener rot-weißer Kegel oder rote Tonne am Mast: Schießbetrieb mit scharfer Munition"),
                    Tk("Waffe ohne Auskunft über ihren Ladezustand gilt als geladen und schussbereit"),
                    Tk("Prüfen, ob Personen im Einsatzraum sind: Soldaten und Fahrzeuge können getarnt sein, auch am Wochenende und nachts")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk(Presse),
                    Tk(Bevoelkerung),
                    Tk("Beim Schießen ist der Sicherheitsoffizier (je eine rote Armbinde rechts und links) für die Waffen der Truppe verantwortlich"),
                    Tk("Für den Schießbetrieb auf dem Platz und seine Gefahrenbereiche ist die Schießsicherheit verantwortlich (rot-weiß-rote Armbinde, Range Control)")),
                Sec(
                    "FÜHRUNG",
                    Tk("Absicherung und Zutritt regelt die Bundeswehr"),
                    Tk("Die Einsatzleitung hat die Bundeswehr, die Bundeswehr-Feuerwehr kann einen Abschnitt führen"),
                    Tk("Gemeinsame Kommunikation aller Kräfte sicherstellen"),
                    Tk(Befehlsstelle)),
                Sec(
                    "MASSNAHMEN",
                    Tk(FeldjaegerAlarmieren),
                    Tk(Ablageplatz)),
                Sec(
                    "BESONDERHEITEN",
                    Tk("Treffpunkte und Abläufe vorher mit Kommandantur und Bundeswehr-Feuerwehr planen"),
                    Tk("Die Schießsicherheit weist alle Kräfte auf dem Platz in Munition, Gefahren- und Absperrbereiche und Kennzeichnungen ein"),
                    Tk("Tarnung und Tarnlicht: Personen und Fahrzeuge sind schlecht zu sehen"),
                    Tk("Zu erwarten: Blindgänger, Ruinen, Holzeinschlag, Drahtsperren, Kampfstände, schlechte Wege, getarnte Fahrzeuge ohne Licht, verschmutzte Fahrbahn, Wild")),
            ]),
        new(
            ZmzLage.Kaserne,
            "Kaserne",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("In der Regel militärischer Sicherheitsbereich. Das Militär kontrolliert den Zugang zur Kaserne und zu einzelnen Gebäuden und kann ihn verweigern"),
                    Tk("Mehrere Einheiten: Verantwortlicher der Einheit und der Kaserne können verschiedene Personen sein"),
                    Tk("Ohne eigene Bundeswehr-Feuerwehr ist die örtliche Feuerwehr zuständig. Alarm- und Ausrückeordnung gemeinsam planen und üben")),
                Sec(
                    "ERKUNDUNG",
                    Tk("An der Wache klären: Gebäude- oder Hallennummer, sicherer Bereitstellungsraum, Anfahrt und Rückzugsweg, Lotse"),
                    Tk("Gebäudeverantwortliche und Feuerwehrpläne an der Wache verlangen"),
                    Tk("Nutzung des Gebäudes feststellen"),
                    Tk("Immer erfragen, ob Waffen, Munition, Pyrotechnik oder Sprengmittel im Gefahrenbereich sind"),
                    Tk("Militärischen Wert der Sachen erfragen, er kann vom Sachwert abweichen"),
                    Tk("Bauliche Sicherungen prüfen: massive Türen, Schutzbauten, unterirdische Anlagen, Zutrittskontrolle, Lüftung, lange Wege, kein Funk"),
                    Tk("Löschwasser erfragen, teils gibt es eine eigene Versorgung")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk("Die Bundeswehr regelt Führung, Ordnung, Zutritt und Vollzähligkeit und stellt kundige Verbindungspersonen"),
                    Tk(Presse),
                    Tk("Waffen, Munition, ABC-Stoffe und militärische Sonderanlagen beurteilt, bedient und gibt nur Fachpersonal der Bundeswehr frei")),
                Sec(
                    "FÜHRUNG",
                    Tk("Gemeinsame Befehlsstelle mit dem Offizier vom Wachdienst und dem militärischen Führer am Einsatzort"),
                    Tk("Ohne Bundeswehr-Feuerwehr führt die Feuerwehr die Gefahrenabwehr und legt Gefahren- und Absperrbereiche fest")),
                Sec(
                    "MASSNAHMEN",
                    Tk("Dienstbetrieb im Einsatzbereich möglichst einstellen lassen"),
                    Tk("Waffen, Waffensysteme und Munition möglichst von der Bundeswehr bergen und bewachen lassen")),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Fotoverbot),
                    Tk(Nennstaerke),
                    Tk(Sonderraeume)),
            ]),
        new(
            ZmzLage.Flugfeld,
            "Flugfeld",
            [
                Sec(
                    "ALLGEMEINES",
                    Tk("Flugbetriebsbereich (Rollwege, Landebahn) und Kasernenbereich. Außerhalb des Flugbetriebs gilt die Karte Kaserne"),
                    Tk("Das Militär kontrolliert den Zugang zu Gelände, Bereichen und Gebäuden und kann ihn verweigern"),
                    Tk("Jedes Flugfeld der Bundeswehr hat eine Bundeswehr-Feuerwehr. Zusammenarbeit nach Landesrecht und gemeinsamer Alarm- und Ausrückeordnung, regelmäßig üben")),
                Sec(
                    "ERKUNDUNG",
                    Tk("An der Wache klären: Gebäude- oder Hallennummer, sicherer Bereitstellungsraum, Anfahrt und Rückzugsweg, Lotse"),
                    Tk("Flugbetriebsbereich nur auf Anweisung oder mit militärischem Lotsen befahren"),
                    Tk("Gebäudeverantwortliche und Feuerwehrpläne an der Wache verlangen"),
                    Tk("Den verantwortlichen militärischen Führer an der Einsatzstelle feststellen"),
                    Tk("Nutzung des Gebäudes feststellen"),
                    Tk("Immer erfragen, ob Waffen, Munition, Pyrotechnik oder Sprengmittel im Gefahrenbereich sind"),
                    Tk("Militärischen Wert der Sachen erfragen, er kann vom Sachwert abweichen"),
                    Tk("Bauliche Sicherungen prüfen: massive Türen, Schutzbauten, unterirdische Anlagen, Zutrittskontrolle, Lüftung, lange Wege, kein Funk"),
                    Tk("Löschwasser erfragen, teils gibt es eigene Systeme und Zisternen")),
                Sec(
                    "ZUSTÄNDIG",
                    Tk("Die Bundeswehr stellt eine Notdienstgruppe: Leiter Flugbetrieb, Flugsicherheitsoffizier, Sanitäter, Einsatzleiter der Bundeswehr-Feuerwehr, Luftfahrttechnik"),
                    Tk("Die Bundeswehr regelt Führung, Ordnung, Zutritt und Vollzähligkeit. Erster Ansprechpartner ist der Offizier vom Wachdienst an der Wache"),
                    Tk(Presse),
                    Tk("Waffen, Munition, ABC-Stoffe und militärische Anlagen beurteilt, bedient und gibt nur Fachpersonal der Bundeswehr frei")),
                Sec(
                    "FÜHRUNG",
                    Tk("Im Flugbetriebsbereich hat die Bundeswehr die Einsatzleitung, die Bundeswehr-Feuerwehr die technische Einsatzleitung")),
                Sec(
                    "MASSNAHMEN",
                    Tk("Flugbetrieb nach Rücksprache möglichst einstellen lassen"),
                    Tk("Waffen und Waffensysteme möglichst von der Bundeswehr bergen und bewachen lassen"),
                    Tk("Ablageplatz für Waffen und Munition festlegen, ihre mögliche Wirkung beachten, bewachen bis zur Übergabe"),
                    Tk("Militärischen Sicherheitsbereich und Gefahren- oder Absperrbereich eindeutig kennzeichnen")),
                Sec(
                    "BESONDERHEITEN",
                    Tk(Fotoverbot),
                    Tk(Nennstaerke),
                    Tk(Sonderraeume)),
            ]),
    ];

    /// <summary>The general part of "Hilfe bei Flugunfällen".</summary>
    public static IReadOnlyList<Section> Flugunfall { get; } =
    [
        Sec(
            "GAMS",
            Fu("Gefahr erkennen: Militärische Luftfahrzeuge können Munition an Bord haben"),
            Fu("Bei Brand werden immer gefährliche Stoffe frei: Dämpfe, Fasern"),
            Fu("Auslaufender Kraftstoff kann sich an heißen Triebwerksteilen jederzeit entzünden"),
            Fu("Absichern: mindestens 300 m Abstand"),
            Fu("Abstand nach Wind und Gefahr vergrößern, bei Munition bis 1500 m"),
            Fu("Menschen retten: Eigenschutz gegen Atemgifte, scharfe Bruchkanten und giftige Stoffe"),
            Fu("Verletzte so schnell wie möglich aus dem Gefahrenbereich oder in Deckung bringen"),
            Fu("Die Besatzung kann sich mit dem Schleudersitz gerettet haben: Fläche absuchen"),
            Fu("Spezialkräfte anfordern und den Offizier vom Unfalldienst der Bundeswehr informieren: " + UnfalldienstNummer)),
        Sec(
            "UNFALLSTELLE BETRETEN",
            Fu("Reißfeste Schutzkleidung mit Kapuze, Stiefel, Handschuhe mit Lederbesatz"),
            Fu("Atemschutz gegen Staub und Brandrückstände, auch nach dem Löschen. Mindestens Maske mit Aktivkohlefilter"),
            Fu("Von der Seite arbeiten, aus der der Wind kommt"),
            Fu("Auf der Unfallstelle nicht essen, trinken oder austreten: dazu hinaus und Schutzkleidung ablegen"),
            Fu("Kleidung außerhalb abwaschen oder abstauben, in Behältern sammeln"),
            Fu("Laufen die Triebwerke noch: Abstand. Vor dem Triebwerk nur mit Seilsicherung"),
            Fu("Nicht unnötig bei außen angebrachten Behältern und Tanks aufhalten")),
        Sec(
            "GEFAHREN",
            Fu("Gebrochener Faserverbund schneidet wie Glas, sein Staub reizt Haut, Augen und Atemwege"),
            Fu("Glasfasern schmelzen im Feuer. Aramid- und Kohlefasern überstehen es und sind lungengängig, Kohlefasern zudem starr und scharf. Verbrannte und zersplitterte Kohlefasern setzen viele Partikel frei"),
            Fu("Staub gilt als größtes Risiko, eingeatmet wie geschluckt"),
            Fu("Brandgase können hochgiftig sein und sich unsichtbar in Mulden sammeln"),
            Fu("Batterien: ätzend und giftig. Isolierungen, Gummi und Kunststoff: giftiger Rauch und giftige Asche"),
            Fu("Hochdruckbehälter können noch unter Druck stehen. Reiner Sauerstoff: heftige Verbrennungen"),
            Fu("Radioaktive Teile sind intakt kaum gefährlich, verbrannt als Staub oder Asche aber giftig"),
            Fu("Fracht ist oft nicht richtig deklariert"),
            Fu("Leichen und Toilettenabfälle können Krankheitserreger übertragen")),
        Sec(
            "HYDRAZIN (UN 2030)",
            Fu("Nur in der F-16: etwa 26 Liter als Treibstoff des Notstromaggregats, Tank oben im Rumpf vor dem rechten Flügel"),
            Fu("Klar, farblos, riecht nach Ammoniak. Giftige Gase, kann sich selbst entzünden, stark ätzend"),
            Fu("Jeden Unfall einer F-16 so behandeln, als sei der Tank beschädigt: Schutzhandschuhe, Schutzkleidung, Atemschutz"),
            Fu("Bundeswehr-Feuerwehr holen, Unfallstelle nicht betreten"),
            Fu("30 m um den Bereich absperren, in Windrichtung 100 m frei von Personen halten"),
            Fu("Brand mit Schaum oder Pulver löschen, Dämpfe mit Sprühstrahl niederschlagen"),
            Fu("Neutralisieren mit Chlorkalk (Calciumhypochlorit)"),
            Fu("Erste Hilfe: aus dem Bereich bringen, Kleidung sofort ausziehen, Augen mindestens 15 Minuten spülen, Haut mit viel Wasser und Seife waschen, schnell zum Arzt")),
        Sec(
            "MUNITION",
            Fu("Munition und Teile davon nie berühren, bewegen oder aufheben, nicht einmal mit dem Fuß anstoßen: Lebensgefahr"),
            Fu("Größtmöglichen Abstand halten"),
            Fu("Zelle, Tragflächen, Schleudersitze und Kabinendächer enthalten schwer erkennbare Kartuschen, Treibsätze und Sprengschnüre: nicht berühren"),
            Fu("Auch Übungsmunition (\"Üb\", \"Übung\", lichtblau) kann Sprengstoff enthalten"),
            Fu("Auch zerstörte Munition ist gefährlich"),
            Fu("Fundort absperren, mit Trassierband kennzeichnen, nachrückende Kräfte informieren")),
        Sec(
            "BEFREIEN UND ERSTE HILFE",
            Fu("Militärflugzeuge haben Druckkabinen: Türen vorsichtig öffnen"),
            Fu("Am schnellsten durch die gekennzeichneten Türen und Notausstiege, mit Notgriff oder an der markierten Stelle eingeschlagen"),
            Fu("Gurtschlösser tragen meist eine Anleitung. Lässt sich das Schloss nicht öffnen: Gurte durchschneiden"),
            Fu("Verbindungen von Maske und Bekleidung zum Luftfahrzeug lösen, Stehhaltegurte über die Schnelltrennkupplung an der Weste"),
            Fu("Atemmaske immer zuerst abnehmen: Erstickungsgefahr"),
            Fu("Helm und Maske mit Rücksicht auf die Halswirbelsäule abnehmen"),
            new("Prüfen: reagiert die Person auf Ansprechen und Schütteln, atmet sie normal?", "GRC"),
            new("Bewusstlos und atmet normal: vorsichtig in die Seitenlage, Atmung immer wieder prüfen. Im Zweifel Herzdruckmassage", "GRC"),
            new("Bewusstlos und keine normale Atmung, auch nur Schnappatmung: sofort Herzdruckmassage beginnen", "GRC"),
            Fu("Schock bekämpfen: Schocklage, Blutung stillen, Decke"),
            Fu("Brüche ruhigstellen, Brandwunden keimfrei abdecken, Wärme erhalten")),
        Sec(
            "UNFALLSTELLE SICHERN",
            Fu("Wrackteile nur zur Menschenrettung oder Brandbekämpfung bewegen: sie zeigen die Ursache"),
            Fu("Tote und Leichenteile nicht bewegen, abdecken und kennzeichnen"),
            Fu("Flugdatenschreiber sind meist orange und können herausgebrochen sein, manche nur tennisballgroß"),
            Fu("Personalien aller Zeugen und eingesetzten Kräfte notieren"),
            Fu("Schaulustige fernhalten, keine Teile mitnehmen lassen"),
            Fu("Keine Fotos oder Videos: Sie können Sicherheitsinteressen Deutschlands verletzen. Zeugen und Kräfte darauf hinweisen"),
            Fu("Treffen militärische oder zivile Notdienste ein, übernehmen deren Einsatzleiter in Absprache die Gesamtleitung")),
    ];

    /// <summary>The rules of conduct and the Leitlinien of Teil 2, with the phases of Teil 1.</summary>
    public static IReadOnlyList<Section> Regeln { get; } =
    [
        Sec(
            "FÜR ALLE KRÄFTE",
            Hb("Eigenschutz geht immer vor"),
            Hb("Umgebung beobachten. Verdächtige Personen, auch falsche Einsatzkräfte, Gegenstände und Vorgänge sofort über die Führung melden"),
            Hb("Fahrzeuge mit Abstand zur Einsatzstelle und zueinander abstellen, in Richtung des Rückzugswegs, möglichst in Deckung"),
            Hb("Fahrzeuge und Geräte nie unbeaufsichtigt lassen. Nicht mehr gebrauchtes Gerät gleich wieder verlasten"),
            Hb("Private Handys im Einsatzraum und Bereitstellungsraum mindestens im Flugmodus, WLAN und Bluetooth aus. Besser gar nicht mitnehmen"),
            Hb("Untereinander nur über BOS-Digitalfunk sprechen"),
            Hb("Bei Beteiligung der Streitkräfte keine Fotos oder Videos von Einsatzstelle, Fahrzeugen, Wegen oder Bereitstellungsräumen. Nichts über private Kanäle wie WhatsApp teilen"),
            Hb("Militärisches Gerät nicht bewegen, öffnen oder abschalten. Zu unbekannten Waffen, Anbauten und Systemen Abstand halten"),
            Hb("Militärischen Führer vor Ort feststellen, Fachpersonal einbinden"),
            Hb("Mit Feldjägern oder Militärpolizei immer Informationen austauschen. Ist keiner vor Ort: " + FeldjaegerNummer),
            Hb("Die Bundeswehr-Feuerwehr kann auch außerhalb militärischer Liegenschaften helfen, auf Anforderung")),
        Sec(
            "FÜR FÜHRUNGSKRÄFTE",
            Hb("Die zivile Führung bleibt. Die Einsatzleitung hat die Feuerwehr mit der Polizei, bis ein militärischer Sicherheitsbereich eingerichtet ist. Darin führen die Streitkräfte"),
            Hb("Verbindung zum zuständigen Ansprechpartner der Streitkräfte herstellen und halten"),
            Hb("Die Truppe hat oft keinen BOS-Funk: eine Verbindungsperson mit Funk zu ihr schicken. Gemeinsame Befehlsstelle anstreben"),
            Hb("Nur die nötigen Kräfte einsetzen, alle anderen bleiben in Bereitstellung"),
            Hb("Gleich zu Beginn Signale für Rückzug, Deckung und Entwarnung festlegen, siehe SIGNALE"),
            Hb("Sicheren Rückzugsort und Rückzugsweg festlegen, allen sagen, mit den Streitkräften abstimmen und laufend prüfen"),
            Hb("Ist kein Rückzug mehr möglich: hinter oder unter festen Objekten Deckung suchen"),
            Hb("Über Abbruch entscheidet die eigene Führungskraft. Ist die Sicherheit der Kräfte nicht mehr zu halten: abbrechen, allen sagen, Rückzug abstimmen"),
            Hb("Jederzeit wissen, wer wo ist. Am Rückzugsort Vollzähligkeit prüfen"),
            Hb("Nach Lage Kräfte zur Beobachtung von Gelände und Luftraum abstellen, mit Polizei und Streitkräften abgestimmt"),
            Hb("Eigene Drohnen vorher allen Beteiligten ankündigen, sonst Fehlalarm"),
            Hb("Unbekannte Luftfahrzeuge, auch Drohnen, nahe der Einsatzstelle sofort melden")),
        Sec(
            "PHASE I: HYBRIDE BEDROHUNGEN",
            Hb("Mit Sabotage, mutwilliger Beschädigung und Störung rechnen. Vermutete Sabotage und Falschmeldungen sofort der Einsatzleitung melden"),
            Hb("Lagebild gleich nach Ankunft erstellen und fortführen, mit Polizei und Streitkräften abgestimmt"),
            Hb("Auch zivile Kräfte können Ziel sein, der Schutz der Genfer Konventionen ist nicht sicher"),
            Hb("Zweitschläge (Second Hit), Sprengfallen, Minen und Zeitzünder sind möglich. Verdacht sofort melden"),
            Hb("Bei chemischen, biologischen, radiologischen und nuklearen Gefahren (CBRN), militärisch oder zivil, gelten GAMS und FwDV 500"),
            Hb("Die eigene Wache schützen: Zugang, Einbruch- und Brandmeldung, Zufahrt, Strom, Wasser, Kommunikation. 72 Stunden Autarkie anstreben. Schwachstellen nicht herumerzählen")),
        Sec(
            "DIE VIER PHASEN",
            Hb(PhaseHinweis),
            Hb("Phase I, hybride Bedrohungen: Desinformation, Spionage, Cyberangriffe, Sabotage und Anschläge, verdeckt und über Jahre. Taschenkarten grün"),
            Hb("Phase II, Krise und Aufmarsch an den NATO-Außengrenzen: mehr Sabotage gegen Truppenbewegungen, erste Fluchtbewegungen. Taschenkarten gelb"),
            Hb("Phase III, Bündnisverteidigung und Übergang zur Landesverteidigung: Angriffe auf das Bündnisgebiet, einzelne auch auf Deutschland. Taschenkarten orange"),
            Hb("Phase IV, Landesverteidigung: Kampfhandlungen in Deutschland, Verteidigungsfall. Taschenkarten rot")),
    ];

    /// <summary>The three INSARAG signals.</summary>
    public static IReadOnlyList<Signal> Signale { get; } =
    [
        new(
            "RÄUMEN",
            "Evacuate",
            "Drei kurze Töne, je 1 Sekunde, wiederholt bis alle draußen sind",
            "Sofort den Gefahrenbereich verlassen und zum Rückzugsort",
            [Ton.Kurz, Ton.Kurz, Ton.Kurz],
            true),
        new(
            "RUHE, ARBEIT EINSTELLEN",
            "Cease Operations – Quiet",
            "Ein langer Ton, 3 Sekunden",
            "Arbeit sofort einstellen, Maschinen aus, still sein",
            [Ton.Lang],
            false),
        new(
            "WEITERARBEITEN",
            "Resume Operations",
            "Ein langer und ein kurzer Ton",
            "Die Arbeit wieder aufnehmen",
            [Ton.Lang, Ton.Kurz],
            false),
    ];

    /// <summary>What goes with the signals, from the handbook and the INSARAG Guidelines.</summary>
    public static IReadOnlyList<Section> SignalRegeln { get; } =
    [
        Sec(
            "FESTLEGEN",
            Hb("Zu Beginn für alle Kräfte einheitliche Signale für Rückzug, sofort in Deckung und Entwarnung festlegen und bekanntgeben, mit den Streitkräften abgestimmt"),
            Hb("Das Handbuch empfiehlt dafür die Signale der INSARAG"),
            Hb("Für \"sofort in Deckung\" hat INSARAG kein Signal: vor Ort festlegen"),
            Hb("Rückzugsort und Rückzugsweg festlegen und allen sagen")),
        Sec(
            "GEBEN",
            new("Mit Drucklufthorn oder anderem lauten Signalgeber, griffbereit", "INSARAG"),
            new("Alle Kräfte vorher einweisen, bei mehreren Einheiten auf einer Einsatzstelle erst recht", "INSARAG"),
            new("Auf jedes Signal sofort reagieren", "INSARAG")),
    ];

    /// <summary>The table "Militärische Begriffe und Verfahren" in Teil 2.</summary>
    public static IReadOnlyList<Begriff> Begriffe { get; } =
    [
        new(
            "Minenverriegelung, Minensperre",
            "Zusätzliche Verriegelung an Türen und Luken geschützter Fahrzeuge, damit sie bei Unfall oder Explosion nicht aufspringen. Die schweren Türen öffnen oft hydraulisch, elektrisch, mit Kurbel oder viel Kraft.",
            "Mit vorgelegtem Riegel kaum mit Rettungsgerät zu öffnen. Erfragen, wie Tür und Riegel funktionieren und wie man den Riegel von außen öffnet. Bei klemmender Tür fahrzeugkundiges Personal holen, Notentriegelung nutzen, nicht blind Gewalt anwenden."),
        new(
            "Kennzeichnung militärischer Funktionsträger",
            "Offizier vom Wachdienst (OvWa): führt die Wache, Ansprechpartner für Zutritt und Sicherung, bei Heer und Luftwaffe silberne Schulterschnur. Spieß (Kompaniefeldwebel): kennt Personal und Versorgung, gelbe Schulterschnur. Schießsicherheit (Range Control): Armbinde rot-weiß-rot, kennt Platz, Munition und Gefahren. Sicherheitsoffizier beim Schießen: je eine rote Armbinde rechts und links. Wache: meist weiße Armbinde \"WACHE\".",
            "Wo möglich einbinden. Die Kennzeichen helfen bei der Orientierung, ersetzen aber nicht, dass sich jeder vorstellt und seine Funktion klärt."),
        new(
            "Panzerung",
            "Schutz gegen Beschuss, Splitter, Minen und Explosionen an Türen, Scheiben, Boden und Hülle, macht das Fahrzeug sehr schwer. Passive Panzerung ist gehärteter Stahl, evtl. mit Abstandsblechen. Reaktive Panzerung trägt aufgeschraubten Sprengstoff.",
            "Reaktive Panzerung lässt sich nicht spreizen oder verformen. Passive kaum verformen: Scharniere aufbrechen ist am wirksamsten, evtl. Scharniere schneiden. Panzerstahl lässt sich kaum trennen. Gewicht der Teile beachten: eine Tür hält niemand allein."),
        new(
            "Geschützt oder gepanzert",
            "Geschützt: meist Rad- oder Transportfahrzeug mit geschützter Besatzungszelle, je nach Typ gegen Minen, Sprengfallen oder Handwaffen. Gepanzert: die Panzerung prägt das ganze Fahrzeug, etwa Kampf-, Transport- oder Bergefahrzeug.",
            "Der Begriff sagt nichts über Schutzstufe, Bewaffnung oder Rettungswege. Immer den genauen Typ feststellen."),
        new(
            "GSI-Trupp, Tech-Trupp",
            "Gefechtsschadeninstandsetzung: mobile Instandsetzer, die ausgefallene Militärfahrzeuge wieder fahrbereit machen. Der Tech-Trupp begleitet die Einheit.",
            "Gute Ansprechpartner zu Aufbau, Systemen, Notzugängen, Sicherung und Bergung. Sie ersetzen weder Feuerwehr noch Rettungsdienst noch Kampfmittelräumung."),
        new(
            "Flugsicherheitsoffizier",
            "Fachverantwortlicher für die Sicherheit des militärischen Flugbetriebs. Führt bei Flugunfällen die Notdienstgruppen und unterstützende Kräfte.",
            "Bei Flugunfällen früh einbinden. Gefahren am Luftfahrzeug zusätzlich mit Besatzung, Technik und Bundeswehr-Feuerwehr klären."),
        new(
            "Kampfbeladung",
            "Mitgeführter Vorrat an Munition und Wirkmitteln eines Soldaten, Fahrzeugs oder Waffensystems für den Gefechtseinsatz. In Deutschland nur im Übungsbetrieb.",
            "Bei Brand oder Unfall mit Munition, Granaten, Lenkflugkörpern und Pyrotechnik rechnen. Abstand, Deckung und Vorgehen mit Fachpersonal oder Bundeswehr-Feuerwehr abstimmen, bis Art und Menge klar sind."),
        new(
            "Selbstschutzanlage",
            "Schützt ein Militärfahrzeug, zum Beispiel mit Laser- und Infrarotwarnern und Nebelwerfern. Moderne Anlagen lösen bei erkannter Bedrohung selbst aus.",
            "Werfer können nach Unfall oder Brand noch geladen sein. Nicht vor die Ausstoßrichtung treten, nichts bedienen, eingewiesenes Personal abschalten lassen. Nicht mit der Selbstschutzanlage eines Löschfahrzeugs verwechseln."),
        new(
            "Zeichen auf Truppenübungsplätzen",
            "Rote Tonne am Mast an der Zufahrt, hochgezogen: Schießbetrieb. Geschlossene Schranke: Schießbetrieb oder akute Lebensgefahr, nicht betreten. Rote Flagge beim Schützen oder Waffensystem: Waffe geladen oder feuerbereit. Schild \"Militärischer Sicherheitsbereich – Unbefugtes Betreten verboten\": gesperrt, Zutritt wird notfalls mit Zwang verhindert. Schild \"Achtung Blindgänger – Betreten verboten – Lebensgefahr\": munitionsbelastete Fläche.",
            "Auch bei Brand oder Unfall nicht selbst in gesperrte Bereiche. Range Control, Leit- und Kontrollstelle oder Kommandantur anrufen, Schießbetrieb einstellen und Anfahrt und Einsatzraum ausdrücklich freigeben lassen."),
        new(
            "Bundeswehr-Feuerwehr",
            "Zivile Feuerwehr des Bundes an Standorten mit besonderen militärischen Risiken oder Geheimhaltung: Militärflugplätze, Truppenübungsplätze, Untertage- und Marineanlagen, Logistik und Technik.",
            "Zuständigkeit und Führung an der Einsatzstelle ausdrücklich klären."),
        new(
            "Marschkredit",
            "Militärische Genehmigung für einen Marsch oder Transport auf öffentlichen Straßen mit Route, Zeit und Auflagen. Die Nummer steht an beiden Seiten der Fahrzeuge.",
            "Ordnet Fahrzeuge einem Marsch zu. Über die Feldjäger gibt es damit weitere Auskünfte. Sie sagt nichts Verlässliches über Ladung, Munition oder Gefahrstoffe."),
        new(
            "Schutzweste",
            "Schutz- und Trageausstattung der Soldaten, mit Platten etwa 12 kg. Daran hängen Funkgerät und Taschen für Magazine, Granaten, Nebeltöpfe oder Sanitätsmaterial.",
            "Behindert Bewegung und Rettung: wenn die Lage es zulässt, vor der Rettung ablegen, über die rot markierte Zugschlaufe an der Schulter. Weste mit Munition, Granaten oder Nebeltöpfen bergen, nichts aus den Taschen nehmen, bewachen bis zur Übergabe an Vorgesetzte, Feldjäger oder Polizei."),
        new(
            "Waffensystem",
            "Großgerät zum Kampf, etwa Panzer, Radaranlagen, Kampfjets oder Fahrzeuge mit Bordkanone.",
            "Gefahren sind ohne Fachkenntnis kaum zu erkennen. Soldaten mit Systemkenntnis in die Entscheidung holen."),
        new(
            "Militärischer Sicherheitsbereich",
            "Besonders schutzbedürftige Bundeswehr-Einrichtungen, für die Öffentlichkeit gesperrt. Wache und Sicherheitskräfte haben dort gesetzliche Eingriffsrechte. Darin kann es weitere Sperrzonen geben.",
            "Auf Warntafeln achten. Zufahrt und Bewegung darin absprechen, sie können eingeschränkt werden."),
        new(
            "Rettungskarten für Militärfahrzeuge",
            "Ähnlich den Rettungskarten ziviler Fahrzeuge, nach VG 96946-2. Nicht öffentlich und nicht für jedes Fahrzeug. Ohne Umbauten, Einbauten und Beladung des einzelnen Fahrzeugs.",
            "Bei der Truppe vor Ort oder den Feldjägern nachfragen, evtl. digital. Ersetzen nicht Erkundung und Befragung der Truppe."),
    ];

    private static Section Sec(string title, params Line[] lines) => new(title, lines);

    private static Line Tk(string text) => new(text, "TK");

    private static Line Hb(string text) => new(text, "HB");

    private static Line Fu(string text) => new(text, "FU");
}
