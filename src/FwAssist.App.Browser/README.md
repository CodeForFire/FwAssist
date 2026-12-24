# FwAssist.App.Browser

A second head beside `FwAssist.App.Android`: the same helpers, compiled to WebAssembly with
Avalonia Browser and served as a static site. It exists to answer one question before anything is
built properly: do the app, its storage and a start without a network hold in Safari on an iPhone,
installed from the share sheet as a web app?

It is a spike. The project is in neither `FwAssist.sln` nor `FwAssist.Host.slnf`, has the
analyzers off and no lock file, and carries no tests.

## What is in it

| File | Job |
|---|---|
| `Program.cs` | Wires `HelperServices` by hand, as `MainActivity` does. Everything but the documents is there. |
| `Browser*.cs`, `wwwroot/services.js` | Position, compass, signal, screen wake lock, dialler, links, screen reader and QR scanner over browser APIs. |
| `LocalStorageSettings.cs` | `IHelperSettings` over `localStorage`, all values under one key so a write of several is all or nothing. |
| `wwwroot/sw.js` | Fetches every file of the build at install and answers the app from that cache alone. A new build takes over only once it is stored whole. |
| `wwwroot/main.js` | Copies the site's private storage (OPFS) into .NET's in-memory `/data` before the app starts and copies changes back while it runs; shows the TEST panel with what the browser granted. |
| `wwwroot/opfs-worker.js` | The writes to OPFS, through sync access handles, which every Safari with OPFS has. |

The Kartenpaket comes from the site itself (`packs/`), not from GitHub Releases: those send no CORS
header. `scripts/web-spike/make_web_pack.py` rebuilds the published zip without the terrain model
and the address index, which FwAssist never unpacks, from 114 MB to 22 MB.

## Build and publish

```bash
dotnet workload install wasm-tools
SITE_URL=https://<owner>.github.io/<repo>/ scripts/web-spike/build.sh   # writes out/web-spike/site
```

The result is a static site: any https host serves it, and an iPhone installs a web app only
from https. No workflow builds or publishes it yet. Where the site and its Kartenpakete are to live
is open, and the packs need a host that sends a CORS header or the site's own origin.

## Offline rules

- `sw.js` stores a build only whole: every file is checked against the SHA-256 in `precache.json`
  before it is kept, and a build that fails stays out while the old one goes on serving.
- `main.js` keeps two lists of the stored files and writes them in turn, with each file's size and
  SHA-256. A file that fails its check at the start is dropped and named under STATUS; with both
  lists unreadable the files on the device are kept as they are, since only a network brings them back.
- A Wehr's documents stay in the site's private storage (OPFS). Their copies under `/data` are
  cut to empty files once stored, and `BrowserDocumentViewer` reads the stored copy. A sync is
  still held in memory until it is whole, hence the tighter caps in `Program.cs`.
- STATUS (`#diag-open`) says in plain German whether the phone is ready without a network and
  what to do if not; `globalThis.fwassistStatus()` gives the same as data.

`tests/web-offline` holds these rules to account; run it with `make web-offline-test`.

## Checked so far

In headless Chromium, by `tests/web-offline`: a cold start in flight mode through all 17 helpers,
the map and road graph from the device, an update cut off or tampered with, damaged lists and
files, evicted data and a start on a crawling network. On an iPhone 15 Pro (Safari, installed
to the home screen, by hand, one phone): a start in flight mode, also after the iPhone was
restarted (0.8 s, measured once), the map and its zoom, the number keyboard, the position, the
Richtungspfeil with the compass, and STATUS saying „EINSATZBEREIT“. Not checked on an iPhone yet:
the Stoppuhr's tone, the QR scanner, the document viewer, a sync from a Nextcloud, which needs the
server to allow the site's origin (CORS), and whether iOS keeps the stored data when the web app
is not opened for weeks.
