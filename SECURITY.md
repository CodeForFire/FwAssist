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

- **The app declares two Android permissions.** `ACCESS_FINE_LOCATION` (with
  `ACCESS_COARSE_LOCATION`) is asked for only when the Hydrantenkarte's
  Richtungspfeil or its Mein Standort button is first used. The position is
  used only while the arrow is on screen or the map waits for one fix, and only
  while the app is in the foreground; it is never stored or sent.
  A way to make the app read or pass on the position otherwise is in scope.
- **`INTERNET`** is used for two things, both only when the user asks.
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
    names hashed from token, path and ETag, never under a name from the server.

  A way past any of those checks is in scope.
- **A FileProvider hands a synced document to the viewer app the user picks.** It
  is not exported, grants read access to one file per tap, and serves only the
  Dokumente folder (`documents/`), which Android's backup excludes. A way to make
  it serve another file, or to reach it from another app without that grant, is
  in scope.
- **A text shared to the app is hostile input.** The share sheet's "Wehr zu
  FwAssist hinzufügen" takes plain text only, which the shell caps at 8 192
  characters. Only a link `NextcloudShareLink` accepts is taken, and only into the
  field: nothing is added to the Dokumente without the user's tap on HINZUFÜGEN,
  and nothing is downloaded on receipt. A way to make a share do more than that,
  or to crash the app, is in scope.
- **Otherwise the app reads no files** and receives no intents other than its
  own launcher icons and that share. Anything that lets another app or a website make it do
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
