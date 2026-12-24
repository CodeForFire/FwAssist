using FwAssist.AppLogic.Referenz;

namespace FwAssist.Helpers.Erstmassnahmen;

/// <summary>
/// What the screen says (#117). The wording is our own and restates the sources' rules; every
/// section names its source on screen, down to the section of the FwDV:
/// <list type="bullet">
/// <item>FwDV 500 "Einheiten im ABC-Einsatz", Stand Januar 2022 (final version of 1 April 2022).</item>
/// <item>The Fachausschuss Einsatz und Taktik of DFV and AGBF, information "Aktuelle Änderungen im
/// Gefahrgutrecht" of 4 February 2025, on the electronic Beförderungspapier.</item>
/// </list>
/// What a Stoff needs is left to Kennzeichnungen and TUIS, and how a Dekon-Platz is built to the
/// Dekon-Platz helper: this one carries the rules that hold before the Stoff is known.
/// <para>A number and its unit are joined by a no-break space, so a phone never wraps them apart.</para>
/// </summary>
public static class Erstmassnahmeninhalte
{
    /// <summary>The no-break space between a number and its unit.</summary>
    public const string Nbsp = "\u00A0";

    public const string FwDv = "FwDV" + Nbsp + "500 (2022)";

    public const string Dfv = "DFV/AGBF, Information vom 4." + Nbsp + "Februar 2025";

    /// <summary>The sources in full, listed under every tab.</summary>
    public static IReadOnlyList<string> Quellen { get; } =
    [
        "FwDV 500 „Einheiten im ABC-Einsatz“, Stand Januar 2022",
        "Fachausschuss Einsatz und Taktik der deutschen Feuerwehren (DFV/AGBF): Aktuelle Änderungen im Gefahrgutrecht, Information vom 4. Februar 2025",
    ];

    public const string SourceNote =
        "In eigenen Worten zusammengefasst. Keine dieser Stellen hat diese App geprüft oder herausgegeben.";

    public static IReadOnlyList<ReferenzAbschnitt> Gams { get; } =
    [
        new(
            "GAMS-REGEL",
            [
                new("G", "Gefahr erkennen"),
                new("A", "Absperren"),
                new("M", "Menschenrettung durchführen"),
                new("S", "Spezialkräfte alarmieren"),
            ],
            [
                "Das schafft auch die erste Einheit ohne ABC-Ausbildung und -Ausrüstung.",
                "Spezialkräfte sofort nachfordern. Dafür ist der Einsatzleiter verantwortlich.",
            ],
            "Quelle: " + FwDv + " 1.5, 1.5.3.2"),
        new(
            "ANFAHRT UND AUFSTELLUNG",
            [
                ReferenzZeile.Bullet("Lage unklar: mindestens 50" + Nbsp + "m Abstand zum gemeldeten Objekt"),
                ReferenzZeile.Bullet("Möglichst mit dem Wind anfahren, Wind im Rücken"),
                ReferenzZeile.Bullet("Auf Windrichtungsänderungen achten"),
                ReferenzZeile.Bullet("Je nach Stoff nicht in Senken aufstellen, etwa bei kalten Gasen oder Schwergasen"),
                ReferenzZeile.Bullet("Auf Gefälle im Gelände achten"),
                ReferenzZeile.Bullet("Nie im Gefahrenbereich aufstellen. Ein Fahrzeug dort gilt als kontaminiert und bleibt dort"),
                ReferenzZeile.Bullet("Zufahrt und Aufstellfläche für die Spezialkräfte freihalten"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.1"),
        new(
            "MENSCHENRETTUNG",
            [
                ReferenzZeile.Bullet("Duldet sie keinen Aufschub, kann der Einsatzleiter auf einzelne Schutzmaßnahmen verzichten"),
                ReferenzZeile.Bullet("Mindestens Schutzkleidung Form 1 und Isoliergerät"),
                ReferenzZeile.Bullet("Militärische Anlage mit Munition oder Kampfstoffen: nie ohne sachkundigen Militärangehörigen betreten, auch nicht zur Rettung"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.3, 4.4.2.5"),
        new(
            "GLEICH MIT EINRICHTEN",
            [
                ReferenzZeile.Bullet("Sofort-Dekon an der Grenze zum Gefahrenbereich, bereit sobald der erste Trupp vorgeht"),
                ReferenzZeile.Bullet("Brandschutz sicherstellen"),
                ReferenzZeile.Bullet("Wer in den Gefahrenbereich geht, wird vorher registriert"),
                ReferenzZeile.Bullet("Standard-Dekon-Platz außerhalb des Gefahrenbereichs, spätestens 15" + Nbsp + "Minuten nach dem ersten Anlegen von Schutzausrüstung"),
            ],
            ["Aufbau und Ablauf der Dekon: Helfer Dekon-Platz."],
            "Quelle: " + FwDv + " 1.5.3.2, 1.5.3.6"),
        new(
            "ERGÄNZENDE MASSNAHMEN",
            [
                ReferenzZeile.Bullet("Gefährdeten Personen sagen, was sie tun sollen"),
                ReferenzZeile.Bullet("Einsatzkräfte schützen"),
                ReferenzZeile.Bullet("Dekontamination vorbereiten"),
                ReferenzZeile.Bullet("Brandbekämpfung im Gefahrenbereich vorbereiten"),
                ReferenzZeile.Bullet("Informationen über den Stoff einholen"),
                ReferenzZeile.Bullet("Sachkundige Personen hinzuziehen"),
                ReferenzZeile.Bullet("Zuständige Behörden beteiligen"),
                ReferenzZeile.Bullet("Kontaminiertes Löschwasser zurückhalten"),
            ],
            ["So früh wie möglich, auch wenn der Stoff noch nicht bekannt ist."],
            "Quelle: " + FwDv + " 1.5.3.4"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Absperren { get; } =
    [
        new(
            "BEREICHE UM DAS SCHADENOBJEKT",
            [
                // From the inside out; the FwDV lists them ROT, GRÜN, GELB (#281).
                new("ROT", "Gefahrenbereich, mindestens ca. 50" + Nbsp + "m. Nur mit geeigneter Schutzausrüstung. Die Feuerwehr legt ihn fest, markiert und sichert ihn."),
                new("GELB", "Übergangsbereich, wenn nötig, mindestens ca. 50" + Nbsp + "m. Für einen erweiterten Dekon-Platz, auch für Betroffene, die noch dekontaminiert werden. Die Feuerwehr markiert und sichert ihn."),
                new("GRÜN", "Absperrbereich, mindestens ca. 100" + Nbsp + "m. Nur Einsatz- und Unterstützungskräfte, die gebraucht werden. Markieren und sichern mit der Polizei."),
            ],
            ["Der Absperrbereich ist die Fläche für Fahrzeuge, Bewegung und Bereitstellung von Feuerwehr und Rettungsdienst."],
            "Quelle: " + FwDv + " 1.5.3.5, 4.4.2.1",
            new("Bereiche", "Bereiche um das Schadenobjekt: rot Gefahrenbereich 50" + Nbsp + "m, grün Absperrbereich 100" + Nbsp + "m, gelb Übergangsbereich am roten Bereich auf der Seite, von der der Wind kommt. Größere Mengen Explosivstoffe: 500" + Nbsp + "m und 1000" + Nbsp + "m, 10-mal so weit")),
        new(
            "GRENZEN FESTLEGEN",
            [
                ReferenzZeile.Bullet("Wind und Gelände berücksichtigen"),
                ReferenzZeile.Bullet("Wo Kontamination möglich ist, gehört zum Gefahrenbereich"),
                ReferenzZeile.Bullet("Mehr erkundet: Bereiche anpassen"),
                ReferenzZeile.Bullet("Keine Gefahr außerhalb des Objekts: Gefahrenbereich bis auf 5" + Nbsp + "m heranziehen"),
                ReferenzZeile.Bullet("Bei besonderen Lagen Platz für den Übergangsbereich gleich mit einplanen"),
                ReferenzZeile.Bullet("Im Gefahren- und Übergangsbereich nicht rauchen, essen oder trinken"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.5"),
        new(
            "EXPLOSIONSGEFAHR",
            [
                ReferenzZeile.Bullet("Explosions- oder Zerknallgefahr: Gefahrenbereich erheblich erweitern, jede Deckung nutzen"),
                ReferenzZeile.Bullet("Größere Mengen Explosivstoffe, militärische Munition oder mehrere m³ druckverflüssigtes Gas unter Brandeinwirkung: Gefahrenbereich mindestens 500" + Nbsp + "m, Absperrbereich 1000" + Nbsp + "m, mit Deckung"),
                ReferenzZeile.Bullet("Verkleinern erst, wenn erkundet ist, welche Gefahr besteht"),
                ReferenzZeile.Bullet("Explosionsgefahr nach Prozent der unteren Explosionsgrenze (UEG) beurteilen, gemessen mit dem Gaswarngerät"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.5, 4.4.2.1, 1.5.2, 4.3"),
    ];

    public static IReadOnlyList<ReferenzAbschnitt> Erkunden { get; } =
    [
        new(
            "LAGE ERKUNDEN",
            [
                ReferenzZeile.Bullet("Was ist passiert? Ursache und Art der Beschädigung"),
                ReferenzZeile.Bullet("Was tritt aus?"),
                ReferenzZeile.Bullet("Wie viel? Insgesamt und pro Zeit"),
                ReferenzZeile.Bullet("Wohin? Boden, Gewässer, Luft, Kanal, tiefe Räume, Lüftung, Nachbarschaft"),
                ReferenzZeile.Bullet("Richtig? Beförderungspapier und Kennzeichnung mit der Ladung vergleichen"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.1"),
        new(
            "GRUNDSÄTZE",
            [
                ReferenzZeile.Bullet("Behälter mit unbekanntem Inhalt nicht öffnen"),
                ReferenzZeile.Bullet("Verschiedene Stoffe nicht vermischen"),
                ReferenzZeile.Bullet("Zu wenig bekannt: Der Erkundungstrupp geht in Schutzkleidung Form 3 vor"),
            ],
            [],
            "Quelle: " + FwDv + " 4.4.1, 4.4.2.2"),
        new(
            "INFORMATIONEN, STUFE FÜR STUFE",
            [
                new("1", "Sofort: Gefahrzettel, Feuerwehrpläne"),
                new("2", "Kurz: Betriebsanweisungen, Sicherheitsdatenblätter, Begleitpapiere, Einsatzkarten für Gefahrgutunfälle (ERI-Cards)"),
                new("3", "Ausführlich: Datenbanken, Nachschlagewerke"),
                new("4", "Experten: TUIS, Fachberater ABC, besondere Gefahrguteinheiten, sachkundige Personen"),
            ],
            [
                "Die Leitstelle in die Suche nach dem Stoff einbinden.",
                "Stoffnamen schriftlich übermitteln oder mit der Buchstabiertafel buchstabieren.",
            ],
            "Quelle: " + FwDv + " 1.5.1, nach vfdb-Richtlinie 10/05"),
        new(
            "BEFÖRDERUNGSPAPIER",
            [
                ReferenzZeile.Bullet("Erste Quelle ist die orange Warntafel mit Gefahrnummer und UN-Nummer"),
                ReferenzZeile.Bullet("Das Beförderungspapier finden: neben der Menschenrettung die wichtigste Aufgabe des Erkundungstrupps"),
                ReferenzZeile.Bullet("Erst mit der offiziellen Benennung lässt sich der Stoff nachschlagen"),
            ],
            [],
            "Quelle: " + Dfv),
        new(
            "ELEKTRONISCHES BEFÖRDERUNGSPAPIER",
            [
                ReferenzZeile.Bullet("Seit 2016 erlaubt. Dann liegt im Führerhaus womöglich kein Papier"),
                ReferenzZeile.Bullet("Erkennbar an einer Tafel mit „e“ vorn und hinten am Fahrzeug, gegebenenfalls auch an den Türen der Fahrerkabine"),
                ReferenzZeile.Bullet("Die Leitstelle fragt die Daten ab, wenn sie dafür registriert ist. Sie braucht das Kfz-Kennzeichen, bei der Bahn die Wagennummer, sonst die Containernummer"),
                ReferenzZeile.Bullet("Ein ELW mit Zugang und Netz kann auch selbst abfragen"),
                ReferenzZeile.Bullet("Zur Einsatzstelle per Fax, E-Mail, Bildschirm oder Smartphone. Kein Netz: Ausdruck per Melder"),
                ReferenzZeile.Bullet("Nicht über Funk vorlesen lassen: Fehler wie bei der stillen Post"),
            ],
            [],
            "Quelle: " + Dfv),
    ];

    /// <summary>The sections of a tab.</summary>
    public static IReadOnlyList<ReferenzAbschnitt> Of(ErstmassnahmenSeite seite) => seite switch
    {
        ErstmassnahmenSeite.Absperren => Absperren,
        ErstmassnahmenSeite.Erkunden => Erkunden,
        _ => Gams,
    };
}
