# Security Policy

## Supported versions

FwAssist is pre-1.0 and moves quickly. Only the **latest release** receives
security fixes; older releases are not patched.

| Version | Supported |
|---------|-----------|
| latest release | :white_check_mark: |
| earlier releases | :x: |

## Reporting a vulnerability

**Please do not report security vulnerabilities through public GitHub issues,
discussions, or pull requests.**

Use [GitHub's private vulnerability reporting](https://docs.github.com/en/code-security/security-advisories/guidance-on-reporting-and-writing-information-about-vulnerabilities/privately-reporting-a-security-vulnerability)
instead:

1. Go to the repository's **Security** tab.
2. Click **Report a vulnerability**.
3. Describe the issue, including:
   - the affected version (shown at the bottom of the app's home screen)
   - the device and Android version
   - steps to reproduce or a proof of concept
   - the impact you believe it has

Reports are reviewed promptly. Please give maintainers reasonable time to
address the issue before any public disclosure.

## Scope notes

- **The app declares four Android permissions**: location, `INTERNET`, `CAMERA`
  and `VIBRATE`, which signals the arrival at a hydrant, a Zeitmarke of the Stoppuhr and a needed
  Verstärkerpumpe, and reads nothing.
  `ACCESS_FINE_LOCATION` (with
  `ACCESS_COARSE_LOCATION`) is asked for only when the Hydrantenkarte's
  Richtungspfeil, its Mein Standort button or STANDORT ÜBERNEHMEN, or the Wasserförderung's Mein
  Standort or AUFZEICHNUNG STARTEN, is first used. The position is
  used only while the arrow is on screen, the map waits for one fix or a
  Schlauchstrecke is being recorded, and only while the app is in the foreground;
  it is never sent. It is stored in two cases, on the phone alone, outside
  Android's backup, until the user deletes it: when the user sets it as the
  vehicle's position with STANDORT ÜBERNEHMEN, and as the way driven between
  AUFZEICHNUNG STARTEN and WASSERABGABE SETZEN.
  The Wasserförderung's GPX SPEICHERN saves a copy of a planned or recorded Schlauchstrecke, with
  its pumps, outside the app: only when the user taps it, only to the place they pick in Android's
  own save dialog, and without a permission. The app cannot delete that copy again.
  A way to make the app read or pass on the position otherwise is in scope.
- **`INTERNET`** is used for two things, both only when the user asks. That
  includes a standing choice: with "Kartenpakete aktuell halten" on, which the app asks about
  with the first Kartenpaket and never presumes, it fetches the catalogue when it is opened, to
  say whether there is new map data. It downloads no pack by itself.
  - The Hydrantenkarte's Kartenpakete, downloaded from
    `CodeForFire/lagebuch-geodata` under Einstellungen. A downloaded catalogue or
    pack is hostile input: only https is fetched, the catalogue and every pack are
    read against size caps, a pack is unpacked only when its SHA-256 matches the
    catalogue and every file matches its own `pack.json`, and its files are written
    under fixed names inside the app's own folder.
  - The Dokumente helper's copy of a Nextcloud public share (checked by `ShareLibrary`, kept
    by `ShareShelf` in one folder per Wehr), from whatever server the link the user entered names. That server is treated as hostile: only https
    is accepted, redirects are not followed, every listing, file and the number of
    files and folders are capped, the total size of all Wehren together (at most
    five) is capped at 1 GiB, every WebDAV href is
    decoded and confined to the share (a listing with an entry that fails is
    refused as a whole and the previous copy kept), and files are stored under
    names hashed from the share, path, ETag and size, never under a name from the
    server. Only PDF, raster image and video files (`DocumentTypes`, an extension
    allowlist without SVG) are downloaded or handed to a viewer, and always with
    the MIME type from that list.

  A way past any of those checks is in scope.
- **`CAMERA`** is asked for only when the Dokumente helper's QR-CODE SCANNEN is
  first tapped, and used only while the app's own scanner screen (`ScanActivity`,
  not exported) is open. Its frames are decoded in memory and never written,
  logged or sent. The decoded text is hostile input: it is capped at 2048
  characters and goes through `NextcloudShareLink` exactly like a typed link, so a
  QR code that is not a share link adds nothing, and one that is starts at most
  the capped, https-only download above. A way to make the app keep or pass on a
  camera frame, or to start the scanner or read its result from another app, is
  in scope.
- **A FileProvider hands a synced document to the viewer app the user picks.** It
  is not exported, grants read access to one file per tap, and serves only the
  Dokumente folder (`documents/`), which Android's backup excludes. A way to make
  it serve another file, or to reach it from another app without that grant, is
  in scope.
- **Otherwise the app reads no files** and receives no intents other than its
  own launcher icons. Anything that lets another app or a website make it do
  something — an exported component reachable with crafted extras, for
  example — is in scope.
- **Data stays on the device.** Nothing is sent to the developers; the app has
  no server of its own. A pack download and a share sync carry nothing about the
  user or an Einsatz beyond the share link the user entered, which goes only to
  the server it names. A helper that ever changes that will say so in this file
  first.
- **Build and release integrity** — the GitHub Actions workflows, the pinned
  actions, the release artifacts and their Sigstore attestations — is in scope.

## Non-security issues

For bugs that are not security-relevant, please use the
[issue tracker](../../issues/new/choose).
