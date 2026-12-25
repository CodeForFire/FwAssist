# Adding a helper

[AGENTS.md › Helpers](../../AGENTS.md#helpers) holds the rule:
each helper is its own module with a permanent `Id`. This file lists every
place a new helper is registered, and then what its pages follow:
[a Rechner](#a-rechner), [a reference page](#a-reference-page) and
[abbreviations](#abbreviations).

**Adding a helper** touches exactly these places:

1. `src/Helpers/<Name>/FwAssist.Helpers.<Name>/`: the rules and view models,
   plus a `sealed class <Name>Module : IHelperModule`. Its `Id` is lower-case
   ASCII and permanent. It names the launcher alias, and renaming it removes
   the icon from every home screen it was placed on.
2. `src/Helpers/<Name>/FwAssist.Helpers.<Name>.Ui/`: the views, and a
   `<Name>Views.Register(ViewRegistry)`.
3. `CompositionRoot.Modules` and `CompositionRoot.RegisterViews`, and the
   project reference in `FwAssist.Composition.csproj`.
4. An `<activity-alias>` named `de.codeforfire.fwassist.launcher.<id>` in
   `src/FwAssist.App.Android/AndroidManifest.xml`, with its icon as
   `Resources/drawable/ic_helper_<id>.xml`, `ic_helper_<id>_foreground.xml` and
   `drawable-anydpi-v26/ic_helper_<id>.xml` (copy the Stoppuhr's three files).
   The `fwassist` in that name is the applicationId, `de.codeforfire.fwassist`,
   and it is permanent: changing it would turn every installed copy into a
   separate app that never receives an update.
5. `tests/FwAssist.Helpers.<Name>.Tests/` with a `stryker-config.json`, and the
   project in `MUTATE_PROJECTS` (Makefile) and in both lists in
   `.github/workflows/mutation.yml`.
6. The helper's page in `DemoFlowRenderTests`, and its line in the README and
   in `docs/play/listing-de-DE.md`.

## A Rechner

**A Rechner shows its working.** Every helper that computes a result has a
`SO WIRD GERECHNET` section below it, from the first pull request on: the rule
before anything is typed, the user's own numbers worked through once they are.
A Kommandant has to be able to explain the number to the Einsatzleitung. The
lines come from a `<Name>Rechenweg` class in the helper's logic project, built
from the same constants and step methods that compute the result. Each step
starts from the rounded figure the screen shows, so every line can be
recomputed by hand. A test asserts that every result appears in the
explanation. `SandsackRechenweg` and `SchaumRechenweg` are the pattern (#103).

A Rechner names its measured fields in
`DeviceOnlyKeys`, and its module passes them on as `IHelperModule.DeviceOnlyKeys`.
`CompositionRoot.CreateShell` moves them out of `Settings` with
`HelperSettingsMigration` at every start, before any page opens, not when the
Rechner is opened (#237).

## A reference page

**A reference page** is a list of `ReferenzAbschnitt`s (`FwAssist.AppLogic.Referenz`): a
heading, keyed lines, notes and the source, with a drawing named by key where the helper has one.
A view shows them with `ctl:Referenzabschnitte` and keeps its drawings among its own resources;
it does not copy the records or the section template (#244).

## Abbreviations

**Abbreviations** a page shows are explained behind the book button in the title bar. The
helper's view model implements `IMitAbkuerzungen` (`FwAssist.AppLogic.Referenz`) with the list from
its `<Name>Abkuerzungen` class, each entry naming the tabs it is on, and the shell shows the button
and the list. A text that adds an abbreviation adds its entry; `AbkuerzungenTests` fails when an
entry names the wrong tabs (#280). Where the line has room, the first use on a tab gives the word
with the abbreviation in brackets, `Massenanfall von Verletzten (MANV)`. A word
too long for a line at a large text size gets a soft hyphen, `\u00AD`, between its parts. Avalonia
breaks there but draws no hyphen, so choose a wording that needs none where there is one (#290).
