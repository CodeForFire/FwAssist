<p align="center">
  <strong>FwAssist — kleine Werkzeuge für die Feuerwehr.</strong><br />
  Für die Hosentasche. Offline. Open Source.
</p>

<p align="center">
  <a href="https://github.com/CodeForFire/FwAssist/actions/workflows/ci.yml"><img src="https://github.com/CodeForFire/FwAssist/actions/workflows/ci.yml/badge.svg" alt="CI" /></a>
  <a href="../../releases"><img src="https://img.shields.io/github/v/release/CodeForFire/FwAssist" alt="Release" /></a>
  <a href="LICENSE"><img src="https://img.shields.io/github/license/CodeForFire/FwAssist" alt="MIT" /></a>
</p>

FwAssist ist eine Android-App mit kleinen Werkzeugen für Feuerwehrangehörige;
fürs iPhone gibt es sie [als Web-App](#fwassist-auf-dem-iphone).
Jedes Werkzeug – ein *Helfer* – macht genau eine Sache, funktioniert ohne Netz
und lässt sich mit einem eigenen Symbol direkt vom Startbildschirm öffnen.

FwAssist kommt von [CodeForFire](https://codeforfire.github.io/), von denselben
Leuten wie [Lagebuch](https://github.com/CodeForFire/lagebuch), und sieht
deshalb auch so aus.

*English speakers: the developer documentation starts at [For developers](#for-developers),
the iPhone guide at [FwAssist on an iPhone](#fwassist-on-an-iphone).*

## Die Helfer

In der Übersicht stehen die Helfer nach Bereichen sortiert. Jeden Bereich
klappt ein Tipp auf seine Überschrift zu und wieder auf; die App merkt sich das.

### Brand

| Helfer | Was er tut |
|---|---|
| **Schaummittel** | Rechnet in beide Richtungen: wie viel Schaum der Vorrat ergibt und wie viel Wasser und Schaummittel ein Raum braucht. |
| **Baustoffe im Brand** | Was ein Holzbalken nach einer Brenndauer noch hat, nach DIN EN 1995-1-2: Abbrandtiefe, Restquerschnitt, Restfläche und Rest-Biegewiderstand als Richtwert, mit Zeichnung und Rechenweg. Sagt nicht, ob das Bauteil trägt. Dazu für Stahl, Beton und Mauerwerk das Verhalten im Brand und die Anzeichen für Einsturzgefahr. |
| **Hydrantenkarte** | Hydranten rund um die Einsatzstelle auf einer Offline-Karte aus OpenStreetMap: die nächsten mit Bauart, Nennweite, Schlauchweg über Straßen und Wege bis zum Fahrzeug, das das Wasser bekommt, und Zahl der B-Schläuche (mit geladenem Straßennetz, sonst Luftlinie und Mindestzahl), und ein Richtungspfeil vom eigenen Standort zum gewählten Hydranten, der mit geladenem Straßennetz dem Weg zu Fuß folgt und die nächste Abbiegung nennt. Kartenpakete gibt es bisher für Landkreise in Bayern. |
| **Wasserförderung** | Wasserförderung über lange Schlauchstrecken in geschlossener Schaltreihe oder mit offenem Behälter an der Wasserabgabe, mit B-, A- oder F-Schlauch und bis zu vier parallelen Leitungen. PLANEN legt die Strecke zwischen Wasserentnahme und Wasserabgabe auf der Offline-Karte über Straßen und Wege und setzt die Verstärkerpumpen nach Reibung und Höhe; ABFAHREN zeichnet den gefahrenen Weg auf und meldet mit Ton und Vibration, wo eine Verstärkerpumpe nötig wird. Dazu Schläuche, Reserven, Füllzeit und der Rechenweg. Die Strecke lässt sich als GPX-Datei speichern. Richtwerte nach der Fachinformation 03-014 der Staatlichen Feuerwehrschulen Bayern, vor Ort zu prüfen. |

### THL

| Helfer | Was er tut |
|---|---|
| **RTH-Landeplatz** | Vorgaben und Ablauf, wenn die Feuerwehr einen Landeplatz für den Rettungshubschrauber vorbereitet, getrennt für Tag und Nacht. |
| **Sandsack** | Richtwerte für einen Sandsackdamm: aus Länge, Höhe und Zahl der Helfer die Sandsäcke, der Sand in m³ und Tonnen und die Arbeitszeit für Füllen, Tragen und Verlegen. Dazu der Rest der THW-Taschenkarte Deichverteidigung in eigenen Worten und mit eigenen Zeichnungen: Sandsack, Sandsackdamm, Quellkade, Deichfußsicherung, Begriffe am Deich und Material. |
| **Schneelast** | Die Schneelast auf einem Dach aus gewogenen Schneeproben als Richtwert, nach den Merkblättern der Bauaufsicht: aus Gewicht, Rohrdurchmesser, Eis und Dachneigung die Last in kg/m² und kN/m², für das Mittel und die schwerste Probe, dazu das Gewicht auf dem ganzen Dach und der Anteil an der Schneelast aus der Statik, mit Rechenweg. Fehlt die Statik, schätzt der Helfer aus Schneelastzone, Höhe und Dachneigung, was die heutige Norm verlangt; ein Statiker muss das prüfen. Sagt nicht, ob das Dach hält. Zum Nachschlagen: Anzeichen für Einsturzgefahr, Sicherheit vor dem Betreten, richtig messen (mit Zeichnung) und das Dach räumen, nach DFV-Fachempfehlung. |
| **Seilwinde** | Richtwerte für das Ziehen mit Seilwinde oder Mehrzweckzug: aus Gewicht, Untergrund, ob die Last rollt oder rutscht, und Neigung die benötigte Zugkraft nach der Bergetabelle des Landesfeuerwehrverbands Kärnten. Dazu, ob das Gerät direkt reicht oder eine lose Rolle braucht – gelb, wenn eine Rolle nötig ist, rot, wenn sie nicht reicht, mit dem Hinweis, wenn zwei Rollen reichen würden –, die Kräfte an Seil und Anschlagmitteln mit der kleinsten passenden Rundschlinge, eine Zeichnung mit den Kräften, die gängigen Umlenkungen und was Festpunkte halten. Nur ein Hinweis, keine amtliche Vorgabe. |
| **Motorsäge** | Fälltechniken nach den Modulen A, B, C und D der DGUV 214-059, jedes Modul auf einem eigenen Tab, mit den bayerischen Maßen von KUVB, Bayerischen Staatsforsten, Waldbauernschule und LWF: Musterstock, Fällheberschnitt, Stütz- und Haltebandtechnik, Fächer-, Stech- und Herzstechschnitt, Seit- und Rückhänger, Druck- und Zugseite, geworfene Bäume und Wurzelteller, Stufen-, Kerb- und Gegenschnitt aus dem Korb und einfaches Rigging mit Gewicht als Faustformel. Dazu Gefahrenbereich, Rückweiche, Baumhöhe mit dem Meterstab, PSA und Einsatztaktik. 17 Zeichnungen. Ersetzt keine Ausbildung. |
| **Elektro** | Die fünf Sicherheitsregeln, Annäherungsabstände für Wechsel- und Gleichspannung bis 380 kV, Strahlrohrabstände nach DIN VDE 0132 (N-1-5, H-5-10) mit den Zuschlägen, Schaum, Pulver und CO₂, die Spannung einer Freileitung an der Isolatorlänge abschätzen, herabgefallene Leitungen und Spannungstrichter, Photovoltaik und Lithium-Speicher, Elektrofahrzeuge und Einsatztaktik. 6 Zeichnungen. Jeder Abschnitt nennt seine Quelle. Ersetzt keine Ausbildung. |

### Gefahrgut / CBRN

| Helfer | Was er tut |
|---|---|
| **Gefahrgut - Erstmaßnahmen** | Die ersten Schritte, solange der Stoff noch nicht bekannt ist, nach FwDV 500: die GAMS-Regel, Anfahrt und Aufstellung, Menschenrettung, Sofort-Dekon und ergänzende Maßnahmen; Gefahren-, Absperr- und Übergangsbereich mit ihren Abständen, auch bei Explosionsgefahr; die Fragen der Erkundung, die Informationsquellen Stufe für Stufe und das Beförderungspapier, auch wenn es nur elektronisch mitgeführt wird. |
| **Kennzeichnungen** | Orange Warntafeln, A-Schild für Abfall, LQ-Kennzeichen für begrenzte Mengen, Warnkennzeichen für Begasung, Gefahrzettel nach ADR samt den Kennzeichen für umweltgefährdende Stoffe und Batterien, GHS-Piktogramme, die Farben von Rohrleitungen und die Schulterfarben von Gasflaschen mit Bild und Bedeutung, offline und durchsuchbar. Die obere Nummer einer Warntafel wird Ziffer für Ziffer erklärt, das X für die Gefahr mit Wasser eingeschlossen. Die untere, die UN-Nummer, nennt den Stoff mit Klasse, Gefahrzettel und passender oberer Nummer nach Tabelle A des ADR 2025; auch die Suche nach dem Namen des Stoffs geht. |
| **Strahlenschutz** | Die Dosisleistung aus der Transportkennzahl (TKZ) eines Versandstücks als Richtwert, dazu die Kategorien der Versandstücke. Zum Nachschlagen nach FwDV 500 und Bundesamt für Strahlenschutz: Referenzwerte, 4A-Regel, Gefahrengruppen, Grundsätze, Sonderausrüstung, Strahlenarten, Abstandsgesetz und Wirkung. Ersetzt keine Messung. |
| **Dekon-Platz** | Dekon-Stufen I bis III: Sofortmaßnahmen, Aufbau und Plan für Stufe II, Technik und Ablauf für Stufe III. |
| **TUIS** | Das Transport-Unfall-Informations- und Hilfeleistungssystem der chemischen Industrie nach dem Faltblatt des VCI: die drei Stufen der Hilfe, das National Response Center und die übrigen TUIS-Notrufzentralen mit ANRUFEN, und ein Formular für die Angaben zum Anruf, abzuhaken beim Durchgeben. Was eingetragen ist, bleibt nur auf dem Telefon und übersteht auch einen Neustart der App. |

### Allgemein

| Helfer | Was er tut |
|---|---|
| **Stoppuhr** | Zeit messen, zum Beispiel bei einer Übung. Läuft weiter, während ein anderer Helfer offen ist. Für die Leistungsprüfung Brand oder THL (Bayern) mit den Zeitansagen und der Höchstzeit der Richtlinie, oder mit eigenen Zeitmarken: Ton und Vibration an jeder Marke, über der Höchstzeit rot mit ZEIT ÜBERSCHRITTEN. |
| **Dokumente** | Die Unterlagen einer oder mehrerer eurer Wehren – SER, Alarmpläne, Dienstanweisungen –, einmal im Gerätehaus geladen und dann ohne Netz lesbar. Geladen werden nur PDFs, Bilder und Videos; geöffnet wird im passenden Betrachter des Telefons. |
| **Buchstabieralphabet** | Wörter für den Funk buchstabieren, wahlweise mit der alten Tafel (Anton, Berta, …), nach DIN 5009:2022 (Aachen, Berlin, …) oder mit dem NATO-Alphabet (Alfa, Bravo, …). |
| **ZMZ** | Zivil-Militärische Zusammenarbeit nach dem Handbuch von AGBF bund und DFV: die Taschenkarten für Einsätze mit der Bundeswehr – vom Militärfahrzeug und der Kolonne bis zu Truppenübungsplatz, Kaserne und Flugfeld –, die Verhaltensregeln, die militärischen Begriffe und die Rufnummer der Feldjäger. Dazu die allgemeinen Hinweise der Bundeswehr zum Flugunfall und die Warnsignale der INSARAG für Räumen, Ruhe und Weiterarbeiten. |

Weitere Helfer folgen. Welcher fehlt euch? Schreibt es unter
[Ideen](https://github.com/CodeForFire/FwAssist/discussions/categories/ideen).

## Ein Symbol pro Helfer

Nach der Installation hat jeder Helfer ein eigenes Symbol in der App-Übersicht
des Handys und öffnet sich damit direkt. Wer einen Helfer nicht braucht,
schaltet sein Symbol unter **Einstellungen** → **Symbole** aus – der Helfer bleibt in der App
erreichbar.
Ein Schalter darüber nimmt alle Symbole auf einmal weg und bringt beim
Einschalten die vorherigen zurück; ein zweiter legt fest, ob ein Helfer, der mit
einem Update dazukommt, ein eigenes Symbol bekommt.

## Datenschutz

Kein Konto, keine Anmeldung, kein eigener Server der App. Keine Telemetrie,
keine Werbung. Die App nutzt vier Berechtigungen:

- **Internetzugriff**, nur wenn unter **Einstellungen** → **Karten** Kartenpakete für die
  Hydrantenkarte geladen werden, wenn ihr dort **Kartenpakete aktuell halten** gewählt habt
  (dann prüft die App beim Öffnen, ob es neue Kartendaten gibt, und lädt sie erst auf Tipp) oder der Helfer **Dokumente** die
  Nextcloud-Freigaben eurer Wehren abgleicht, deren Link ihr eingebt. Dabei wird
  nichts über euch oder einen Einsatz gesendet; Karte und Dokumente
  funktionieren danach ohne Netz. Die Dokumente liegen nur auf dem Handy und
  nicht in der Datensicherung.
- **Standort**, erst wenn in der Hydrantenkarte der Richtungspfeil,
  **Mein Standort** oder **STANDORT ÜBERNEHMEN** zum ersten Mal benutzt wird, und nur solange der Pfeil offen
  ist oder die Karte den Standort sucht. Ist er freigegeben, sucht ihn die Karte
  auch beim Öffnen, solange kein Fahrzeug gesetzt ist. Der Standort wird
  nicht gesendet. Gespeichert wird er nur, wenn ihr ihn mit **STANDORT
  ÜBERNEHMEN** als Fahrzeugposition setzt oder in der Wasserförderung mit
  **AUFZEICHNUNG STARTEN** eine Schlauchstrecke aufzeichnet: nur auf dem Handy,
  nicht in der Datensicherung, bis ihr ihn löscht. Mit **GPX SPEICHERN** legt ihr
  eine Kopie der Strecke in einen Ordner eurer Wahl; sie bleibt bestehen, wenn
  ihr die Strecke in der App löscht.
- **Kamera**, erst wenn im Helfer **Dokumente** zum ersten Mal
  **QR-CODE SCANNEN** getippt wird, und nur, solange der Scanner offen ist. Sie
  liest nur den QR-Code eurer Wehr; die Bilder bleiben im Speicher und werden
  weder gespeichert noch gesendet.
- **Vibrieren**, nur um die Ankunft am Hydranten zu melden, zusammen mit einem
  kurzen Ton.

Die Angaben für den TUIS-Anruf und die Messwerte in den Rechnern bleiben nur auf
dem Handy und nicht in der Datensicherung.

## Installation

Die APK für Android 7.0 und neuer liegt bei den
[Releases](../../releases). Beim ersten Mal muss für den Browser oder
Dateimanager *Installation aus unbekannten Quellen* erlaubt werden. Ein Eintrag
im Play Store ist in Vorbereitung.

Bis Version 0.3.0-alpha.2 war FwAssist ein anderes Paket, und jede APK war mit
einem anderen Schlüssel signiert. Eine solche Version wird nicht aktualisiert:
Die neue App installiert sich daneben. Die alte App einmalig deinstallieren;
ihre Einstellungen und Schaummittel-Eingaben werden nicht übernommen. Danach
installieren sich neue Versionen einfach darüber.

### FwAssist auf dem iPhone

Fürs iPhone gibt es FwAssist als Web-App, ohne App Store und ohne Konto. Einmal
eingerichtet startet sie auch ohne Netz.

1. <https://codeforfire.github.io/fwassist-app/> in **Safari** öffnen und warten,
   bis die Übersicht erscheint.
2. Auf **Teilen** tippen (ab iOS 26 hinter den drei Punkten neben der
   Adresszeile), dann **Zum Home-Bildschirm**. Steht dort **Als Web-App öffnen**,
   bleibt es eingeschaltet.
3. FwAssist über das neue Symbol öffnen und **erst dort** unter
   **Einstellungen** → **Karten** die Kartenpakete laden. Was in Safari geladen
   wurde, gilt nicht für die App auf dem Home-Bildschirm.
4. Unter **Einstellungen** → **Status** auf **STATUS PRÜFEN** tippen: Dort steht,
   ob das iPhone ohne Netz bereit ist und was sonst noch fehlt. Am besten auch
   vor jedem Dienst.

Was anders ist als auf Android:

- Der Helfer **Dokumente** fehlt, ebenso eigene Symbole für einzelne Helfer und
  **GPX SPEICHERN** in der Wasserförderung.
- **Ton** gibt es nur, solange die App offen und das iPhone entsperrt ist. Die
  Stoppuhr bleibt bei stummgeschaltetem iPhone still. Vibration gibt es nicht.
- Der Bildschirm bleibt erst ab iOS 18.4 von selbst an, etwa beim Richtungspfeil.
- Die Höhen für die Wasserförderung sind auf ein Raster von 20 m gemittelt.
- **Mit VoiceOver lässt sich die App nicht bedienen:** Sie zeichnet alles in ein
  einziges Bild, VoiceOver findet darin keine Knöpfe. Im Test auf dem iPhone sagte
  es auf der Übersicht nur „Textfeld“ an, weiter ging es nicht.
- Wird das Symbol gelöscht, sind auch Karten und Eingaben weg.

Ausprobiert ist die Web-App bisher auf einem iPhone 15 Pro und einem iPhone 8 mit
iOS 16.7. Rückmeldungen von anderen Modellen gerne unter
[Discussions](https://github.com/CodeForFire/FwAssist/discussions).

### Downloads prüfen

Jedem Release liegt `SHA256SUMS.txt` bei, und die APK trägt einen
Sigstore-Herkunftsnachweis. Die Prüfsummen decken APK, Web-App und die SBOMs ab; alle
gehören zum Prüfen in denselben Ordner wie `SHA256SUMS.txt`:

```
sha256sum -c SHA256SUMS.txt
gh attestation verify fwassist-<version>.apk --repo CodeForFire/FwAssist
```

## Status

Frühe Entwicklung. Die App-Hülle steht, die Stoppuhr dient als Vorlage für alle
weiteren Helfer.

## Screenshots

| Übersicht | Stoppuhr | Einstellungen |
|---|---|---|
| ![Übersicht](docs/screenshots/01-uebersicht.png) | ![Stoppuhr](docs/screenshots/02-stoppuhr.png) | ![Einstellungen](docs/screenshots/03-einstellungen.png) |

| Stoppuhr: Leistungsprüfung über der Höchstzeit |
|---|
| ![Stoppuhr: Leistungsprüfung über der Höchstzeit](docs/screenshots/24-stoppuhr-leistungspruefung.png) |

| Buchstabieralphabet | Schaummittel |
|---|---|
| ![Buchstabieralphabet](docs/screenshots/04-funkalphabet.png) | ![Schaummittel](docs/screenshots/05-schaummittel.png) |

| RTH-Landeplatz bei Tag | RTH-Landeplatz bei Nacht |
|---|---|
| ![RTH-Landeplatz bei Tag](docs/screenshots/06-rth-landeplatz-tag.png) | ![RTH-Landeplatz bei Nacht](docs/screenshots/07-rth-landeplatz-nacht.png) |

| Dekon-Stufe I | Dekon-Stufe II | Dekon-Stufe III |
|---|---|---|
| ![Dekon-Stufe I](docs/screenshots/08-dekon-stufe-1.png) | ![Dekon-Stufe II](docs/screenshots/09-dekon-stufe-2.png) | ![Dekon-Stufe III](docs/screenshots/10-dekon-stufe-3.png) |

| Hydrantenkarte: die nächsten Hydranten | Hydrantenkarte: ein Hydrant | Hydrantenkarte: Richtungspfeil |
|---|---|---|
| ![Hydrantenkarte: die nächsten Hydranten](docs/screenshots/12-hydrantenkarte-naechste.png) | ![Hydrantenkarte: ein Hydrant](docs/screenshots/13-hydrantenkarte-hydrant.png) | ![Hydrantenkarte: Richtungspfeil](docs/screenshots/14-hydrantenkarte-pfeil.png) |

| Kennzeichnungen: Nummer auf der Warntafel | Kennzeichnungen: Gefahrzettel | Kennzeichnungen: GHS-Piktogramme |
|---|---|---|
| ![Kennzeichnungen: Nummer auf der Warntafel](docs/screenshots/15-kennzeichnungen-nummer.png) | ![Kennzeichnungen: Gefahrzettel](docs/screenshots/16-kennzeichnungen-gefahrzettel.png) | ![Kennzeichnungen: GHS-Piktogramme](docs/screenshots/17-kennzeichnungen-ghs.png) |

| Kennzeichnungen: Rohrleitungen | Kennzeichnungen: Gasflaschen | Kennzeichnungen: UN-Nummer |
|---|---|---|
| ![Kennzeichnungen: Rohrleitungen](docs/screenshots/18-kennzeichnungen-rohrleitungen.png) | ![Kennzeichnungen: Gasflaschen](docs/screenshots/19-kennzeichnungen-gasflaschen.png) | ![Kennzeichnungen: UN-Nummer](docs/screenshots/22-kennzeichnungen-un-nummer.png) |

| Kennzeichnungen: Suche nach dem Stoff |
|---|
| ![Kennzeichnungen: Suche nach dem Stoff](docs/screenshots/23-kennzeichnungen-stoff.png) |

| Strahlenschutz | Sandsack | Sandsack: Deichverteidigung |
|---|---|---|
| ![Strahlenschutz](docs/screenshots/20-strahlenschutz.png) | ![Sandsack](docs/screenshots/21-sandsack.png) | ![Sandsack: Deichverteidigung](docs/screenshots/40-sandsack-deichverteidigung.png) |

| Sandsack: Quellkade |
|---|
| ![Sandsack: Quellkade](docs/screenshots/41-sandsack-quellkade.png) |

| ZMZ: Taschenkarte Kolonne | ZMZ: Flugunfall | ZMZ: Warnsignale |
|---|---|---|
| ![ZMZ: Taschenkarte Kolonne](docs/screenshots/34-zmz-kolonne.png) | ![ZMZ: Flugunfall](docs/screenshots/35-zmz-flugunfall.png) | ![ZMZ: Warnsignale](docs/screenshots/36-zmz-signale.png) |

| TUIS: Stufen | TUIS: Anfordern | TUIS: Bereithalten |
|---|---|---|
| ![TUIS: Stufen](docs/screenshots/37-tuis-stufen.png) | ![TUIS: Anfordern](docs/screenshots/38-tuis-anfordern.png) | ![TUIS: Bereithalten](docs/screenshots/39-tuis-bereithalten.png) |

| Gefahrgut - Erstmaßnahmen: GAMS | Gefahrgut - Erstmaßnahmen: Absperren | Gefahrgut - Erstmaßnahmen: Erkunden |
|---|---|---|
| ![Gefahrgut - Erstmaßnahmen: GAMS](docs/screenshots/42-erstmassnahmen-gams.png) | ![Gefahrgut - Erstmaßnahmen: Absperren](docs/screenshots/43-erstmassnahmen-absperren.png) | ![Gefahrgut - Erstmaßnahmen: Erkunden](docs/screenshots/44-erstmassnahmen-erkunden.png) |

| Seilwinde: Eingaben | Seilwinde: eine lose Rolle | Seilwinde: zwei Rollen nötig |
|---|---|---|
| ![Seilwinde: Eingaben](docs/screenshots/45-seilwinde-zugkraft.png) | ![Seilwinde: eine lose Rolle](docs/screenshots/46-seilwinde-umgelenkt.png) | ![Seilwinde: zwei Rollen nötig](docs/screenshots/47-seilwinde-zwei-rollen.png) |

| Seilwinde: Umlenkungen |
|---|
| ![Seilwinde: Umlenkungen](docs/screenshots/48-seilwinde-umlenkungen.png) |

| Baustoffe im Brand: Holz | Baustoffe im Brand: So wird gerechnet | Baustoffe im Brand: Stahl |
|---|---|---|
| ![Baustoffe im Brand: Holz](docs/screenshots/49-baustoffe-holz.png) | ![Baustoffe im Brand: So wird gerechnet](docs/screenshots/50-baustoffe-rechenweg.png) | ![Baustoffe im Brand: Stahl](docs/screenshots/51-baustoffe-stahl.png) |

| Motorsäge: Modul A | Motorsäge: Modul B | Motorsäge: Modul C |
|---|---|---|
| ![Motorsäge: Modul A](docs/screenshots/52-motorsaege-modul-a.png) | ![Motorsäge: Modul B](docs/screenshots/53-motorsaege-modul-b.png) | ![Motorsäge: Modul C](docs/screenshots/54-motorsaege-modul-c.png) |

| Motorsäge: Modul D | Motorsäge: Sicherheit | Motorsäge: Einsatz |
|---|---|---|
| ![Motorsäge: Modul D](docs/screenshots/55-motorsaege-modul-d.png) | ![Motorsäge: Sicherheit](docs/screenshots/56-motorsaege-sicherheit.png) | ![Motorsäge: Einsatz](docs/screenshots/57-motorsaege-einsatz.png) |

| Motorsäge: Musterstock | Motorsäge: Einfaches Rigging |
|---|---|
| ![Motorsäge: Musterstock](docs/screenshots/58-motorsaege-musterstock.png) | ![Motorsäge: Einfaches Rigging](docs/screenshots/59-motorsaege-rigging.png) |

| Elektro: Regeln | Elektro: Abstand | Elektro: Löschen |
|---|---|---|
| ![Elektro: Regeln](docs/screenshots/60-elektro-regeln.png) | ![Elektro: Abstand](docs/screenshots/61-elektro-abstand.png) | ![Elektro: Löschen](docs/screenshots/62-elektro-loeschen.png) |

| Elektro: Freileitung | Elektro: PV / Speicher | Elektro: E-Fahrzeug |
|---|---|---|
| ![Elektro: Freileitung](docs/screenshots/63-elektro-freileitung.png) | ![Elektro: PV / Speicher](docs/screenshots/64-elektro-pv-speicher.png) | ![Elektro: E-Fahrzeug](docs/screenshots/65-elektro-e-fahrzeug.png) |

| Elektro: Einsatz | Elektro: Isolatorlängen | Elektro: PV-Anlage |
|---|---|---|
| ![Elektro: Einsatz](docs/screenshots/66-elektro-einsatz.png) | ![Elektro: Isolatorlängen](docs/screenshots/67-elektro-isolatoren.png) | ![Elektro: PV-Anlage](docs/screenshots/68-elektro-pv-anlage.png) |

| Schneelast: Wiegen | Schneelast: So wird gerechnet |
|---|---|
| ![Schneelast: Wiegen](docs/screenshots/69-schneelast-wiegen.png) | ![Schneelast: So wird gerechnet](docs/screenshots/70-schneelast-rechenweg.png) |

| Schneelast: Zone | Schneelast: Einsatz | Schneelast: So wird gemessen |
|---|---|---|
| ![Schneelast: Zone](docs/screenshots/73-schneelast-zone.png) | ![Schneelast: Einsatz](docs/screenshots/71-schneelast-einsatz.png) | ![Schneelast: So wird gemessen](docs/screenshots/72-schneelast-messen.png) |

| Wasserförderung: Einstellungen | Wasserförderung: Karte | Wasserförderung: Pumpen und Abschnitte |
|---|---|---|
| ![Wasserförderung: Einstellungen](docs/screenshots/74-wasserfoerderung-einstellungen.png) | ![Wasserförderung: Karte](docs/screenshots/75-wasserfoerderung-karte.png) | ![Wasserförderung: Pumpen und Abschnitte](docs/screenshots/76-wasserfoerderung-abschnitte.png) |

| Wasserförderung: Aufzeichnung | Wasserförderung: Verstärkerpumpe nötig |
|---|---|
| ![Wasserförderung: Aufzeichnung](docs/screenshots/77-wasserfoerderung-aufzeichnung.png) | ![Wasserförderung: Verstärkerpumpe nötig](docs/screenshots/78-wasserfoerderung-alarm.png) |

## Mitmachen & Kontakt

Fragen, Ideen und Berichte von der letzten Übung gerne unter
[Discussions](https://github.com/CodeForFire/FwAssist/discussions) – auf Deutsch
oder Englisch. Sicherheitslücken bitte vertraulich melden, siehe
[SECURITY.md](SECURITY.md).

## For developers

FwAssist is a single Android app hosting small, independent helper tools for
fire brigades: .NET 10 + Avalonia 12, the same stack, theme, workflows and
rules as [Lagebuch](https://github.com/CodeForFire/lagebuch), with a mobile-only
focus. The code and its documentation are in English, as are issues, pull
requests and commit messages; the UI is German. Conventions are in
[CONTRIBUTING.md](CONTRIBUTING.md) and, in full, in [AGENTS.md](AGENTS.md) and the
[docs/agents/](docs/agents) files it points to.

### FwAssist on an iPhone

FwAssist runs on an iPhone as a web app, without the App Store and without an account. Once
set up, it starts without a network. Its UI is German.

1. Open <https://codeforfire.github.io/fwassist-app/> in **Safari** and wait for the overview.
2. Tap **Share** (from iOS 26 on behind the three dots beside the address bar), then **Add to Home
   Screen**. If it offers **Open as Web App**, leave that on.
3. Open FwAssist from its new icon and load the maps **there**, under **Einstellungen** →
   **Karten**. What was loaded in Safari does not count for the installed app.
4. **Einstellungen** → **Status** → **STATUS PRÜFEN** says whether the iPhone is ready without a
   network. Check it before every shift.

What differs from Android: there is no Dokumente helper, no icon per helper and no
GPX SPEICHERN in the Wasserförderung. Tones play
only while the app is open and the iPhone unlocked, the Stoppuhr stays quiet on a silenced
iPhone, and nothing vibrates. The screen stays on by itself only from iOS 18.4 on. The
Wasserförderung's heights are averaged to a 20 m grid. **VoiceOver cannot operate the app:** it
draws into a single canvas in which VoiceOver finds no buttons. Tried on an iPhone, it said only
„Textfeld“ on the overview, and there was no way on. Deleting the icon deletes the maps and everything entered. So far it has been
tried on an iPhone 15 Pro and an iPhone 8 with iOS 16.7.

### Layout

```
src/FwAssist.Core/            values and rules shared by every helper (no dependencies)
src/FwAssist.AppLogic/        shell view models and service seams (no Avalonia)
src/FwAssist.Ui/              Avalonia App, theme, shell views
src/Helpers/<Name>/         one helper: FwAssist.Helpers.<Name> (logic) + .Ui (views)
src/FwAssist.Composition/     the list of helpers, wired by hand
src/FwAssist.App.Android/     thin Android head, one launcher alias per helper
src/FwAssist.App.Browser/     thin browser head, the web app for iPhones
```

Adding a helper is a checklist: see
[docs/agents/adding-a-helper.md](docs/agents/adding-a-helper.md).

### Build & Test

The SDK version is pinned in `global.json`. The Android head is built in Docker,
because `Microsoft.Android.Sdk` rejects any JDK newer than 21 (`XA0030`):

```bash
make ci                      # build + test + format check, everything but the Android head
make apk                     # the APK, in Docker
make apk ABI=android-x64     # one ABI only, for an emulator
make run-android             # boot the emulator, install and launch
make phone-screenshots       # render every screen to out/phone-screenshots
make screenshots             # regenerate docs/screenshots
make mutate PROJECT=Helpers.Stoppuhr SINCE=origin/main
make web-offline-test        # build the web app and test it without a network
```

Run `make` for the full list.

### Releasing

Pushing a version tag builds the APK and the web app and publishes both as a GitHub release; the
Google Play bundle is built locally with the upload key. See
[docs/releasing.md](docs/releasing.md).

## License

[MIT](LICENSE)
