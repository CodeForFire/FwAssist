# FwAssist.App.Browser

A second head beside `FwAssist.App.Android`: the same helpers, compiled to WebAssembly with
Avalonia Browser and served as a static site. It is FwAssist for the iPhone, installed from Safari's
share sheet, without the Dokumente. How a crew installs it is in the [README](../../README.md#fwassist-auf-dem-iphone).

It is in `FwAssist.sln`, not in `FwAssist.Host.slnf`, because it needs the `wasm-tools` workload.

## What is in it

| File | Job |
|---|---|
| `Program.cs` | Wires `HelperServices` by hand, as `MainActivity` does. |
| `Browser*.cs`, `wwwroot/services.js` | Position, compass, signal, alarm, screen wake lock, dialler, links and screen reader over browser APIs. |
| `LocalStorageSettings.cs` | `IHelperSettings` over `localStorage`, all values under one key so a write of several is all or nothing. |
| `wwwroot/sw.js` | Fetches every file of the build at install and answers the app from that cache alone. A new build takes over only once it is stored whole. |
| `wwwroot/main.js` | Copies the site's private storage (OPFS) into .NET's in-memory `/data` before the app starts and copies changes back while it runs, both in parts of 4 MB; shows STATUS with what the browser granted. |
| `wwwroot/opfs-worker.js` | The writes to OPFS, through sync access handles. |

## Build

```bash
dotnet workload install wasm-tools
pip install --require-hashes -r .github/requirements-web.txt
SITE_URL=https://<owner>.github.io/<repo>/ scripts/web/build.sh   # writes out/web/site
PACK= scripts/web/build.sh                                        # the same without Kartenpakete
```

The result is a static site: any https host serves it, and an iPhone installs a web app only from
https. The release workflow attaches it without Kartenpakete, and CodeForFire/fwassist-app
publishes it with them ([docs/releasing.md](../../docs/releasing.md#the-web-app)).

The Kartenpakete come from the site itself (`packs/`), not from GitHub Releases, which send no CORS
header. `scripts/web/make_web_pack.py` rebuilds each published zip with the heights on a 20 m grid
instead of 5 m and the address index emptied, which FwAssist never reads: the Landkreis
Aichach-Friedberg shrinks from 114 MB to 25 MB. At 12,191 points of that Landkreis the app reads
heights that differ from the original by 0.06 m in the median, 0.5 m at most at 95 % of them, and
3.6 m at worst, on steep ground. The road graph goes without what the app never reads
(`small_roads.py`): München's shrinks from 123 MB to 80 MB unpacked.

Everything under `/data` is in the page's memory, and an iPhone ends a page that takes too much. An
iPhone 8 did so while loading München's road graph. So a file gets its full size before it is filled
(`RegionPackLibrary`), no file is copied as a whole, and the browser computes the SHA-256 of what was
downloaded: .NET's own in a browser first collects all of it in memory. In Chromium the most memory
the page took while loading that graph fell from 1.26 GB to 0.56 GB. At 0.73 GB, before the last of
these, the iPhone 8 still ended the page; now it loads the graph.

## Offline rules

- `sw.js` stores a build only whole: every file is checked against the SHA-256 in `precache.json`
  before it is kept, and a build that fails stays out while the old one goes on serving.
- A new build is looked for at every start and by AUF NEUE VERSION PRÜFEN in STATUS. Once it is stored
  whole the app offers NEU STARTEN, for 15 seconds on a bar and in STATUS until it is used. It never
  restarts by itself, and not while a Kartenpaket is loading or not yet stored.
- `main.js` keeps two lists of the stored files and writes them in turn, with each file's size and
  SHA-256. A file that fails its check at the start is dropped and named under STATUS; with both
  lists unreadable the files on the device are kept as they are, since only a network brings them back.
- STATUS (Einstellungen → STATUS, and a button of the page itself if the app fails to start) says in
  plain German whether the phone is ready without a network and what to do if not;
  `globalThis.fwassistStatus()` gives the same as data.

`tests/web-offline` holds these rules to account; run it with `make web-offline-test`.

## Limits

- **VoiceOver** cannot operate the app: Avalonia draws into one canvas, so there is no button for it to
  find. Tried on an iPhone: on the overview it says only „Textfeld“, Avalonia's hidden input element,
  and there is no way on. What a view model announces through `IScreenReader` is handed to it as
  text; whether that is read out was not reached. Avalonia has no screen reader support in the
  browser yet (AvaloniaUI/Avalonia#15453).
- **Tone.** Safari plays none while the iPhone is locked or the app is in the background. The
  Stoppuhr's signal follows the silent switch, as on Android. The Wasserförderung's alarm asks
  Safari to sound on a silent phone (`navigator.audioSession`); not checked on an iPhone yet.
- **GPX SPEICHERN** is missing: the head has no `IFileSaver` yet, so the Wasserförderung hides it.
- **Vibration** does not exist in Safari.
- **The screen** stays on in an installed web app from iOS 18.4 on.

## Checked so far

In headless Chromium, by `tests/web-offline`. On one iPhone 15 Pro, by hand, installed to the home
screen: a start in flight mode, also after a restart of the iPhone, the map and its zoom, the number
keyboard, the position, the Richtungspfeil with the compass, STATUS saying „EINSATZBEREIT“ and the
Stoppuhr's tone. On one iPhone 8 with iOS 16.7: the position, the Richtungspfeil with the compass and
the road graph of München. Not checked on an iPhone yet: the Wasserförderung's alarm, and whether iOS
keeps the stored data when the web app is not opened for weeks.
