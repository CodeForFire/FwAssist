# Play-Store-Eintrag — de-DE

Vorlage für den Haupteintrag im Play Console. Die Grenzen stehen dabei, weil die
Console nicht warnt, sondern abschneidet. `make play-listing-check` zählt nach.

Was hier **nicht** stehen darf, steht in
[`docs/releasing.md`](../releasing.md#what-the-listing-must-not-say) — kurz: nichts,
was amtlichen Status nahelegt, keine Alarmierung und keine Sicherheitsversprechen.

> Entwurf. Der App-Name ist ein Arbeitstitel, bis der endgültige Name feststeht.

---

## App-Name (max. 30 Zeichen)

```
FwAssist – Feuerwehr-Werkzeuge
```

## Kurzbeschreibung (max. 80 Zeichen)

```
Kleine Helfer für die Feuerwehr. Offline, ohne Konto, ohne Werbung. Open Source.
```

## Vollständige Beschreibung (max. 4000 Zeichen)

```
FwAssist ist eine Sammlung kleiner Werkzeuge für Feuerwehrangehörige — für die Hosentasche, offline, ohne Konto und ohne Abo.

JEDER HELFER MIT EIGENEM SYMBOL

Jeder Helfer kann ein eigenes Symbol auf dem Startbildschirm bekommen und öffnet sich dann mit einem Tipp direkt. Welche Symbole erscheinen, legst du in den Einstellungen fest.

DIE HELFER

BRAND
• Schaummittel — Schaum aus dem Vorrat und Bedarf für einen Raum berechnen
• Baustoffe im Brand — Holzabbrand; Stahl, Beton, Mauerwerk
• Hydrantenkarte — Offline-Karte, die nächsten Hydranten mit Schlauchweg und B-Schläuchen bis zum Fahrzeug, und ein Richtungspfeil zum Hydranten
• Wasserförderung — Schlauchstrecke planen oder abfahren, mit den Standorten der Pumpen

THL
• RTH-Landeplatz — Vorgaben und Ablauf, bei Tag und bei Nacht
• Sandsack — Richtwerte für einen Sandsackdamm, dazu Quellkade, Deichfuß und Material
• Schneelast — Last aus Schneeproben
• Seilwinde — Zugkraft als Richtwert, lose Rolle, Kräfte an Anschlagmitteln
• Motorsäge — Fälltechniken Modul A bis D
• Elektro — Abstände, PV, Speicher, E-Fahrzeuge

GEFAHRGUT / CBRN
• Gefahrgut - Erstmaßnahmen — GAMS, Absperren, Erkunden
• Kennzeichnungen — Warntafeln, A-Schild, LQ, Begasung, Gefahrzettel, Batterie-Kennzeichen, GHS-Piktogramme, Rohrleitungen und Gasflaschen erkennen; Warntafel-Nummern erklärt, UN-Nummern nach ADR
• Strahlenschutz — Dosisleistung aus der TKZ als Richtwert; Referenzwerte, 4A-Regel, Gefahrengruppen und Strahlenarten nach FwDV 500 zum Nachschlagen
• Dekon-Platz — Sofortmaßnahmen, Aufbau und Technik für die Dekon-Stufen I bis III
• TUIS — Hilfe der Chemie-Werkfeuerwehren nach dem Faltblatt des VCI: die drei Stufen, die TUIS-Zentralen und die Angaben für den Anruf

ALLGEMEIN
• Stoppuhr — Zeit messen, auch mit Zeitansagen und Höchstzeit der Leistungsprüfung Brand oder THL
• Buchstabieralphabet — Wörter für den Funk buchstabieren, mit der alten Tafel, nach DIN 5009:2022 oder mit dem NATO-Alphabet
• Dokumente — die Unterlagen einer oder mehrerer deiner Wehren, einmal geladen und dann ohne Netz lesbar
• ZMZ — Zivil-Militärische Zusammenarbeit: Taschenkarten für Einsätze mit der Bundeswehr, Flugunfall, Feldjäger und Warnsignale

DATENSCHUTZ

Kein Konto, kein eigener Server der App. Keine Telemetrie, keine Absturzberichte, keine Werbe- oder Analysebibliotheken. Vier Berechtigungen: Der Internetzugriff dient nur dazu, auf Wunsch Kartenpakete und die Dokumente der Nextcloud-Freigaben deiner Wehren zu laden, deren Links du eintippst oder scannst; auf Wunsch prüft sie beim Öffnen auf neue Karten; dabei wird nichts über dich oder einen Einsatz gesendet, die Karte funktioniert danach offline, und die Dokumente liegen nur auf deinem Gerät, nicht in der Datensicherung. Den Standort fragt die App erst, wenn du den Richtungspfeil, "Mein Standort", "STANDORT ÜBERNEHMEN" oder "AUFZEICHNUNG STARTEN" zum ersten Mal benutzt, und nutzt ihn nur, solange der Pfeil offen ist, die Karte dich sucht oder die Aufzeichnung läuft, ist er freigegeben auch beim Öffnen ohne gesetztes Fahrzeug. Er wird nie gesendet und nur gespeichert, wenn du ihn als Fahrzeugposition setzt oder in der Wasserförderung eine Strecke aufzeichnest: nur auf dem Gerät, nicht in der Datensicherung; "GPX SPEICHERN" legt sie als Datei ab. Vibrieren und Töne melden die Ankunft am Hydranten, je nach Lautlos-Einstellung, und eine nötige Pumpe beim Abfahren, auch bei lautlos. Die Kamera fragt die App erst, wenn du in den Dokumenten "QR-CODE SCANNEN" tippst, und nutzt sie nur, solange der Scanner offen ist; die Bilder werden weder gespeichert noch gesendet. Deine Angaben für den TUIS-Anruf und die Messwerte der Rechner bleiben nur auf deinem Gerät, nicht in der Datensicherung.

CodeForFire erhält keinerlei Daten.

HINWEIS

FwAssist ist ein ehrenamtliches Open-Source-Projekt und steht in keiner Verbindung zu einer Behörde oder Leitstelle. Die App ersetzt keine Ausbildung und keine vorgeschriebene Ausrüstung.

Quelltext (MIT): https://github.com/CodeForFire/FwAssist
```

---

## Weitere Felder

| Feld | Wert |
|---|---|
| Kategorie | Tools |
| Kontakt-E-Mail | *(vom Play-Konto)* |
| Website | `https://codeforfire.github.io/` |
| Datenschutzerklärung | `https://codeforfire.github.io/fwassist/datenschutz/` |

## Hinweise für die Prüfung (App-Zugriff → Anleitung)

```
Die App benötigt kein Konto und keine Anmeldung. Sie startet auf einer Übersicht der Helfer; jeder lässt sich mit einem Tipp öffnen und sofort benutzen.

Ins Internet geht die App nur, wenn unter "Einstellungen" → "Karten" die Liste geladen oder ein Kartenpaket heruntergeladen wird (von github.com, ohne Anmeldung; mit "Kartenpakete aktuell halten", das die App beim ersten Paket erfragt, prüft sie die Liste auch beim Öffnen) und wenn der Helfer "Dokumente" auf Wunsch die Dokumente der Nextcloud-Freigaben deiner Wehren lädt, deren Links du eintippst oder per QR-Code einliest; dabei wird nichts über dich oder einen Einsatz gesendet, und die Dokumente bleiben auf dem Gerät und aus der Datensicherung. Mit geladenen Kartenpaketen zeigt der Helfer "Hydrantenkarte" die Karte offline; ein Tipp auf die Karte oder "STANDORT ÜBERNEHMEN" setzt das Fahrzeug, das das Wasser bekommt, "NÄCHSTE HYDRANTEN" listet die nächsten Hydranten. Nach Auswahl eines Hydranten öffnet "PFEIL ZUM HYDRANTEN" den Richtungspfeil; der Knopf mit dem Fadenkreuz über +/− zeigt den eigenen Standort auf der Karte. Erst bei "STANDORT ÜBERNEHMEN", dem Pfeil oder diesem Knopf fragt die App nach dem Standort; danach zeigt die Karte ihn auch beim Öffnen, solange kein Fahrzeug gesetzt ist. Der Helfer "Wasserförderung" legt eine Schlauchstrecke: Unter "PLANEN" setzen zwei Tipps auf die Karte Wasserentnahme und Wasserabgabe; unter "ABFAHREN" zeichnet "AUFZEICHNUNG STARTEN" den gefahrenen Weg mit dem Standort auf, nur solange die App im Vordergrund ist, und meldet mit Ton und Vibration, wo eine Pumpe nötig wird. Die Strecke bleibt auf dem Gerät, bis man sie löscht; "GPX SPEICHERN" unter "PUMPEN, GPX UND EINSTELLUNGEN" sichert sie auf Wunsch als Datei in einem Ordner, den man selbst wählt.

Die Kamera fragt die App nur unter "Dokumente" → "QUELLE" → "QR-CODE SCANNEN", um den QR-Code einer Wehr zu lesen; der Link lässt sich auch von Hand eintippen.

Unter "Einstellungen" → "Symbole" lässt sich für jeden Helfer ein eigenes Symbol auf dem Startbildschirm ein- und ausschalten.

Quelltext (MIT): https://github.com/CodeForFire/FwAssist
```
