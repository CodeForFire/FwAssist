# Agent instructions

## Language

Issues, pull requests and commit messages are written in **English** — title and
body. This is the collaboration surface, and keeping it English is what lets
someone who does not speak German read the backlog and work here.

German terms of art stay German: Stoppuhr, Atemschutz, Einsatz, Übung, Trupp,
Funkrufname. They are what the app says on screen and what a Kommandant says out
loud, so translating them makes the text describe a product that does not exist.
`Stoppuhr: ZURÜCKSETZEN while running loses the time` is exactly right. Quoted UI strings, wording proposed for a
screen, and log output are reproduced verbatim — never translated.

A pull request title becomes the squash-merge commit subject, so this is one
rule in both places; see [Git commits](#git-commits).

What is English is the workbench, not the product:

| English | German |
|---|---|
| issues, pull requests, commit messages | the UI and every string in it |
| `CHANGELOG.md`, the code and its comments | the German half of `README.md` |
| `CONTRIBUTING.md`, `AGENTS.md`, `SECURITY.md` | the GitHub release body |
| the bug report and feature request forms | the issue chooser, `docs/play/listing-de-DE.md` |

**Discussions are deliberately exempt — German and English are both fine there.**
A Kommandant arriving from the README or the issue chooser is routed to
Discussions in German, which is what
[`.github/ISSUE_TEMPLATE/config.yml`](.github/ISSUE_TEMPLATE/config.yml) is for.
Feedback from an Übung is worth more than the language it arrives in. Turning a
German discussion into an English issue is a maintainer's job, not a hurdle put
in front of the person who found the bug.

## Pull requests

Every PR that touches the UI includes a before/after screenshot pair,
rendered at phone size with the headless harness in
`tests/FwAssist.Acceptance.Tests`; if `gh --attach` refuses the upload, drag
the PNGs into the description in the web UI. The README's screenshots come from
`DemoFlowRenderTests`: regenerate them with `make screenshots` whenever a view
they show changes, and the Play listing's with `make play-screenshots`. **Before
rendering or attaching screenshots, read
[docs/agents/pull-request-screenshots.md](docs/agents/pull-request-screenshots.md)**:
it has the harness settings, the `gh --attach` commands and the link wrapping
that keeps images from 404ing.

## Helpers

The app is one Play listing with one helper per job. Each helper is its own
module, so it can be split into a standalone app later by packaging alone, and
each can have its own launcher icon on the phone's home screen.

**Adding a helper** touches a fixed list of places, from the module and its
views to the launcher alias, the tests and the listings. Its `Id` is lower-case
ASCII and permanent: it names the launcher alias, and renaming it removes the
icon from every home screen it was placed on. The applicationId,
`de.codeforfire.fwassist`, is permanent too. **Before adding a helper, read
[docs/agents/adding-a-helper.md](docs/agents/adding-a-helper.md).**

`HelperRegistrationTests` fails when the module list, the views and the
manifest disagree. `AutomationPropertiesTests` walks every helper's page.

- **A Rechner shows its working.** Every helper that computes a result has a
  `SO WIRD GERECHNET` section below it, from the first pull request on (#103).
- **A reference page** is a list of `ReferenzAbschnitt`s, shown with
  `ctl:Referenzabschnitte` (#244).
- **A text that adds an abbreviation** adds its entry to the helper's
  `<Name>Abkuerzungen` class (#280).

**Before changing a Rechner, a reference page or a text with an abbreviation,
read the same file.**

A helper's view model is created once per process and kept while the user
visits other helpers, so a running timer keeps running. A helper whose state
must survive the process being killed persists it itself, through
`HelperServices.Settings` (`IHelperSettings`). Einsatz data, such as the
Hydrantenkarte's vehicle position or what is measured into a Rechner, goes through
`HelperServices.DeviceOnlySettings` instead: Android's backup copies `Settings`
into the user's Google account, and `BackupRulesTests` holds the line that it
never copies the device-only file. A Rechner names its measured fields in
`DeviceOnlyKeys` (#237). The crew's own equipment, such as a Nennzugkraft,
stays in `Settings` (#226).

## Mobile

There is no desktop build. Every screen is designed for a phone in portrait
first and checked on a tablet second (`make emulator-tablet`).

- **Offline.** A helper works without a network unless that is its purpose,
  and then it says so on screen.
- **Back.** The arrow in the title bar goes to the overview. The system Back
  gesture returns to the overview from a helper opened there, and leaves the
  app from a helper opened by its own icon (`ShellViewModel.HandleSystemBack`).
  Before either, it closes the list of abbreviations (#280), then what the helper has open on its page, one thing at a time
  (`IHelperPage.TryGoBack`): on the Hydrantenkarte the Richtungspfeil, then the
  map's sources, then a hydrant's card (#261).
  From Einstellungen opened by a helper at the KARTENPAKETE (`HelperServices.OpenMapPacks`), it
  returns to that helper (#215).
  The app's own icon always lands on the overview.
- **Process death.** Android kills a background app without warning. State the
  user would miss is persisted, never only held in a view model.
- **Screen on.** What has to be seen without a touch, such as the Richtungspfeil
  or a running Stoppuhr, holds the screen through `HelperServices.Awake`
  (`IScreenAwake`) and lets it go the moment that ends. Nothing holds it for
  good: a Stoppuhr left running lets go after half an hour (#129).
- **Time** comes from the clock, never from counting ticks: a phone that sleeps
  through a minute must show the right time when it wakes (`StopwatchState`).
- **Check it on a device.** The headless tests cannot see Activity lifecycle
  problems. Before a release, run `make apk ABI=android-x64`, install it on the
  phone emulator and go through Back, relaunch and the launcher icons by hand.
- **Platform APIs stay in the head.** Anything Android-specific goes behind a
  service interface in `AppLogic`, implemented in `App.Android` and by a test
  double, the way `ILauncherIcons` is. Views never call Android.

## UI

**Before touching any `.axaml`, theme or view code, or designing a screen, read
[docs/agents/ui.md](docs/agents/ui.md).** It holds the layout, theme, Material 3
and accessibility rules, and the traps that have shipped before. These apply
outside a view too:

- UI text is German and inline, short and imperative, with button labels in
  upper case. There are no `.resx` files.
- Nothing depends on hover, a right click, a keyboard shortcut or a long press.
- Never carry meaning by colour alone.
- A result, an error or a status is announced by the view model through
  `HelperServices.ScreenReader`. Never read out what changes every second.
- No state and no decisions live in `.axaml.cs`; they belong in the view model.
- No Material theme package (`Material.Avalonia`): a change to that is its own
  decision, in its own pull request.

## Git commits

All commits must be:
- Semantic / Conventional Commits: subject starts with `feat:`, `fix:`,
  `docs:`, `style:`, `refactor:`, `perf:`, `test:`, `build:`, `ci:`, `chore:`
  (optionally scoped, e.g. `fix(backgroundjob):`)
- DCO signed-off: always pass `-s` to `git commit`
- Cryptographically signed, SSH or GPG: always pass `-S`, or set
  `commit.gpgsign = true`
- Written in English, subject and body — a squash-merge makes the pull request
  title the commit subject, so it is one rule; see [Language](#language)

The last two are project requirements, not local conventions — `main`'s branch
protection rejects a pull request carrying an unsigned commit, and the DCO
check fails one missing a `Signed-off-by` trailer. Neither can be merged past.
[`CONTRIBUTING.md`](CONTRIBUTING.md#signing-your-commits) has the setup and the
recovery recipe for a branch already pushed.

Signing in the sandbox: SSH signing (`gpg.format = ssh`) needs the SSH key,
which the command sandbox blocks — inside the sandbox `git commit` silently
produces an unsigned commit despite `commit.gpgsign = true`, and you find out
only when the merge is blocked. Run signing commits with the sandbox disabled
and verify before pushing with:

```bash
git cat-file commit HEAD | grep gpgsig
```

That check covers SSH signatures too: git stores them in the same `gpgsig`
header, so the absence of that header means the commit is unsigned whichever
format you use.

## Git push

NEVER push directly to `master` or `main`. Always use a feature branch and
open a PR. Absolute rule, no exceptions.

## GitHub Actions workflows

Third-party actions are pinned to the full commit SHA of their latest release,
never a movable tag, and every workflow passes `zizmor`. **Before editing a
workflow or composite action, read
[docs/agents/github-actions.md](docs/agents/github-actions.md).**

## Avalonia docs MCP

`.mcp.json` configures Avalonia's free, hosted
[Build MCP](https://docs.avaloniaui.net/tools/ai-tools/build-mcp) as
`avalonia-docs`. Claude Code asks once to approve it, as it does for every
project-scoped server. Use it — `lookup_avalonia_api`,
`search_avalonia_docs`, `get_avalonia_expert_rules` — before writing XAML or
reaching for a control API: this app is on Avalonia 12, much of what a model
remembers is Avalonia 11, and a deprecated member only fails a full rebuild
(see [Static analysis](#static-analysis)).

Avalonia's DevTools and Parcel MCP servers are deliberately not configured:
they need a paid Avalonia Plus licence, which a contributor cannot be expected
to have. For looking at a rendered view, the headless harness under
[Pull requests](#pull-requests) does the job.

## Architecture

These sections hold the standards you would otherwise have to ask for with an
"act as a senior .NET architect / security engineer" prompt. They are the
defaults for every change. Where the codebase already solves a problem one way,
use that way. Consistency beats a locally cleverer idea.

Dependencies point one way, and nothing may invert them:

- `Core` references nothing. It is Lagebuch's `Domain`: values and rules any
  helper may share, such as `Formatting`.
- `AppLogic` holds the shell's view models and the service seams (`ITicker`,
  `ILauncherIcons`, `IHelperSettings`, `IHelperModule`) and has **no Avalonia
  reference**, which is what makes it testable without a UI.
- `Ui` holds the Avalonia `App`, the theme and the shell's views. It is a plain
  `net10.0` library so the headless tests can load it.
- A helper is two projects under `src/Helpers/<Name>/`: `FwAssist.Helpers.<Name>`
  (its rules and view models; references `Core` and `AppLogic` only) and
  `FwAssist.Helpers.<Name>.Ui` (its views; references the first and `Ui`).
  **A helper never references another helper.** What two helpers share moves
  down into `Core`, `AppLogic` or `Ui`.
- `Composition` is the one project that knows every helper.
- `App.Android` is a thin host.
- `App.Browser` is a thin host like `App.Android`: the same helpers as a web app,
  for iPhones, without the Dokumente. Browser APIs stay in it, behind the service
  interfaces in `AppLogic`.

A project reference that breaks this order needs a reason in the PR.

- **View models** live in `src/FwAssist.AppLogic/ViewModels/`, or in the
  helper's own project.
  - Write them as `sealed partial` classes over CommunityToolkit.Mvvm's
    `ObservableObject`, using `[ObservableProperty]` and `[RelayCommand]`.
  - They never touch `Dispatcher.UIThread`. Drive timers through `ITicker`. A
    helper that has to marshal from a background thread copies Lagebuch's
    `IUiDispatcher` seam into `AppLogic` rather than inventing another.
- **No DI container.** Wiring is by hand, through constructor injection, in
  `src/FwAssist.Composition/CompositionRoot.cs` and `MainActivity.cs`. A helper
  gets its platform services through `HelperServices`.
  
  An optional dependency is a nullable constructor parameter with a default,
  e.g. `uiDispatcher ?? new ImmediateUiDispatcher()`. Do not introduce
  `ServiceCollection`.
- **Time is injected** as a `TimeProvider`. Never read `DateTime.Now` or
  `DateTimeOffset.Now` directly; `MainActivity` passes `TimeProvider.System`.
- **Types:**
  - Non-view classes are `sealed`.
  - Domain values are `sealed record`s.
  - Persisted state comes back through a `Rehydrate` factory, not public
    setters.
- **Smallest change that fits.**
  - Extend the existing pattern before inventing an abstraction.
  - Add an interface only when there is a second implementation, and a test
    double counts as one.
  - No speculative generality, and no drive-by refactors in a feature PR.

## C# and .NET

**Before writing `.cs` code or changing a package, read
[docs/agents/csharp.md](docs/agents/csharp.md).** It covers nullability,
failures, async, culture, disposal and packages. The ones broken most easily:

- Never use `!` or `#nullable disable` to silence a warning.
- A failure surfaces as a German status or error on the view model; there is no
  logging. A `catch` that ends in neither that nor a rethrow is a bug.
- What the user reads is formatted as `de-DE`; what is persisted or sent uses
  `InvariantCulture`.
- Versions live in `Directory.Packages.props`, and a package change commits
  every `packages.lock.json` that `dotnet restore --force-evaluate` rewrites.

## Security

**Threat model.** Two inputs cross a trust boundary today, both downloaded on
request through the `INTERNET` permission; the list of Kartenpakete is also fetched when
the app is opened, but only once the user has chosen to keep the packs current (`MapPacksSection.KeepsCurrent`),
and no pack is ever downloaded without a tap (#284). The Hydrantenkarte's Kartenpakete, and
the road graph built with each (a download of its own), are checked by
`RegionPackLibrary` (https only, size caps, SHA-256, fixed file names, and a graph
only for the installed edition of its pack), and the graph is read by `RoadGraphFile`: read-only, every
value bound, edges and points capped. A pack's heights are read by `GeoTiffElevation`, which checks every offset and size against
the file and a cap before it reads. The Dokumente helper's Nextcloud share comes from any Wehr's own server
and is checked by `NextcloudShareLink`, `DavMultistatus`, `ShareLibrary` and `ShareShelf`:
https only, no redirects followed, caps on every listing, file, file and folder
count and the total, every href decoded and confined to the share (a listing
with a rejected entry fails the sync and keeps the old copy), local names hashed
from share, path, ETag and size, and only PDF, raster image and video files (`DocumentTypes`, no SVG)
downloaded or handed to a viewer. The copy lives in `documents/`, one folder per Wehr (at most five), which is excluded
from Android's backup, and the `FileProvider` that hands a file to the viewer
serves that folder alone. The Dokumente use .NET's `SocketsHttpHandler` (Android's handler refuses
PROPFIND): TLS is validated through Android's trust store, https is enforced by
`NextcloudShareLink`, not by the cleartext flag, and Android's system proxy is not used. The location permission feeds the Richtungspfeil while it is on
screen, and the Mein Standort button, STANDORT ÜBERNEHMEN and the opening of the map without a
vehicle position (only once the permission is granted) until they have one fix; the position is
personal data and is never sent. It is stored in two cases only: STANDORT ÜBERNEHMEN keeps the one fix as
the vehicle's position, in `DeviceOnlySettings`, until the user deletes or moves it. The Wasserförderung adds a second:
from AUFZEICHNUNG STARTEN to WASSERABGABE SETZEN it keeps the way driven, and PLANEN keeps the points the user sets, both in
`DeviceOnlySettings` until the user deletes them, or outside the app once GPX SPEICHERN saves a copy; it records only while the helper is open and the app in the foreground, and there is no
background location permission. The Richtungspfeil's way to the hydrant is computed on
the phone from the pack's road graph, so the position does not leave it for that either. The
Wasserförderung's GPX SPEICHERN is the one way Einsatz data leaves the app (#314): on the user's tap only, after the page has said what the
file holds, `IFileSaver` writes the route to the one place picked in Android's save dialog (`ACTION_CREATE_DOCUMENT`), which needs no permission and
gives the app no other file. That place may belong to a cloud app, and the copy stays when the route is deleted. The camera feeds only the Dokumente helper's QR scanner
(`ScanActivity`, not exported) while it is open: its frames stay in memory and are never written,
logged or sent, and the decoded text is hostile input, capped at 2048 characters by
`QrFrameDecoder` and parsed by `NextcloudShareLink` exactly like a typed link. Beyond that the app
reads no file and receives no intent except its own launcher icons, the scanner's result and the place picked in the save dialog. The
one intent a helper sends besides the viewer's and the save dialog's is `ACTION_DIAL`, from the ZMZ and from TUIS: a fixed
number from `Zmzinhalte` or `Tuisinhalte`, built by `TelUri` (digits, spaces and a leading `+` only,
so no USSD code), through `IPhoneDialer`; the user still presses call, so it needs no permission. A helper that imports a file, shares data or
talks to the network brings the rules below with it. Treat any such input as
hostile. Data a helper records about people at an Einsatz is personal data, so
confidentiality is a requirement, not a nice-to-have.

- **The web app** is served from `codeforfire.github.io`, an origin it shares with
  every other CodeForFire page. Any script on that origin can read its
  `localStorage` and OPFS, including the vehicle's position. So it touches only its
  own keys, caches and service worker, loads no third-party script, and its
  Content-Security-Policy allows its own origin only. The service worker stores a
  build only when every file matches its SHA-256.
- **Permissions.** Every `<uses-permission>` in the manifest needs a reason in
  the PR and a line in the Play listing's data-safety answers. What the listing
  says about the four permissions, Internet, Standort, Kamera and Vibrieren, is a
  promise. A library that brings a permission of its own is refused or replaced,
  as CameraX's `Camera.View` was for `ACCESS_NETWORK_STATE`; compare
  `aapt2 dump permissions` of the APK with `main`'s.
- **SQL.**
  - Values are always bound as `$name` parameters.
  - An identifier may be interpolated only from a compile-time schema
    constant, and the site carries a `CA2100` justification that says so.
  - Nothing that came from input ever reaches the SQL text.
- **Paths.** Beyond the `Path.Join` and sanitiser rules under
  [Static analysis](#static-analysis), a path built from outside input must be
  resolved with `Path.GetFullPath` and checked to start with the root plus a
  separator. `AttachmentTempPaths` shows the pattern.
- **Size.** Every input that crosses the trust boundary has a cap, enforced on
  both ends; Lagebuch checks an attachment against `IncidentFile.MaxSizeBytes`
  in both the view model and the host.
- **Deserialization.**
  - Use System.Text.Json only, with one shared `JsonSerializerOptions` per
    format.
  - Polymorphism goes through a closed `[JsonDerivedType]` allowlist, as on
    Lagebuch's `SyncCommand`.
  - Never use `BinaryFormatter`, Newtonsoft `TypeNameHandling`, or
    `Type.GetType` on input.
- **Network.** Only the two downloads above. A helper that adds more uses TLS only, never accepts
  any certificate (not even in a debug build), and takes anything secret from
  `RandomNumberGenerator`, never `Random`. Lagebuch's sync is the reference.
- **Launching things.**
  - A URL is validated before it is opened, and only its schemes are
    allowlisted (copy Lagebuch's `HttpUrlValidator` when the first link
    arrives).
  - A process started with `UseShellExecute = false` quotes its argument.
  - Nothing from input is ever concatenated into a command line.
- **No hand-rolled crypto.** Use BCL primitives only. Compare secret material
  with `CryptographicOperations.FixedTimeEquals`.
- **Personal data stays out of diagnostics.**
  - No names, phone numbers or Einsatz content in trace output.
  - Test fixtures and screenshots use fictional data.
  - Real Einsatz data is never committed.

## Tests

- **Tooling:**
  - xUnit with plain `Assert`, and handwritten test doubles. There is no
    mocking library and no FluentAssertions; do not add either.
  - Headless UI tests use `[AvaloniaFact]` in `FwAssist.Acceptance.Tests`.
- **The web app:** `tests/web-offline` taps the canvas by position. A change to the
  home screen's order, a tile's text or the settings tabs updates `lib/layout.js`
  in the same pull request.
- **Naming:** a test's name is a sentence in snake_case stating the behaviour,
  e.g. `Join_prompt_focuses_the_host_field_not_the_name_field`.
- **Bug fixes:** write the failing test first.
  - A security fix gets a test that replays the attack and shows it fail: the
    traversal name, the oversized body, the wrong PIN.
- **Time and waiting:** control time with `FakeTimeProvider` or a fixed
  `IClock`. A real `Task.Delay` or sleep in a test is a flake waiting to
  happen.

## Before you call it done

Before saying a task is finished, and again before opening a pull request,
review your whole diff through each of the following lenses. This review is the
standing replacement for the persona prompts.

**Architect**
- Does every project reference still point the way
  [Architecture](#architecture) says?
- Did I reuse the existing pattern, or invent a parallel one?
- Is every new type, interface and parameter needed by this change, not by an
  imagined future one?
- Is the diff as small as the change allows?

**Security**
- Does new input cross a trust boundary? If so, is it validated, size-capped,
  parameterized and path-contained?
- Can a failure surface to the user without leaking personal data or crashing
  the app mid-Einsatz?
- Did I add a permission, or weaken a sanitiser, even temporarily?

**UI** (when any `.axaml` changed)
- Does the view declare `x:DataType`, and do text-less controls carry
  automation names?
- Is the wording German, short, and readable with gloves on in daylight?
- Does it work at 412 dp wide, and on a tablet?
- Does it follow Material 3, or is the deviation one listed under
  [Material Design](docs/agents/ui.md#material-design) or named in the PR?
- Is there a before/after screenshot pair ready for the PR?

**Evidence**
- Run a clean build with `make clean ci`. An incremental build hides XAML
  deprecations. `make ci` covers everything but the Android head; build that
  with `make apk` when the head, the manifest or a resource changed.
- Run `make codeql` when the diff touches `.cs` code. A green `make clean ci`
  says nothing about CodeQL; see [Static analysis](#static-analysis).
- When a test fails, search the log for `Test Run Failed`. The tail of the log
  says `0 Error(s)` even when a test assembly failed.
- "Done" means you saw the output, not that you expect it to pass.

## Static analysis

The build (.NET analyzers, StyleCop, warnings as errors) and CodeQL both police
this code. Write code that trips neither:

- Join paths with `Path.Join`, never `Path.Combine`. A name that crosses the
  trust boundary still goes through a sanitiser first.
- Give every `catch (Exception)` a per-member `[SuppressMessage]` for `CA1031`
  whose justification says where the failure surfaces.
- Never dispose a local by hand; put it in `using`, even when it only exists on
  some paths.
- Leave no dead locals. Use `_` for a value you do not need.
- Never compare `double` or `float` with `==`, `!=` or an exact `Assert.Equal`.
  Find a control in a test by `x:Name`, not by a layout value.
- Never type-test a value against a type it already is.
- Never call an API the toolchain marks obsolete, and never widen `NoWarn`. A
  XAML deprecation only surfaces on a **full** rebuild.

**Before suppressing a warning, or when one of these rules is in the way, read
[docs/agents/static-analysis.md](docs/agents/static-analysis.md)**: it has the
reasons, the examples and the exceptions.

**Before pushing `.cs` code, run `make codeql` and read the table in
[docs/agents/codeql-alerts.md](docs/agents/codeql-alerts.md)**: it shows the
shapes that keep tripping CodeQL and what to write instead.

A new CodeQL alert is never left open and never dismissed without a written
reason, and a `code_scanning` ruleset rule blocks a pull request that
introduces one. Fix it in code by default. **Before excluding a query or
dismissing an alert, read
[docs/agents/codeql-alerts.md](docs/agents/codeql-alerts.md)**: it says when
each is allowed, and why `paths` cannot scope the CodeQL config here.

## Repository hygiene

Never commit `docs/superpowers/` — local tooling artifacts only. If tracked,
remove them and add to `.gitignore`.

## Changelog entries

Any PR touching `src/` adds **exactly one** English, one-sentence entry as
`changelog.d/+<slug>.<type>.md` (the leading `+` is required); CI's
`towncrier check` enforces that one exists. The file is plain prose with no
leading `- `. Never write a pull request link into it, and never edit
`CHANGELOG.md` directly. **Before writing the entry, read
[docs/agents/changelog-entries.md](docs/agents/changelog-entries.md).**

## Brand files

The files listed in `brand.json` are copies from
[CodeForFire/brand](https://github.com/CodeForFire/brand), pinned to one release: the palettes,
the type ramp, the fonts, the launcher icon's layers, the Play icon and the pictures in Über FwAssist.
**Never edit a copy here**: the `brand files` job in CI fails on it. Change the look in the brand
repository, so that every CodeForFire app gets it.

To update, change `version` and `commit` in `brand.json` together, run
`python3 scripts/brand-sync.py` and open a pull request with before/after screenshots.
`Theme/Tokens.axaml` holds what only FwAssist needs.

Two things follow the brand by hand, and a test fails when they no longer match it: the round
launcher icon below API 26 (`LauncherIconTests`) and the colours in `values/colors.xml`
(`LauncherIconTests`, `LightThemeTests`). No check notices an outdated Play banner, so run
`make feature-graphic` after an update.

## Lagebuch

This repository started as a copy of [Lagebuch](https://github.com/CodeForFire/lagebuch)'s
stack, theme, workflows and rules, and is allowed to drift from it. A change to
`Theme/Styles.axaml` or to a rule in this file or `docs/agents/` is worth proposing in both
repositories, so the two apps keep reading as one family. A reference written `lagebuch #123` points at that repository.
