# Changelog

All notable changes to this project are documented in this file.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).
This project is pre-1.0 — breaking changes may occur in any release; see
[Semantic Versioning](https://semver.org/spec/v2.0.0.html) for what that means
once we reach 1.0.

## [Unreleased]

Unreleased entries are not kept in this file. Each change carries its own file under
[`changelog.d/`](changelog.d/), which is assembled into a section here when a release is
cut — see [CONTRIBUTING.md](CONTRIBUTING.md). For the commits themselves, see the
[unreleased changes][Unreleased].

<!-- towncrier release notes start -->

## [0.8.0] - 2026-12-29

The new Wasserförderung plans a long Schlauchstrecke on the offline map or records it while it is driven, and sounds an alarm where a Verstärkerpumpe is needed; the new Schneelast works out the snow load on a roof from weighed samples. With the road graph of a Kartenpaket loaded, the Hydrantenkarte measures the Schlauchweg along streets and paths, and the Richtungspfeil leads the way on foot. Every helper that uses abbreviations explains them behind a book button, and more helpers show the result beside the inputs on a tablet. The app asks for a disclaimer to be confirmed on the first start, and opens faster. There was no final 0.7.0: this release holds everything since 0.6.0.

### Added

- [#227](https://github.com/CodeForFire/FwAssist/pull/227) - Einstellungen offers STRASSENNETZ LADEN for each installed Kartenpaket whose build carries a road graph, which is downloaded, checked against the catalogue's checksum and kept beside the pack, and is fetched again with a pack update once loaded (#60).
- [#229](https://github.com/CodeForFire/FwAssist/pull/229) - The app finds routes on foot and by vehicle on the phone itself, from a Kartenpaket's downloaded road graph, keeping to one-way streets and bollards, so the Hydrantenkarte can measure and guide along the ways a hose and a Trupp really take (#60).
- [#233](https://github.com/CodeForFire/FwAssist/pull/233) - With the road graph loaded, the Hydrantenkarte ranks the nearest Hydranten by the Schlauchweg over streets and paths instead of the Luftlinie, counts the B-Schläuche along it, draws it on the map and shows under SO WIRD GERECHNET how each figure is worked out (#60).
- [#234](https://github.com/CodeForFire/FwAssist/pull/234) - With the road graph loaded, the Richtungspfeil follows the way on foot to the Hydrant instead of pointing through the houses: it shows the distance left along the way with the Luftlinie beneath, names the next turn and searches the way again once the walker leaves it (#60).
- [#275](https://github.com/CodeForFire/FwAssist/pull/275) - The Richtungspfeil shows how accurate the compass is where the phone says so, and warns with "Kompass ungenau: Handy in Achterform bewegen." when the heading cannot be trusted (#262).
- [#286](https://github.com/CodeForFire/FwAssist/pull/286) - On the first start FwAssist shows a disclaimer that has to be ticked and confirmed before the app opens, and Info shows the same text again later (#279).
- [#288](https://github.com/CodeForFire/FwAssist/pull/288) - Every helper whose pages use abbreviations has a book button in the title bar that lists what they stand for, those on the current tab first (#280).
- [#303](https://github.com/CodeForFire/FwAssist/pull/303) - New helper Schneelast works out the snow load on a roof from weighed samples, compares it with the Schneelast in the building's Statik, estimates what today's norm requires from the Schneelastzone and the height, and lists the signs of collapse and the rules for measuring and clearing (#18).
- [#305](https://github.com/CodeForFire/FwAssist/pull/305) - The new Wasserförderung helper plans a long Schlauchstrecke between two points on the offline map, or records it by GPS while it is driven and sounds an alarm where a Verstärkerpumpe is needed, with the pumps placed by friction and height, the sections, hoses, reserves, filling time and calculation shown, for which a Kartenpaket now also keeps its heights (HÖHEN LADEN for one already installed) (#14).
- [#316](https://github.com/CodeForFire/FwAssist/pull/316) - The Wasserförderung asks before a pump is set or moved to less than 100 m of hose after the one before it, so a stray tap no longer adds a pump unnoticed (#315).
- [#320](https://github.com/CodeForFire/FwAssist/pull/320) - The Wasserförderung saves a planned or recorded Schlauchstrecke with its pumps as a GPX file, in a folder the user picks (#314).
- [#321](https://github.com/CodeForFire/FwAssist/pull/321) - The Wasserförderung calculates a Schlauchstrecke that ends in an open Behälter, whose last section may be longer, and asks at the end of a drive whether a pump that is no longer needed may go (#304).

### Changed

- [#268](https://github.com/CodeForFire/FwAssist/pull/268) - With a hydrant open, the Hydrantenkarte labels only that hydrant, shows PFEIL ZUM HYDRANTEN as the one action at the bottom, leads its card with the Schlauchweg, returns to the list of NÄCHSTE HYDRANTEN when that card is closed, which system Back now does too, puts the position's accuracy on MEIN STANDORT and keeps the map's licence line to one line with the full text behind an (i) (#261).
- [#272](https://github.com/CodeForFire/FwAssist/pull/272) - The Hydrantenkarte measures every Schlauchweg from the vehicle that gets the water instead of from the Einsatzstelle, and STANDORT ÜBERNEHMEN sets that vehicle to the phone's current position, with a bar running while the GPS gets accurate enough, and that position is kept on the phone only, outside the backup, until it is deleted.
- [#273](https://github.com/CodeForFire/FwAssist/pull/273) - The app opens faster from a cold start, about a third faster on the older phone it was measured on, because its code is now compiled in the build instead of on the phone at every start; the download is larger in return, by about 11 MB for an arm64 phone.
- [#289](https://github.com/CodeForFire/FwAssist/pull/289) - The Strahlenschutz helper gives every dose under BIOLOGISCHE WIRKUNG in Sievert instead of mixing Sievert and Gray, and says how the two convert (#287).
- [#292](https://github.com/CodeForFire/FwAssist/pull/292) - Nine helpers now spell an abbreviation out where it first appears on a tab, such as "Massenanfall von Verletzten (MANV)" on the RTH-Landeplatz, so a crew no longer has to look it up (#290).
- [#299](https://github.com/CodeForFire/FwAssist/pull/299) - Schaummittel shows the results beside the inputs on a tablet held sideways, and hides ZURÜCKSETZEN while the soft keyboard is open, so the form has more room.
- [#301](https://github.com/CodeForFire/FwAssist/pull/301) - Sandsack, Seilwinde, Strahlenschutz and Baustoffe im Brand now show the results beside the inputs on a tablet or a phone held sideways, as Schaummittel does, and on every device ZURÜCKSETZEN makes room for the form while the keyboard is open.
- [#302](https://github.com/CodeForFire/FwAssist/pull/302) - The rules for contributors and coding agents are split into shorter files under `docs/agents/`, each read only when the work needs it.
- [#308](https://github.com/CodeForFire/FwAssist/pull/308) - The room a page leaves for the soft keyboard is now decided in the shell's view model, where it is tested without a view; nothing changes on screen.
- [#309](https://github.com/CodeForFire/FwAssist/pull/309) - The page Über FwAssist shows the app's icon and the CodeForFire helmet, and the colours, text sizes, fonts and launcher icon now come from the brand files that Lagebuch and Freizeichen use too, with no change to how they look.
- [#310](https://github.com/CodeForFire/FwAssist/pull/310) - The Schneelast and the settings of the Wasserförderung show their results beside the inputs on a wide screen too, such as a tablet held sideways, so the result stays in view while typing.
- [#318](https://github.com/CodeForFire/FwAssist/pull/318) - While a route is driven in the Wasserförderung, the button that ends the recording now reads WASSERABGABE SETZEN instead of AUFZEICHNUNG BEENDEN, the word the helper uses for that point everywhere else (#311).
- [#323](https://github.com/CodeForFire/FwAssist/pull/323) - The background and the single-colour layer of the launcher icon come from the CodeForFire brand files too, with no change to how the icon looks.
- [#326](https://github.com/CodeForFire/FwAssist/pull/326) - In the Wasserförderung, the button below a finished Schlauchstrecke now reads PUMPEN, GPX UND EINSTELLUNGEN instead of PUMPEN UND ABSCHNITTE, so that it also points to the GPX export and the settings, and the list of abbreviations explains GPX (#324).
- [#327](https://github.com/CodeForFire/FwAssist/pull/327) - In the Wasserförderung, PUMPEN UND ABSCHNITTE now shows the metres and the number of Schläuche between each two points of the route and ends with the Wasserabgabe and its Schaltreihe, and SO WIRD GERECHNET moved to the end of the page, so that GPX SPEICHERN and the other buttons follow the list directly (#325).

### Fixed

- [#271](https://github.com/CodeForFire/FwAssist/pull/271) - The app no longer closes when the launcher icon it was opened with is switched off in Einstellungen.
- [#277](https://github.com/CodeForFire/FwAssist/pull/277) - Opening a hydrant on the Hydrantenkarte now moves the map so that the whole Schlauchweg from the vehicle shows, and the hydrant's blue sign stands on the side the Schlauchweg leaves free instead of over it.
- [#278](https://github.com/CodeForFire/FwAssist/pull/278) - Leaving the app and opening it again, or changing the phone's font size, no longer keeps every earlier window in memory, which cost about 3 MB each time (#276).
- [#283](https://github.com/CodeForFire/FwAssist/pull/283) - The Gefahrgut - Erstmaßnahmen helper lists the zones from the inside out, Rot, Gelb, Grün, and shows them in a drawing that also compares the distances for larger amounts of explosives, and on every reference page the letters and bullets now line up with the text beside them (#281).
- [#285](https://github.com/CodeForFire/FwAssist/pull/285) - With the first Kartenpaket the app asks whether to keep the packs current; if so, it looks for new map data when it is opened, says so on the overview and leaves the download to a tap, and a switch at the top of Einstellungen → Karten changes the choice (#284).
- [#294](https://github.com/CodeForFire/FwAssist/pull/294) - The Motorsäge helper's Fällheberschnitt now ends with tipping the tree over with the Fällheber, and no longer mentions wedges, in the text and in the drawing (#291).
- [#299](https://github.com/CodeForFire/FwAssist/pull/299) - On Android 14 and older, a page keeps its full height above the soft keyboard instead of losing the keyboard's height twice, which left a tablet held sideways almost nothing of the form.
- [#313](https://github.com/CodeForFire/FwAssist/pull/313) - In the Wasserförderung, the question before AUFZEICHNUNG LÖSCHEN or STRECKE LÖSCHEN scrolls into view and takes the focus instead of opening below the visible part of the page (#312).
- [#319](https://github.com/CodeForFire/FwAssist/pull/319) - In the Wasserförderung, a single Wegpunkt set in PLANEN can be moved and deleted, by a tap on it or with WEGPUNKT ÄNDERN, also while no route is found (#317).
- [#329](https://github.com/CodeForFire/FwAssist/pull/329) - In the Wasserförderung, TalkBack now reads out what AUFZEICHNUNG LÖSCHEN and STRECKE LÖSCHEN delete, and stays at a question that opens instead of starting again at the title bar (#328).
- [#330](https://github.com/CodeForFire/FwAssist/pull/330) - In the Wasserförderung, TalkBack now starts on the page that opens, such as the list of pumps, instead of at the title bar (#328).


## [0.6.0] - 2026-12-21

Five new helpers: Baustoffe im Brand works out what is left of a burning timber member and how Stahl, Beton and Mauerwerk behave in a fire, Seilwinde works out the Zugkraft a load needs and when a lose Rolle helps, Motorsäge and Elektro carry the Fälltechniken and the rules near live parts, and Gefahrgut - Erstmaßnahmen lists the first steps at a Gefahrgut-Einsatz. Einstellungen is split into four tabs, its order shows the Bereiche as the overview does, and SYMBOLE switches every helper's icon at once. The measurements typed into a Rechner stay on the phone and out of Android's backup. Labels hold up at a large text size, and TalkBack stops once per chip, row or tile.

### Added

- [#218](https://github.com/CodeForFire/FwAssist/pull/218) - A new helper, Gefahrgut - Erstmaßnahmen, lists the first steps at a Gefahrgut-Einsatz from FwDV 500 in three tabs, GAMS, ABSPERREN and ERKUNDEN, including how to get at a Beförderungspapier that is carried only electronically (#117).
- [#219](https://github.com/CodeForFire/FwAssist/pull/219) - A new Brand helper, Baustoffe im Brand, works out the Abbrandtiefe, Restquerschnitt, Restfläche and Rest-Biegewiderstand of a timber member after a given burn time by DIN EN 1995-1-2, with a drawing and its Rechenweg, and lists how Stahl, Beton and Mauerwerk behave in a fire and the signs of collapse (#16).
- [#220](https://github.com/CodeForFire/FwAssist/pull/220) - A new helper, Seilwinde, works out the Zugkraft a load needs from the Bergetabelle of the Landesfeuerwehrverband Kärnten, shows it in yellow when one lose Rolle is needed and in red when that is not enough, with a hint when 2 Rollen would do, and lists the forces on the Seil and the Anschlagmittel, the common Umlenkungen and a NUR EIN HINWEIS card on both tabs (#17).
- [#223](https://github.com/CodeForFire/FwAssist/pull/223) - The Seilwinde names the smallest Rundschlinge for each Anschlagmittel and lists what a Festpunkt holds, after the Taschenkarten of Heavy Rescue Germany, which also replace the 50 kN a Windenfahrzeug was said to hold with 40 kN lengthwise and 20 kN sideways and give the Umlenkrolle's load in bands by angle (#17).
- [#239](https://github.com/CodeForFire/FwAssist/pull/239) - A new THL helper, Motorsäge, shows the Fälltechniken of Modul A, B, C and D with the Bavarian measures, one tab per module plus SICHERHEIT and EINSATZ, with 17 drawings, simple rigging and a rule of thumb for the weight of a stem piece, and every section names its source (#122).
- [#246](https://github.com/CodeForFire/FwAssist/pull/246) - A new THL helper, Elektro, shows the five Sicherheitsregeln, the approach and Strahlrohr distances of DIN VDE 0132 for AC and DC up to 380 kV, how to estimate a Freileitung's voltage from its insulators, Photovoltaik with Speicher and Elektrofahrzeuge in seven tabs with six drawings, and every section names its source (#245).
- [#249](https://github.com/CodeForFire/FwAssist/pull/249) - SYMBOLE in Einstellungen has a switch above the helpers that takes every helper's own icon off at once and brings back those that were on, and a switch that decides whether a helper an update brings gets an icon of its own.

### Changed

- [#221](https://github.com/CodeForFire/FwAssist/pull/221) - The Seilwinde lists the Untergrund classes in one column, from fester Grund to Schlamm bis Aufbau, instead of a two-column grid (#17).
- [#222](https://github.com/CodeForFire/FwAssist/pull/222) - On a phone held sideways, the Seilwinde puts its result bar and ZURÜCKSETZEN in one row, so the page keeps room for the inputs (#17).
- [#248](https://github.com/CodeForFire/FwAssist/pull/248) - Einstellungen shows its sections as four tabs, ANZEIGE, ÜBERSICHT, SYMBOLE and KARTEN, instead of one page that grew by two rows with every helper, and a helper that needs a Kartenpaket opens it at KARTEN (#247).
- [#256](https://github.com/CodeForFire/FwAssist/pull/256) - Strahlenschutz, Gefahrgut - Erstmaßnahmen, Baustoffe, Motorsäge and Elektro now share one layout for their reference sections, which look and read exactly as before (#244).

### Fixed

- [#231](https://github.com/CodeForFire/FwAssist/pull/231) - ZURÜCKSETZEN and RÜCKGÄNGIG in a Rechner now save all its fields in one write, so an app killed at that moment can no longer bring back some of the old numbers (#230).
- [#232](https://github.com/CodeForFire/FwAssist/pull/232) - TalkBack stops once on a chip, a row, a tile or a drawing instead of again on every text inside it, and reads the parts of a scroll bar in German (#225).
- [#251](https://github.com/CodeForFire/FwAssist/pull/251) - SCHRIFTGRÖSSE and DARSTELLUNG in Einstellungen list their choices one to a row, and the Stoppuhr's Zeitvorgaben take fewer columns when a label no longer fits, so no choice loses letters at large text on a narrow phone (#250).
- [#253](https://github.com/CodeForFire/FwAssist/pull/253) - Button labels no longer break inside a word or lose letters at large text: the Stoppuhr's START and ZURÜCKSETZEN stack once ZURÜCKSETZEN no longer fits half the width, the Sandsack's Deichverteidigung headings shrink to fit, the Schaummittel's Verschäumungszahl presets take fewer columns, and a home tile's icon or a SYMBOLE switch moves above or below its text (#252).
- [#258](https://github.com/CodeForFire/FwAssist/pull/258) - The order in Einstellungen now shows the Bereiche as the overview does, so a whole Bereich moves with its helpers and a helper moves within its Bereich (#257).
- [#259](https://github.com/CodeForFire/FwAssist/pull/259) - ANRUFEN in ZMZ and TUIS, the Stoppuhr's Zeitvorgaben, the Seilwinde's choices and the map's zoom buttons have their button lettering back, a Zeitvorgabe is greyed again while the Stoppuhr runs, and ANRUFEN on the red TUIS button stays white in the light theme.

### Security

- [#228](https://github.com/CodeForFire/FwAssist/pull/228) - The measurements typed into the Schaummittel, Sandsack, Seilwinde, Strahlenschutz and Baustoffe calculators stay on the phone and no longer go into Android's backup, while equipment values such as the Zumischrate or a winch's Nennzugkraft still do (#226).
- [#238](https://github.com/CodeForFire/FwAssist/pull/238) - Measurements an older version left in Android's backup now move to the phone as soon as the app starts, not only once their Rechner is opened, and a move the phone cannot store no longer loses the value (#237).


## [0.5.0] - 2026-12-20

Three new helpers: Dokumente keeps an offline copy of a Wehr's Nextcloud share and adds a Wehr by scanning its QR code, ZMZ carries the Taschenkarten for Einsätze with the Bundeswehr, and TUIS shows the Stufen, the Leitstellen with ANRUFEN and a form for the call. The Sandsack helper gains a DEICHVERTEIDIGUNG tab. The Hydrantenkarte draws more of the ground, numbers the nearest hydrants in its list and on their flags, waits for an accurate MEIN STANDORT, and leads straight to the Kartenpakete when one is missing. The overview describes each helper in fewer words, and tabs and titles hold up at a large text size.

### Added

- [#182](https://github.com/CodeForFire/FwAssist/pull/182) - A new Dokumente helper keeps an offline copy of the Nextcloud public shares of one or more Wehren and opens their documents in the phone's viewer.
- [#187](https://github.com/CodeForFire/FwAssist/pull/187) - The Dokumente helper adds a Wehr by scanning its QR code in the Gerätehaus with FwAssist's own scanner, which needs the camera permission and sends nothing anywhere.
- [#194](https://github.com/CodeForFire/FwAssist/pull/194) - The Hydrantenkarte draws parking, garages, helipads and a Feuerwehr's grounds where a Kartenpaket carries them, and scrub, sand, village greens and the other areas the map already held, with every small area drawn over the larger one around it instead of being hidden under a meadow.
- [#198](https://github.com/CodeForFire/FwAssist/pull/198) - A new ZMZ helper carries the Zivil-Militärische Zusammenarbeit handbook's Taschenkarten for Einsätze with the Bundeswehr, its rules of conduct and military terms, the Bundeswehr's general guidance on a Flugunfall, the Feldjäger's number and the INSARAG warning signals (#197).
- [#202](https://github.com/CodeForFire/FwAssist/pull/202) - The ZMZ helper has an ANRUFEN button under the Feldjäger and Unfalldienst numbers that opens the phone's dialer with the number filled in, and says to dial by hand where there is no dialer (#199).
- [#206](https://github.com/CodeForFire/FwAssist/pull/206) - A new helper, TUIS, shows the three Stufen of the chemical industry's Transport-Unfall-Informations- und Hilfeleistungssystem, the National Response Center and the other TUIS-Leitstellen with ANRUFEN, and a form for the call that stays on the phone only and survives the app being closed (#205).
- [#209](https://github.com/CodeForFire/FwAssist/pull/209) - The Sandsack helper has a DEICHVERTEIDIGUNG tab with the rest of the THW Taschenkarte Deichverteidigung in our own words and drawings: the Sandsack, the Sandsackdamm table, the Quellkade, the Deichfußsicherung, the terms at a Deich and the materials (#83).
- [#214](https://github.com/CodeForFire/FwAssist/pull/214) - The Hydrantenkarte numbers the nearest hydrants in its list and shows the same number on their flags on the map while the list is open (#213).

### Changed

- [#212](https://github.com/CodeForFire/FwAssist/pull/212) - The overview describes Schaummittel, RTH-Landeplatz, Sandsack, Kennzeichnungen, TUIS, Strahlenschutz and the Stoppuhr in shorter words that name what each helper offers (#211).
- [#216](https://github.com/CodeForFire/FwAssist/pull/216) - ZU DEN KARTENPAKETEN in the Hydrantenkarte opens Einstellungen at the Kartenpakete instead of at the top, and system Back from there returns to the map (#215).

### Fixed

- [#193](https://github.com/CodeForFire/FwAssist/pull/193) - MEIN STANDORT now waits up to 20 seconds for a fix accurate to 15 m instead of keeping the first one, which could be an old position from before the phone left the building, and draws the fix's accuracy as a circle around the dot.
- [#201](https://github.com/CodeForFire/FwAssist/pull/201) - At a large text size on a narrow phone, a helper's tabs take fewer columns instead of breaking a label inside a word or losing letters, and a page title too long for the title bar is shown smaller instead of being cut off (#200).
- [#208](https://github.com/CodeForFire/FwAssist/pull/208) - The TUIS form no longer splits a character at its 200-character limit, clears a field's tick when its value is corrected, and stays on the phone during an Android device-to-device transfer, as the Hydrantenkarte's Einsatzstelle now does too (#205).

### Security

- [#204](https://github.com/CodeForFire/FwAssist/pull/204) - The Dokumente helper now downloads and opens only PDF, image and video files, so an app, a web page, an SVG or an Office file on a Wehr's share never reaches the phone, and an update says how many files it left out.


## [0.4.1] - 2026-12-11

The Hydrantenkarte's list of the nearest hydrants says what each one is: its Bauart and Nennweite, where OpenStreetMap has them, stand above the distance, and the B-Schläuche count reads as the minimum it is, because it is worked out from the Luftlinie.

### Changed

- [#189](https://github.com/CodeForFire/FwAssist/pull/189) - Hydrantenkarte: each hydrant in the list of the nearest now shows its Bauart and Nennweite (DN) where OpenStreetMap has them, and its B-Schläuche count reads "mind.", because it is worked out from the Luftlinie and the hose follows the street (#188).


## [0.4.0] - 2026-12-11

A release for the phone in a gloved hand, outdoors and under stress. The app has a light theme, follows Android's font size and "Animationen entfernen", gives TalkBack what changes on screen, keeps to a column on a tablet, and never lets the soft keyboard cover the field being typed into. A running Stoppuhr survives Android killing the app and keeps the screen on, its Vorgabe is locked until the time is back at 00:00, and it calls the Zeitansagen in seconds. Destructive actions ask first or offer RÜCKGÄNGIG. The Hydrantenkarte opens on the phone's own position when no Einsatzstelle is set and says what is missing when a Kartenpaket or the Standort is. Strahlenschutz trades its ABSTAND and ABSPERRUNG Rechner for two reference tabs after FwDV 500.

### Added

- [#154](https://github.com/CodeForFire/FwAssist/pull/154) - TalkBack now reads out results, input errors, status messages and the Stoppuhr's Zeitmarken as they change, reads a page before the buttons under it, and reads a tile on the overview together with its summary (#129).
- [#168](https://github.com/CodeForFire/FwAssist/pull/168) - The app has a light theme: DARSTELLUNG in Einstellungen offers SYSTEM, HELL and DUNKEL, and SYSTEM, the default, follows the phone's light or dark setting (#167).
- [#183](https://github.com/CodeForFire/FwAssist/pull/183) - Without an Einsatzstelle, the Hydrantenkarte now opens on the phone's own position once the location permission is granted, without asking for it or saying anything when no position comes (#180).

### Changed

- [#149](https://github.com/CodeForFire/FwAssist/pull/149) - The Kennzeichnungen search now looks only in the chosen tab: the Gefahrnummer is read on WARNTAFEL, ADR Tabelle A is searched on UN-NUMMER, and the group note stays visible during a search (#148).
- [#150](https://github.com/CodeForFire/FwAssist/pull/150) - Strahlenschutz replaces the ABSTAND and ABSPERRUNG Rechner with two reference tabs, EINSATZ and STRAHLUNG, after FwDV 500 (2022) and the Bundesamt für Strahlenschutz, and lists the Versandstück-Kategorien below the TKZ-Rechner (#113).
- [#153](https://github.com/CodeForFire/FwAssist/pull/153) - The text now follows the font size set for the whole phone in Android, on top of SCHRIFTGRÖSSE, and a button grows with its label instead of cutting it off (#129).
- [#155](https://github.com/CodeForFire/FwAssist/pull/155) - Einstellungen: arrows move a helper up and down in REIHENFOLGE IN DER ÜBERSICHT without dragging, a tap anywhere on a row switches its launcher icon, a failed Kartenpaket action is framed with a warning sign, and LISTE LADEN shows that it is loading (#129).
- [#156](https://github.com/CodeForFire/FwAssist/pull/156) - Hydrantenkarte: the banner leads to the Kartenpakete or to Android's settings when a Kartenpaket, the Standort permission or location itself is missing, the Richtungspfeil warns when only the approximate Standort is granted, the card and the list of the nearest scroll and no longer open together, and a hydrant on the map is a 48 dp target (#129).
- [#157](https://github.com/CodeForFire/FwAssist/pull/157) - A running Stoppuhr is still running, and a stopped time still shown, after Android killed the app, and the screen stays on while the Richtungspfeil is open or the Stoppuhr runs (#129).
- [#158](https://github.com/CodeForFire/FwAssist/pull/158) - ESt LÖSCHEN asks WIRKLICH LÖSCHEN or BEHALTEN before the Einsatzstelle is gone, and ZURÜCKSETZEN in Sandsack, Schaummittel, Strahlenschutz, the Stoppuhr and the helper order offers RÜCKGÄNGIG (#129).
- [#159](https://github.com/CodeForFire/FwAssist/pull/159) - Field labels and section titles are set at 12 instead of 11, a field's error at 13 and the map's attribution at 11, and no text shrinks below 11 at SCHRIFTGRÖSSE KLEIN (#129).
- [#163](https://github.com/CodeForFire/FwAssist/pull/163) - On a tablet or a phone held sideways every page keeps to a 640 dp column in the middle instead of stretching across the screen; the Hydrantenkarte still uses all of it (#129).
- [#164](https://github.com/CodeForFire/FwAssist/pull/164) - The drawings in RTH-Landeplatz and Dekon-Platz grow with SCHRIFTGRÖSSE and Android's font size, and scroll sideways once they are wider than the page (#129).
- [#165](https://github.com/CodeForFire/FwAssist/pull/165) - With Android's "Animationen entfernen" switched on, buttons, fields, switches and scroll bars no longer fade or slide (#129).
- [#177](https://github.com/CodeForFire/FwAssist/pull/177) - The Stoppuhr shows the Zeitansagen of a Leistungsprüfung in seconds, as they are called out: `60 s – Zeitansage` instead of `01:00 – Zeitansage` (#174).

### Fixed

- [#151](https://github.com/CodeForFire/FwAssist/pull/151) - Field and button borders, placeholder text and the label of the red primary buttons now have enough contrast to be read in daylight (#129).
- [#161](https://github.com/CodeForFire/FwAssist/pull/161) - The overview stays where it was scrolled to when a helper, the Einstellungen or the Info page is closed (#152).
- [#162](https://github.com/CodeForFire/FwAssist/pull/162) - The soft keyboard no longer covers the field being typed into or the end of the page, and the app starts on its own dark background instead of a grey splash (#129).
- [#176](https://github.com/CodeForFire/FwAssist/pull/176) - The page fills the screen again when the app returns after Home was pressed with the soft keyboard open (#175).
- [#184](https://github.com/CodeForFire/FwAssist/pull/184) - The Stoppuhr's Vorgabe and own times can only be changed at 00:00, after STOPP and ZURÜCKSETZEN, and the page says so, so a stray tap can no longer change which marks ring during a run (#179).


## [0.3.0] - 2026-11-30

Three new helpers and a Hydrantenkarte that reads better at the Einsatzstelle. Kennzeichnungen reads Warntafeln, Gefahrzettel, GHS-Piktogramme, Rohrleitungen, Gasflaschen and UN-Nummern offline; Strahlenschutz and Sandsack give Richtwerte and show how they are calculated; the Stoppuhr knows the Zeitansagen and Höchstzeit of the Bavarian Leistungsprüfung. The Hydrantenkarte colours every water point by its source, marks the chosen one with a blue Hydrantenschild and has a compass. The Übersicht groups the helpers, helpers with several pages share tabs under the title bar, the text size can be chosen, and the about page carries every licence text. The Android package is now `de.codeforfire.fwassist`: an install of 0.3.0-alpha.2 or older is a different app and has to be uninstalled once.

### Added

- [#123](https://github.com/CodeForFire/FwAssist/pull/123) - The Übersicht groups the helpers into Brand, THL, Gefahrgut / CBRN and Allgemein, and each group folds and unfolds with one tap and stays that way after a restart (#84).
- [#124](https://github.com/CodeForFire/FwAssist/pull/124) - The Schaummittel-Rechner and the Strahlenschutz TKZ-Rechner show below their result how it is calculated, worked through with the values entered, and each step now goes on from the rounded figure on screen, so RAUM may ask for a litre more Wasser than before (#103).
- [#125](https://github.com/CodeForFire/FwAssist/pull/125) - Einstellungen lets you choose the text size, SCHRIFTGRÖSSE klein, mittel or groß, and every helper follows it (#104).
- [#126](https://github.com/CodeForFire/FwAssist/pull/126) - The Strahlenschutz TKZ Rechner shows Gefahrzettel 7B and 7C with the TKZ field marked, and says where on the Versandstück and in the Beförderungspapier to find it (#112).
- [#130](https://github.com/CodeForFire/FwAssist/pull/130) - Kennzeichnungen lists the A-Schild for Abfall, the LQ mark for begrenzte Mengen, the Warnkennzeichen für Begasung and the Kennzeichen für Batterien, moves the mark for umweltgefährdende Stoffe to the Gefahrzettel, and says that the Beförderungspapier may be electronic (#110).
- [#132](https://github.com/CodeForFire/FwAssist/pull/132) - The Buchstabieralphabet spells a typed minus, slash and brackets as Minus, Schrägstrich, Klammer auf and Klammer zu, and separates the code words with a middle dot and the typed words with a vertical bar, so no spelled sign can be mistaken for a separator (#101).
- [#135](https://github.com/CodeForFire/FwAssist/pull/135) - The Hydrantenkarte shows a compass whose red needle points north however the map is turned, and tapping it turns the map north up again (#107).
- [#137](https://github.com/CodeForFire/FwAssist/pull/137) - The Stoppuhr can hold a run to the Zeitansagen and Höchstzeit of the Bavarian Leistungsprüfung Brand or THL, or to own Zeitmarken, ringing at each mark and turning red with "ZEIT ÜBERSCHRITTEN" past the Höchstzeit (#99).
- [#139](https://github.com/CodeForFire/FwAssist/pull/139) - The about page has a LIZENZEN section that folds out FwAssist's MIT licence and the licence texts of every font, library and runtime the app ships, verbatim and offline (#42).
- [#54](https://github.com/CodeForFire/FwAssist/pull/54) - Über FwAssist links to the Datenschutzerklärung, as Google Play requires inside the app.
- [#75](https://github.com/CodeForFire/FwAssist/pull/75) - A new Kennzeichnungen helper shows orange Warntafeln, the ADR Gefahrzettel and the GHS-Piktogramme offline with picture, meaning and source, and reads the upper number of a Warntafel digit by digit, X included (#21).
- [#76](https://github.com/CodeForFire/FwAssist/pull/76) - A new Strahlenschutz helper gives Richtwerte for the dose rate from a package's TKZ, the dose rate at another distance and the Absperrgrenze, built on a NumberField that every calculator can now share (#22, #12).
- [#77](https://github.com/CodeForFire/FwAssist/pull/77) - The Kennzeichnungen helper now also shows the colour marking of Rohrleitungen by Durchflussstoff and the shoulder colours of Gasflaschen, each with its meaning and source (#21).
- [#82](https://github.com/CodeForFire/FwAssist/pull/82) - A new Sandsack helper gives Richtwerte for the sandbags, the sand and the working time a Sandsackdamm of a given length and height needs, from the THW Taschenkarte Deichverteidigung (#19).
- [#88](https://github.com/CodeForFire/FwAssist/pull/88) - The Sandsack helper now explains below its result how each Richtwert is calculated, with the values entered, including why it plans with wet sand at 2,0 t/m³ rather than dry sand at 1,2 to 1,6 t/m³ (#87).
- [#89](https://github.com/CodeForFire/FwAssist/pull/89) - Kennzeichnungen looks up a UN-Nummer from the Warntafel, or a Stoff by name, offline in the ADR 2025 Tabelle A, under its own UN-NUMMER group and in the shared search (#24).

### Changed

- [#127](https://github.com/CodeForFire/FwAssist/pull/127) - The Kennzeichnungen group button for the Gefahrzettel now says GEFAHRZETTEL instead of ZETTEL, the word a crew uses (#111).
- [#131](https://github.com/CodeForFire/FwAssist/pull/131) - A hydrant's card in the Hydrantenkarte no longer ends with its OpenStreetMap object id, which a crew had no use for (#106).
- [#133](https://github.com/CodeForFire/FwAssist/pull/133) - The Schaummittel Rechner opens on the room and names its two modes after the answer they give, BENÖTIGTES MATERIAL first and MAX. MÖGLICHES VOLUMEN second, instead of VORRAT and RAUM; a mode chosen before still opens (#102).
- [#134](https://github.com/CodeForFire/FwAssist/pull/134) - The Hydrantenkarte marks the chosen water point with a larger blue Hydrantenschild carrying its DIN 4066 letters, such as UH or SS, on a thick shaft that ends in a point on the water point, instead of a small red arrow that read like a second Einsatzstelle (#105).
- [#136](https://github.com/CodeForFire/FwAssist/pull/136) - The Kennzeichnungen search field now asks for a "Gefahrnummer oder Kennzeichnung" instead of the vague "Nummer oder Stichwort" (#108).
- [#138](https://github.com/CodeForFire/FwAssist/pull/138) - Helpers with several pages now show them as secondary tabs under the title bar, in the same place in every helper and all visible at once, instead of radio buttons at the bottom or inside the form (#100).
- [#53](https://github.com/CodeForFire/FwAssist/pull/53) - Release APKs are now signed with the fixed Google Play upload key, so each release installs over the previous one.
- [#78](https://github.com/CodeForFire/FwAssist/pull/78) - The Strahlenschutz helper's reference values are now recorded as checked: the Gefahrenbereich limits against FwDV 500 (2022), the TKZ rules against the current ADR.
- [#85](https://github.com/CodeForFire/FwAssist/pull/85) - The Android package is now `de.codeforfire.fwassist`, so it matches the app's name before the first Play release; an install of 0.3.0-alpha.2 or older is a different app that stays beside the new one and has to be uninstalled once, without its settings carrying over.
- [#90](https://github.com/CodeForFire/FwAssist/pull/90) - On the Hydrantenkarte every Löschwasser-Entnahmestelle is now coloured by where its water comes from, red for a hydrant on the Trinkwassernetz and blue for a source independent of it, and its flag says the DN or a Löschwasserbehälter's volume instead of an almost always unknown flow, close up also the Lage, the outlets by Storz size ("A, 2×B") and whether it stands on private ground, while its card adds the outlets, the access and when a mapper last checked it on site.

### Fixed

- [#79](https://github.com/CodeForFire/FwAssist/pull/79) - The Kennzeichnungen helper now follows ADR 2025, which no longer lists Gefahrnummer 78, and the current CLP Anhang V, which adds desensibilisierte explosive Stoffe to GHS02 and damage to the ozone layer to GHS07 (#21).
- [#97](https://github.com/CodeForFire/FwAssist/pull/97) - The build passes again with StyleCop.Analyzers 1.3.180, whose new rule SA1143 rejected how the Hydrantenkarte laid out a conditional.

### Security

- [#80](https://github.com/CodeForFire/FwAssist/pull/80) - The Hydrantenkarte's Einsatzstelle and the downloaded Kartenpakete no longer go into Android's cloud backup in the user's Google account.


## [0.2.1] - 2026-11-21

The Hydrantenkarte, sharpened after its first use: pinching zooms the map again, the chosen Hydrant carries a red arrow and stays on the map when zoomed out, and the Richtungspfeil announces the arrival with a tone, a vibration and AM HYDRANTEN in large letters. FwAssist now also asks for the vibration permission, which Android grants at install without a dialog.

### Added

- [#73](https://github.com/CodeForFire/FwAssist/pull/73) - At the hydrant the Richtungspfeil plays a short tone and vibrates once, as the phone's silent setting allows, and shows AM HYDRANTEN in large letters above a smaller arrow that still guides the last metres (#70).

### Changed

- [#72](https://github.com/CodeForFire/FwAssist/pull/72) - The Hydrantenkarte marks the chosen Hydrant with a red arrow and a thicker frame, and keeps it on the map when zoomed out too far to show the others (#69).

### Fixed

- [#71](https://github.com/CodeForFire/FwAssist/pull/71) - Pinching the Hydrantenkarte zooms in and out around the fingers instead of throwing the map far off the Kartenpaket (#68).


## [0.2.0] - 2026-11-20

The Hydrantenkarte: the Hydranten around the Einsatzstelle on an offline OpenStreetMap map, the nearest ones with their distance and B-Schläuche, a Richtungspfeil and a Mein Standort button, with the Kartenpakete downloaded under Einstellungen. FwAssist now asks for two permissions, Internet for the Kartenpakete and location for the arrow and the button. The helpers can also be sorted in Einstellungen.

### Added

- [#61](https://github.com/CodeForFire/FwAssist/pull/61) - FwAssist can now install Lagebuch's offline Kartenpakete and draw their OpenStreetMap map with its Hydranten and other Wasserentnahmestellen, the groundwork for the Hydrantenkarte (#60).
- [#62](https://github.com/CodeForFire/FwAssist/pull/62) - The new Hydrantenkarte shows the Hydranten on an offline OpenStreetMap map, lets the user pin the Einsatzstelle, and lists the nearest Hydranten with their straight-line distance and the B-Schläuche each takes, with the Kartenpakete it needs downloaded under Einstellungen (#60).
- [#63](https://github.com/CodeForFire/FwAssist/pull/63) - The Hydrantenkarte gains a Richtungspfeil that points from the phone's live position to the chosen hydrant, turned by the compass and with the distance still to go, asking for the location permission only when it is first opened (#60).
- [#65](https://github.com/CodeForFire/FwAssist/pull/65) - The Hydrantenkarte gains a Mein Standort button above the zoom buttons that centres the map on the phone's position once, marks it with a blue dot and switches the GPS off again (#60).
- [#66](https://github.com/CodeForFire/FwAssist/pull/66) - Einstellungen can sort the helpers by dragging each one by its grip to a new place, and the overview shows them in that order, kept across restarts (#39).

### Changed

- [#47](https://github.com/CodeForFire/FwAssist/pull/47) - The repository moved to CodeForFire/FwAssist and release downloads are now named `fwassist-<version>.apk`, while the Android package stays `de.codeforfire.helfer` so installed copies keep updating.

### Fixed

- [#46](https://github.com/CodeForFire/FwAssist/pull/46) - RTH-Landeplatz now shows TAG or NACHT with its timeframe at the top of the page, and both stay visible while scrolling (#44).
- [#64](https://github.com/CodeForFire/FwAssist/pull/64) - Google Play no longer hides FwAssist from devices without location hardware, such as Wi-Fi-only tablets, which the location permission had made it require.

## [0.1.0] - 2026-11-08

The first full release of FwAssist: one Android app with a Stoppuhr, a Buchstabieralphabet, a Schaummittel-Rechner, and references for the RTH-Landeplatz and the Dekon-Platz.

### Added

- [#1](https://github.com/CodeForFire/helfer/pull/1) - An Android app hosting small fire-brigade helpers behind one overview, each with its own optional launcher icon, starting with a Stoppuhr.
- [#27](https://github.com/CodeForFire/helfer/pull/27) - An RTH-Landeplatz helper shows the requirements and steps for preparing a Rettungshubschrauber landing site, separately by day and by night, with drawings of our own (#26).
- [#32](https://github.com/CodeForFire/helfer/pull/32) - A Dekon-Platz helper shows the measures for Dekon-Stufe I, the build order and two layouts for Stufe II, and the facts and passage order for Stufe III, with drawings of our own (#25).
- [#40](https://github.com/CodeForFire/helfer/pull/40) - The Schaummittel-Rechner offers a preset button for a Zumischrate of 0,1 %.
- [#41](https://github.com/CodeForFire/helfer/pull/41) - An INFO button on the home screen opens a new page with the version, the project link, the licence and the copyright.
- [#8](https://github.com/CodeForFire/helfer/pull/8) - A Funkalphabet helper spells typed words for radio traffic with either the old spelling table or DIN 5009:2022.
- [#9](https://github.com/CodeForFire/helfer/pull/9) - A Schaummittel helper works out how much foam the supplies make and how much Wasser and Schaummittel a room needs, and inputs now survive the app being killed through a new helper settings store.

### Changed

- [#33](https://github.com/CodeForFire/helfer/pull/33) - The app is now called FwAssist and has a new launcher icon (#31).
- [#36](https://github.com/CodeForFire/helfer/pull/36) - The Schaummittel-Rechner shows its preset buttons beside the Zumischrate and Verschäumungszahl fields, so a whole calculation fits on one page without scrolling (#35).
- [#38](https://github.com/CodeForFire/helfer/pull/38) - The Funkalphabet is now called Buchstabieralphabet, offers the NATO alphabet, labels the old table BOS and shows the spelled result as one compact line (#37).

### Fixed

- [#11](https://github.com/CodeForFire/helfer/pull/11) - The Funkalphabet keeps the chosen spelling table when Android kills the app in the background (#10).


[Unreleased]: https://github.com/CodeForFire/FwAssist/compare/v0.8.0...HEAD
[0.8.0]: https://github.com/CodeForFire/FwAssist/compare/v0.6.0...v0.8.0
[0.6.0]: https://github.com/CodeForFire/FwAssist/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/CodeForFire/FwAssist/compare/v0.4.1...v0.5.0
[0.4.1]: https://github.com/CodeForFire/FwAssist/compare/v0.4.0...v0.4.1
[0.4.0]: https://github.com/CodeForFire/FwAssist/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/CodeForFire/FwAssist/compare/v0.2.1...v0.3.0
[0.2.1]: https://github.com/CodeForFire/FwAssist/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/CodeForFire/FwAssist/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/CodeForFire/helfer/releases/tag/v0.1.0
