# Security: the threat model in detail

[AGENTS.md › Security](../../AGENTS.md#security) points here: this is what crosses
a trust boundary today, what checks it, and where personal data is kept. The rules
for new code stay in AGENTS.md.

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
so no USSD code), through `IPhoneDialer`; the user still presses call, so it needs no permission.
