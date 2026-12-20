---
name: add-helper
description: Use when adding a new helper (a new module under src/Helpers/<Name>/) - lists every place a helper must be registered, from CompositionRoot to the launcher alias, tests and listings.
---

# Adding a helper

Moved from `AGENTS.md`, which keeps the one-line rule.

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
