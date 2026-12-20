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

    public static IReadOnlyList<Abschnitt> Gams { get; } =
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
                Zeile.Bullet("Lage unklar: mindestens 50" + Nbsp + "m Abstand zum gemeldeten Objekt"),
                Zeile.Bullet("Möglichst mit dem Wind anfahren, Wind im Rücken"),
                Zeile.Bullet("Auf Windrichtungsänderungen achten"),
                Zeile.Bullet("Je nach Stoff nicht in Senken aufstellen, etwa bei kalten Gasen oder Schwergasen"),
                Zeile.Bullet("Auf Gefälle im Gelände achten"),
                Zeile.Bullet("Nie im Gefahrenbereich aufstellen. Ein Fahrzeug dort gilt als kontaminiert und bleibt dort"),
                Zeile.Bullet("Zufahrt und Aufstellfläche für die Spezialkräfte freihalten"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.1"),
        new(
            "MENSCHENRETTUNG",
            [
                Zeile.Bullet("Duldet sie keinen Aufschub, kann der Einsatzleiter auf einzelne Schutzmaßnahmen verzichten"),
                Zeile.Bullet("Mindestens Schutzkleidung Form 1 und Isoliergerät"),
                Zeile.Bullet("Militärische Anlage mit Munition oder Kampfstoffen: nie ohne sachkundigen Militärangehörigen betreten, auch nicht zur Rettung"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.3, 4.4.2.5"),
        new(
            "GLEICH MIT EINRICHTEN",
            [
                Zeile.Bullet("Sofort-Dekon an der Grenze zum Gefahrenbereich, bereit sobald der erste Trupp vorgeht"),
                Zeile.Bullet("Brandschutz sicherstellen"),
                Zeile.Bullet("Wer in den Gefahrenbereich geht, wird vorher registriert"),
                Zeile.Bullet("Standard-Dekon-Platz außerhalb des Gefahrenbereichs, spätestens 15" + Nbsp + "Minuten nach dem ersten Anlegen von Schutzausrüstung"),
            ],
            ["Aufbau und Ablauf der Dekon: Helfer Dekon-Platz."],
            "Quelle: " + FwDv + " 1.5.3.2, 1.5.3.6"),
        new(
            "ERGÄNZENDE MASSNAHMEN",
            [
                Zeile.Bullet("Gefährdeten Personen sagen, was sie tun sollen"),
                Zeile.Bullet("Einsatzkräfte schützen"),
                Zeile.Bullet("Dekontamination vorbereiten"),
                Zeile.Bullet("Brandbekämpfung im Gefahrenbereich vorbereiten"),
                Zeile.Bullet("Informationen über den Stoff einholen"),
                Zeile.Bullet("Sachkundige Personen hinzuziehen"),
                Zeile.Bullet("Zuständige Behörden beteiligen"),
                Zeile.Bullet("Kontaminiertes Löschwasser zurückhalten"),
            ],
            ["So früh wie möglich, auch wenn der Stoff noch nicht bekannt ist."],
            "Quelle: " + FwDv + " 1.5.3.4"),
    ];

    public static IReadOnlyList<Abschnitt> Absperren { get; } =
    [
        new(
            "BEREICHE UM DAS SCHADENOBJEKT",
            [
                new("ROT", "Gefahrenbereich, mindestens ca. 50" + Nbsp + "m. Nur mit geeigneter Schutzausrüstung. Die Feuerwehr legt ihn fest, markiert und sichert ihn."),
                new("GRÜN", "Absperrbereich, mindestens ca. 100" + Nbsp + "m. Nur Einsatz- und Unterstützungskräfte, die gebraucht werden. Markieren und sichern mit der Polizei."),
                new("GELB", "Übergangsbereich, wenn nötig, mindestens ca. 50" + Nbsp + "m. Für einen erweiterten Dekon-Platz, auch für Betroffene, die noch dekontaminiert werden. Die Feuerwehr markiert und sichert ihn."),
            ],
            ["Der Absperrbereich ist die Fläche für Fahrzeuge, Bewegung und Bereitstellung von Feuerwehr und Rettungsdienst."],
            "Quelle: " + FwDv + " 1.5.3.5"),
        new(
            "GRENZEN FESTLEGEN",
            [
                Zeile.Bullet("Wind und Gelände berücksichtigen"),
                Zeile.Bullet("Wo Kontamination möglich ist, gehört zum Gefahrenbereich"),
                Zeile.Bullet("Mehr erkundet: Bereiche anpassen"),
                Zeile.Bullet("Keine Gefahr außerhalb des Objekts: Gefahrenbereich bis auf 5" + Nbsp + "m heranziehen"),
                Zeile.Bullet("Bei besonderen Lagen Platz für den Übergangsbereich gleich mit einplanen"),
                Zeile.Bullet("Im Gefahren- und Übergangsbereich nicht rauchen, essen oder trinken"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.5"),
        new(
            "EXPLOSIONSGEFAHR",
            [
                Zeile.Bullet("Explosions- oder Zerknallgefahr: Gefahrenbereich erheblich erweitern, jede Deckung nutzen"),
                Zeile.Bullet("Größere Mengen Explosivstoffe, militärische Munition oder mehrere m³ druckverflüssigtes Gas unter Brandeinwirkung: Gefahrenbereich mindestens 500" + Nbsp + "m, Absperrbereich 1000" + Nbsp + "m, mit Deckung"),
                Zeile.Bullet("Verkleinern erst, wenn erkundet ist, welche Gefahr besteht"),
                Zeile.Bullet("Explosionsgefahr nach %-UEG beurteilen, gemessen mit dem Gaswarngerät"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.3.5, 4.4.2.1, 1.5.2, 4.3"),
    ];

    public static IReadOnlyList<Abschnitt> Erkunden { get; } =
    [
        new(
            "LAGE ERKUNDEN",
            [
                Zeile.Bullet("Was ist passiert? Ursache und Art der Beschädigung"),
                Zeile.Bullet("Was tritt aus?"),
                Zeile.Bullet("Wie viel? Insgesamt und pro Zeit"),
                Zeile.Bullet("Wohin? Boden, Gewässer, Luft, Kanal, tiefe Räume, Lüftung, Nachbarschaft"),
                Zeile.Bullet("Richtig? Beförderungspapier und Kennzeichnung mit der Ladung vergleichen"),
            ],
            [],
            "Quelle: " + FwDv + " 1.5.1"),
        new(
            "GRUNDSÄTZE",
            [
                Zeile.Bullet("Behälter mit unbekanntem Inhalt nicht öffnen"),
                Zeile.Bullet("Verschiedene Stoffe nicht vermischen"),
                Zeile.Bullet("Zu wenig bekannt: Der Erkundungstrupp geht in Schutzkleidung Form 3 vor"),
            ],
            [],
            "Quelle: " + FwDv + " 4.4.1, 4.4.2.2"),
        new(
            "INFORMATIONEN, STUFE FÜR STUFE",
            [
                new("1", "Sofort: Gefahrzettel, Feuerwehrpläne"),
                new("2", "Kurz: Betriebsanweisungen, Sicherheitsdatenblätter, Begleitpapiere, ERI-Cards"),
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
                Zeile.Bullet("Erste Quelle ist die orange Warntafel mit Gefahrnummer und UN-Nummer"),
                Zeile.Bullet("Das Beförderungspapier finden: neben der Menschenrettung die wichtigste Aufgabe des Erkundungstrupps"),
                Zeile.Bullet("Erst mit der offiziellen Benennung lässt sich der Stoff nachschlagen"),
            ],
            [],
            "Quelle: " + Dfv),
        new(
            "ELEKTRONISCHES BEFÖRDERUNGSPAPIER",
            [
                Zeile.Bullet("Seit 2016 erlaubt. Dann liegt im Führerhaus womöglich kein Papier"),
                Zeile.Bullet("Erkennbar an einer Tafel mit „e“ vorn und hinten am Fahrzeug, gegebenenfalls auch an den Türen der Fahrerkabine"),
                Zeile.Bullet("Die Leitstelle fragt die Daten ab, wenn sie dafür registriert ist. Sie braucht das Kfz-Kennzeichen, bei der Bahn die Wagennummer, sonst die Containernummer"),
                Zeile.Bullet("Ein ELW mit Zugang und Netz kann auch selbst abfragen"),
                Zeile.Bullet("Zur Einsatzstelle per Fax, E-Mail, Bildschirm oder Smartphone. Kein Netz: Ausdruck per Melder"),
                Zeile.Bullet("Nicht über Funk vorlesen lassen: Fehler wie bei der stillen Post"),
            ],
            [],
            "Quelle: " + Dfv),
    ];

    /// <summary>The sections of a tab.</summary>
    public static IReadOnlyList<Abschnitt> Of(ErstmassnahmenSeite seite) => seite switch
    {
        ErstmassnahmenSeite.Absperren => Absperren,
        ErstmassnahmenSeite.Erkunden => Erkunden,
        _ => Gams,
    };
}
