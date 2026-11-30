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


[Unreleased]: https://github.com/CodeForFire/FwAssist/compare/v0.3.0...HEAD
[0.3.0]: https://github.com/CodeForFire/FwAssist/compare/v0.2.1...v0.3.0
[0.2.1]: https://github.com/CodeForFire/FwAssist/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/CodeForFire/FwAssist/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/CodeForFire/helfer/releases/tag/v0.1.0
