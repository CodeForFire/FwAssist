# Wehrdaten: Daten eurer Wehr für FwAssist

FwAssist kann Daten eurer Wehr übernehmen, die ihr selbst pflegt. Den Anfang
machen die **Kontakte**: Leitstelle, Führung, Fachberater, Behörden und
Nachbarwehren. Weitere Arten kommen mit den Helfern, die sie brauchen.

Heute lädt und prüft die App die Kontakte und zeigt unter **QUELLE**, wie viele
sie hat und von wann sie sind. Die Liste selbst, mit ANRUFEN direkt aus der App,
kommt mit dem Helfer **Kontakte**. Was unten über Anzeige, Reihenfolge und
Überschriften steht, gilt ab dann.

Die Daten kommen auf demselben Weg wie die Dokumente: über die
Nextcloud-Freigabe, die ihr im Helfer **Dokumente** unter **QUELLE**
eingetragen habt. Es gibt keinen Datei-Import und kein Konto. Wer die Freigabe
eurer Wehr eingetragen hat, bekommt eure Kontakte mit dem nächsten
**AKTUALISIEREN**.

## Wo die Datei liegt

Legt in der Freigabe, ganz oben, einen Ordner **`.fwassist`** an (mit Punkt,
alles klein). Nextcloud blendet Ordner mit Punkt im Browser aus. Wer die
Freigabe öffnet, sieht ihn also nicht, und im Helfer Dokumente erscheint er
auch nicht.

```
Freigabe „FF Musterstadt“
├── SER/
├── Alarmpläne/
└── .fwassist/
    └── kontakte.json
```

- Die App lädt aus `.fwassist/` nur Dateien mit bekanntem Namen, heute
  `kontakte.json`. Groß- und Kleinschreibung zählen.
- Alles andere in diesem Ordner, auch Unterordner, übergeht sie.
- Eine `.json`-Datei außerhalb von `.fwassist/` lädt sie nicht.

## kontakte.json

Ein vollständiges Beispiel mit erfundenen Daten liegt in
[`beispiele/kontakte.json`](beispiele/kontakte.json). Kopiert es und tragt eure
Kontakte ein.

```json
{
  "format": "fwassist.kontakte",
  "version": 1,
  "stand": "2026-12-01",
  "eintraege": [
    {
      "name": "Integrierte Leitstelle Musterkreis",
      "gruppe": "Leitstelle",
      "telefon": [ { "art": "Einsatz", "nummer": "030 23125 000" } ],
      "email": "leitstelle@musterkreis.example"
    }
  ]
}
```

- **`format`**: immer `"fwassist.kontakte"`.
- **`version`**: immer `1`.
- **`stand`**: das Datum, an dem ihr die Kontakte zuletzt geprüft habt, als
  `JJJJ-MM-TT`. Die App zeigt es an.
- **`eintraege`**: die Kontakte, höchstens 500. Die App zeigt sie in der
  Reihenfolge der Datei.

Jeder Eintrag hat diese Felder:

| Feld | Pflicht | Regel |
|---|---|---|
| `name` | ja | 1 bis 80 Zeichen |
| `funktion` | nein | bis 80 Zeichen, z. B. „Fachberater Gefahrgut“ |
| `gruppe` | nein | bis 40 Zeichen; wird zur Überschrift, in der Reihenfolge der Datei |
| `funkrufname` | nein | bis 60 Zeichen |
| `hinweis` | nein | bis 200 Zeichen, z. B. „Bei Funkausfall“ |
| `telefon` | `telefon` oder `email` | 1 bis 5 Nummern, je `{ "art": "Mobil", "nummer": "…" }`; `art` bis 20 Zeichen |
| `email` | `telefon` oder `email` | eine Adresse, nur Buchstaben ohne Umlaute, Ziffern und `. _ + ' -` |
| `themen` | nein | z. B. `["gefahrgut"]`; dazu unten mehr |

Für jedes Feld gilt außerdem:

- **Nummern:** eine vollständige Nummer mit Vorwahl (`08141 123456`) oder
  mit Ländervorwahl (`+49 8141 123456`, `+43 1 234567`). Ziffern und
  Leerzeichen, vorn höchstens ein `+`; Klammern, `/`, `-` und `.` dürfen
  drinstehen. Eine `(0)` nach der Ländervorwahl, wie in
  `+49 (0) 8141 123456`, lässt die App beim Wählen weg. Die Ländervorwahl
  braucht ihr `+` oder `00` davor. Kurze Nummern ohne Vorwahl wie `112`,
  `115` oder `116 117` und eine Nebenstelle allein gehen nicht: Von außen
  wählbar ist nur die ganze Nummer. Ob eine Nummer gültig ist, prüft die App
  mit den Vorwahlen der Bibliothek libphonenumber, wie das Lagebuch.
  `*` und `#` sind verboten: Damit würde aus der Nummer ein Code fürs Handy.
- **Themen:** `gefahrgut`, `tuis`, `zmz`, `strahlenschutz`, `rth`, `wasser`
  und `technik`. Über ein Thema soll ein Kontakt später auch im passenden
  Helfer erscheinen, etwa der Fachberater Gefahrgut bei TUIS. Unbekannte
  Themen übergeht die App.
- **Sonst noch:** Kommentare mit `//` und ein Komma nach dem letzten
  Element sind erlaubt. Felder, die die App nicht kennt, übergeht sie.

## Prüfen, bevor ihr hochladet

[`kontakte.schema.json`](kontakte.schema.json) beschreibt die Regeln oben als
JSON Schema. Damit zeigen Editoren Fehler schon beim Tippen an.

- **Visual Studio Code:** Schreibt als erste Zeile unter `{` den Eintrag
  `"$schema": "https://raw.githubusercontent.com/CodeForFire/FwAssist/main/docs/wehrdaten/kontakte.schema.json",`.
  Die App übergeht dieses Feld.
- **Im Browser:** Ein beliebiger JSON-Schema-Validator, etwa
  <https://www.jsonschemavalidator.net/>: links das Schema, rechts eure Datei.
  Achtung: Damit landen eure Kontakte auf einem fremden Server. Prüft dort
  lieber nur das Beispiel oder eine Datei mit erfundenen Daten.

## Was die App mit einer fehlerhaften Datei macht

Die App übernimmt eine Datei ganz oder gar nicht. Eine halbe Kontaktliste wäre
schlechter als die von gestern, weil niemand merkt, was fehlt.

- **Ist die Datei fehlerhaft, bleiben die bisherigen Kontakte** auf dem Handy,
  und die Dokumente werden trotzdem aktualisiert.
- **Die Meldung sagt, wo der Fehler steckt.** Ihr seht sie unter
  **Dokumente** › **QUELLE** bei eurer Wehr und direkt nach **AKTUALISIEREN**:

  > kontakte.json, Eintrag 12 (Max Mustermann): Telefonnummer „0170/abc“ ist
  > keine Nummer. Die bisherigen Kontakte bleiben.

- **Löscht ihr die Datei,** verschwinden die Kontakte beim nächsten
  AKTUALISIEREN von den Handys.
- **Ist eure Datei neuer als die App:** Bei einer höheren `version`, als die
  App kennt, behält sie ebenfalls die bisherigen Kontakte und meldet: „Für
  die Kontakte dieser Wehr ist eine neuere FwAssist-Version nötig.“

## Datenschutz

Telefonnummern und Adressen von Kameradinnen und Kameraden sind
personenbezogene Daten.

- **Die Wehr ist verantwortlich.** Nehmt nur auf, wer eingewilligt hat, mit
  dienstlicher oder privater Nummer in der Liste zu stehen.
- **Der Link ist der Schlüssel.** Eine öffentliche Freigabe kann jeder lesen,
  der den Link oder QR-Code hat, auch ohne FwAssist. Gebt ihn nur an eure
  Mitglieder weiter, und erneuert ihn in Nextcloud, wenn er in falsche Hände
  geraten ist.
- **Was die App mit den Daten macht:** Sie speichert die Datei nur auf dem
  Handy und nimmt sie nicht in die Datensicherung bei Google auf. Zieht jemand
  direkt von Handy zu Handy um, kommt sie auf das neue Handy mit. Wird die Wehr
  unter QUELLE entfernt, löscht sie die Datei. Die App sendet nichts davon
  irgendwohin.
