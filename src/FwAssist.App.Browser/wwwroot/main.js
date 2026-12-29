// Starts FwAssist in the browser and keeps its files on the device.
//
// .NET in the browser has a file system in memory only, so what the app writes under /data would
// be gone with the page. Before the app starts, everything stored in the site's private storage
// (OPFS) is copied into /data; while it runs, what changed there is copied back. A stored file is
// never written over: new content goes into a file of its own, then the list that names it is
// written, and only then is the old file removed. Only what the list names is taken back at the
// next start, so an interruption at any moment leaves the old files or the new ones, whole.
import { dotnet } from './_framework/dotnet.js';

// build.json is written by scripts/web/build.sh; this file is named in the import map with
// its hash, so the build cannot be stamped into it.
const BUILD = await fetch('build.json').then(r => r.json()).then(j => j.build).catch(() => 'unbekannt');
const DATA = '/data';
const STORE = 'fwassist-data';

const state = {
  errors: [],
  restoredFiles: 0,
  restoredBytes: 0,
  dropped: [],
  unreadable: [],
  storageFailed: false,
  settings: {},
  adopted: false,
  listsDamaged: 0,
  savedAt: null,
  saving: false,
  hadShell: !!navigator.serviceWorker?.controller,
};

const $ = id => document.getElementById(id);
const mb = bytes => (bytes / 1048576).toFixed(1).replace('.', ',') + ' MB';

// Something went wrong that the app can go on without: kept for the report, not shown at the start.
function note(what, error) {
  const text = `${what}: ${error?.stack || error?.message || error}`;
  if (state.errors.length < 20) state.errors.push(text);
}

function fail(what, error) {
  note(what, error);
  if ($('boot').style.display !== 'none') {
    $('boot-status').textContent = 'Start fehlgeschlagen. Bitte den Text unten melden.';
    $('boot-error').textContent = state.errors.join('\n\n');
    // The app's own way to STATUS is in its Einstellungen, which are not there now.
    $('boot-diag').style.display = 'block';
  }
}

addEventListener('error', e => fail('Fehler', e.error ?? e.message));
addEventListener('unhandledrejection', e => fail('Fehler', e.reason));

let toastTimer;
function toast(text) {
  $('toast').textContent = text;
  $('toast').style.display = 'block';
  clearTimeout(toastTimer);
  toastTimer = setTimeout(() => { $('toast').style.display = 'none'; }, 3000);
}

// ---- The shell: the app's own files, kept by the service worker ----

if ('serviceWorker' in navigator) {
  navigator.serviceWorker.register('sw.js').then(followUpdates).catch(e => fail('Offline-Hülle', e));
  if (!state.hadShell) navigator.serviceWorker.ready.then(() => toast('App ist jetzt ohne Netz startbar'));
}

// Whether a newer build is stored whole and has taken over, while this page still runs the old one.
// The list is the last file a worker stores: a cache that holds it is a whole build. When a new
// build takes over, this page's own is deleted; the page runs on from memory.
async function newerIsStored() {
  if (!navigator.serviceWorker?.controller) return false;
  const names = (await caches.keys()).filter(n => n.startsWith('fwassist-shell-'));
  if (names.includes('fwassist-shell-' + BUILD)) return false;
  for (const name of names) {
    if (await (await caches.open(name)).match(new URL('precache.json', location.href))) return true;
  }
  return false;
}

// ---- A new version: looked for by the browser at every start and by the button of STATUS ----
//
// It is loaded beside the one that runs and takes over only whole (sw.js), so nothing here can
// leave the phone without an app. The page never restarts by itself: only on a tap.

const UPDATE = {
  idle: { button: 'AUF NEUE VERSION PRÜFEN', text: () => `Version ${BUILD}` },
  checking: { text: () => 'Neue Version wird gesucht …' },
  loading: { text: () => 'Neue Version wird geladen. Die App läuft so lange weiter.' },
  current: { button: 'NOCH EINMAL PRÜFEN', text: () => `Keine neuere Version gefunden. Es läuft ${BUILD}.` },
  unreachable: { button: 'NOCH EINMAL PRÜFEN', text: () => 'Keine Verbindung. Die App läuft mit der bisherigen Version weiter, auch ohne Netz.' },
  failed: { button: 'NOCH EINMAL VERSUCHEN', text: () => 'Laden abgebrochen. Die bisherige Version bleibt vollständig auf dem Gerät.' },
  ready: { button: 'NEU STARTEN', text: () => 'Neue Version ist geladen. Karten und Einstellungen bleiben erhalten.' },
  restarting: { text: () => 'App startet neu …' },
  busy: { button: 'NEU STARTEN', text: () => 'Eine Karte wird gerade geladen oder gesichert. Danach neu starten.' },
};
// A network that does not answer must not hold the button for minutes.
const CHECK_MS = 20000;
const BAR_MS = 15000;
const RESTARTED = 'fwassist.restarted';

let updatePhase = 'idle';
let barTimer;

function showUpdate(phase) {
  updatePhase = phase;
  const { button, text } = UPDATE[phase];
  $('update').className = phase === 'busy' ? 'ready' : phase;
  $('update-text').textContent = text();
  $('update-button').disabled = !button;
  $('update-button').textContent = button ?? 'BITTE WARTEN';
  if (phase !== 'ready') $('update-bar').classList.remove('open');
}

// The bar goes by itself: it must not cover a map someone is reading. STATUS keeps the button.
function offerRestart() {
  if (['ready', 'restarting', 'busy'].includes(updatePhase)) return;
  showUpdate('ready');
  $('update-bar').classList.add('open');
  clearTimeout(barTimer);
  barTimer = setTimeout(() => $('update-bar').classList.remove('open'), BAR_MS);
}

function followInstall(installing) {
  $('update-progress').removeAttribute('value');
  showUpdate('loading');
  installing.addEventListener('statechange', async () => {
    if (installing.state === 'redundant' && updatePhase === 'loading') showUpdate('failed');
    // The very first install has nothing to restart into: it is the build that runs.
    else if (installing.state === 'activated') await newerIsStored() ? offerRestart() : showUpdate('idle');
  });
}

function followUpdates(registration) {
  navigator.serviceWorker.addEventListener('message', ({ data }) => {
    if (data?.type === 'install' && data.build !== BUILD) $('update-progress').value = data.done / data.total;
  });
  navigator.serviceWorker.addEventListener('controllerchange', async () => { if (await newerIsStored()) offerRestart(); });
  registration.addEventListener('updatefound', () => followInstall(registration.installing));
  if (registration.installing) followInstall(registration.installing);
}

async function checkForUpdate() {
  showUpdate('checking');
  let timer;
  try {
    const registration = await navigator.serviceWorker?.getRegistration();
    if (!registration) throw new Error('kein Service Worker');
    await Promise.race([
      registration.update(),
      new Promise((_, reject) => { timer = setTimeout(() => reject(new Error('keine Antwort')), CHECK_MS); }),
    ]);
    if (await newerIsStored()) offerRestart();
    // What it found is followed by followInstall, which has changed the phase by now.
    else if (updatePhase === 'checking' && !registration.installing) showUpdate('current');
  } catch {
    if (updatePhase === 'checking') showUpdate('unreachable');
  } finally {
    clearTimeout(timer);
  }
}

// A Kartenpaket on its way in, or files not on the device yet, would be lost with the page. Before
// the timer that saves runs, the app has not started and there is nothing of its own to save.
async function restart() {
  showUpdate('restarting');
  for (let tries = 0; saveTimer !== undefined && !state.storageFailed && hasUnsaved(); tries++) {
    if (isLoadingMaps() || tries === 100) {
      showUpdate('busy');
      showStatus();
      return;
    }

    await save();
    await new Promise(resolve => setTimeout(resolve, 200));
  }

  try { sessionStorage.setItem(RESTARTED, '1'); } catch { /* only the word that it worked is missing */ }
  location.reload();
}

$('update-button').addEventListener('click', () => updatePhase === 'ready' || updatePhase === 'busy' ? restart() : checkForUpdate());
$('update-bar-restart').addEventListener('click', restart);
$('update-bar-later').addEventListener('click', () => $('update-bar').classList.remove('open'));
showUpdate('idle');

async function shellStatus() {
  if (!('serviceWorker' in navigator)) return 'nicht verfügbar (kein Service Worker)';
  const registration = await navigator.serviceWorker.getRegistration();
  if (!registration) return 'nicht eingerichtet';
  const names = (await caches.keys()).filter(n => n.startsWith('fwassist-shell-'));
  const parts = [];
  for (const name of names) {
    parts.push(`${name.slice('fwassist-shell-'.length)}: ${(await (await caches.open(name)).keys()).length} Dateien`);
  }
  const worker = registration.active ? 'aktiv' : registration.installing ? 'wird geladen' : 'wartet';
  const controlled = navigator.serviceWorker.controller ? 'ja' : 'nein (erst nach dem nächsten Öffnen)';
  return `${worker}, steuert diese Seite: ${controlled}\n  gespeichert: ${parts.join('; ') || 'nichts'}`;
}

// ---- The data: /data in memory, copied from and to OPFS ----
//
// Two lists of the stored files are kept and written in turn, each with a number that counts up.
// A write cut off half-way damages one of them at most, and the other still names every file.
// Each file is listed with its size and the SHA-256 of each of its parts.
//
// A road graph is over 100 MB, and an older iPhone ends a page that holds it twice. So a file is
// copied part by part, both ways, and never as a whole.

// The lists on the devices are made with it: with another size every stored file would count as damaged.
const PART = 4 * 1024 * 1024;

const LISTS = ['manifest-a.json', 'manifest-b.json'];
// What the app is still writing: its downloads and staging folders, and files before their rename.
const isUnfinished = name => name.startsWith('.') || name.endsWith('.tmp');

const worker = new Worker('opfs-worker.js');
const waiting = new Map();
let nextId = 1;
worker.onmessage = ({ data }) => {
  const { resolve, reject } = waiting.get(data.id);
  waiting.delete(data.id);
  if (data.error) reject(new Error(data.error)); else resolve(data);
};
worker.onerror = e => note('Speicher', e.message);

function store(message, transfer = []) {
  return new Promise((resolve, reject) => {
    const id = nextId++;
    waiting.set(id, { resolve, reject });
    worker.postMessage({ ...message, id }, transfer);
  });
}

let FS;
// path under /data -> { size, parts, stamp, at }, `at` being the name it is stored under: the
// path with the number of the list that brought it in. An entry with `unreadable` is on the device
// but could not be read at this start, so /data does not have it.
let saved = new Map();
let listNumber = 0;

const pathOf = at => at.replace(/~\d+$/, '');
const numberOf = at => Number(/~(\d+)$/.exec(at)?.[1] ?? 0);

const hex = buffer => [...new Uint8Array(buffer)].map(b => b.toString(16).padStart(2, '0')).join('');
const sha256 = async buffer => hex(await crypto.subtle.digest('SHA-256', buffer));

/** Calls `copy(from, length, index)` for each part of a file; an empty file has one, of no length. */
async function eachPart(size, copy) {
  for (let from = 0, i = 0; i === 0 || from < size; from += PART, i++) await copy(from, Math.min(PART, size - from), i);
}

function makeFolders(path) {
  let at = '';
  for (const part of path.split('/').slice(1, -1)) {
    at += '/' + part;
    try { FS.mkdir(at); } catch { /* exists */ }
  }
}

async function fileAt(dir, path) {
  const parts = path.split('/');
  const name = parts.pop();
  for (const part of parts) dir = await dir.getDirectoryHandle(part);
  return (await dir.getFileHandle(name)).getFile();
}

async function listStored(dir, prefix, out) {
  for await (const [name, handle] of dir.entries()) {
    if (handle.kind === 'directory') await listStored(handle, prefix + name + '/', out);
    else out.push(prefix + name);
  }
  return out;
}

// The newer of the two lists that can be read; null when neither can.
async function readList(root) {
  let best = null;
  let damaged = 0;
  for (const name of LISTS) {
    let text;
    try {
      text = await (await fileAt(root, name)).text();
    } catch (e) {
      if (e.name !== 'NotFoundError') damaged++;
      continue;
    }

    try {
      const list = JSON.parse(text);
      if (typeof list.number !== 'number' || typeof list.files !== 'object' || list.files === null) throw new Error('unvollständig');
      if (!best || list.number > best.number) best = list;
    } catch {
      damaged++;
    }
  }

  state.listsDamaged = damaged;
  return best;
}

// What is stored is proven to be no use: gone, or not what the list says. Only this removes a file;
// any other failure, such as a phone out of memory, says nothing about the file itself.
class Damaged extends Error {}
// The app has changed a file while it was being copied to the device.
class Overtaken extends Error {}

async function readStored(root, at, entry) {
  let file;
  try {
    file = await fileAt(root, 'files/' + at);
  } catch (e) {
    if (e.name === 'NotFoundError') throw new Damaged('fehlt');
    throw e;
  }

  if (entry && file.size !== entry.size) throw new Damaged(`${file.size} statt ${entry.size} Bytes`);
  return file;
}

// Copies a stored file into /data and returns the SHA-256 of its parts, each checked against `listed`.
async function copyIn(file, target, listed) {
  const parts = [];
  const stream = FS.open(target, 'w');
  try {
    // At its full size from the start: a file in memory that grows is copied over and over.
    FS.ftruncate(stream.fd, file.size);
    await eachPart(file.size, async (from, length, i) => {
      const buffer = await file.slice(from, from + length).arrayBuffer();
      const sha = await sha256(buffer);
      if (listed && sha !== listed[i]) throw new Damaged('Prüfsumme stimmt nicht');
      parts.push(sha);
      FS.write(stream, new Uint8Array(buffer), 0, length, from);
    });
  } finally {
    FS.close(stream);
  }

  return parts;
}

// Copies a file of /data to the device and returns the SHA-256 of its parts; null when the app has
// cut it short meanwhile.
async function copyOut(source, path, size) {
  const parts = [];
  const stream = FS.open(source, 'r');
  try {
    await eachPart(size, async (from, length) => {
      const bytes = new Uint8Array(length);
      if (FS.read(stream, bytes, 0, length, from) !== length) throw new Overtaken();
      const { sha } = await store({ op: 'write', path, buffer: bytes.buffer, from, last: from + length === size }, [bytes.buffer]);
      parts.push(sha);
    });
  } catch (e) {
    if (e instanceof Overtaken) return null;
    throw e;
  } finally {
    FS.close(stream);
  }

  return parts;
}

async function restore() {
  try { FS.mkdir(DATA); } catch { /* exists */ }
  let root;
  let files;
  let listed = null;
  try {
    root = await (await navigator.storage.getDirectory()).getDirectoryHandle(STORE, { create: true });
    files = await root.getDirectoryHandle('files', { create: true });
    const list = await readList(root);
    if (list) {
      listNumber = list.number;
      listed = list.files;
    }
  } catch (e) {
    state.storageFailed = true;
    note('Gespeicherte Daten lesen', e);
  }

  let onDevice = [];
  if (files) {
    try {
      onDevice = await listStored(files, '', []);
    } catch (e) {
      // Without a list either, it is unknown what is there: nothing may be written over it.
      if (!listed) state.storageFailed = true;
      note('Gespeicherte Daten lesen', e);
    }
  }

  // Neither list can be read, yet files are there: they are taken as they are instead of thrown
  // away. Without a network they could not be fetched again, and each is checked again where it
  // is used: a Kartenpaket against its own pack.json.
  if (!listed && onDevice.length > 0) {
    state.adopted = true;
    // Of a file stored twice, the one written last.
    listed = {};
    for (const at of [...onDevice].sort((x, y) => numberOf(x) - numberOf(y))) listed[pathOf(at)] = { at };
  }

  // New files are named after the next number, which must not be the name of one that is kept.
  listNumber = onDevice.reduce((highest, at) => Math.max(highest, numberOf(at)), listNumber);

  for (const [path, entry] of Object.entries(listed ?? {})) {
    const at = entry.at ?? path;
    const target = `${DATA}/${path}`;
    let parts = entry.parts ?? null;
    try {
      const file = await readStored(root, at, entry.size === undefined ? null : entry);
      makeFolders(target);
      parts = await copyIn(file, target, parts);
      saved.set(path, { size: file.size, parts, stamp: +FS.stat(target).mtime, at });
      state.restoredFiles++;
      state.restoredBytes += file.size;
    } catch (e) {
      try { FS.unlink(target); } catch { /* never written */ }
      if (e instanceof Damaged) {
        state.dropped.push(`${path} (${e.message})`);
      } else {
        saved.set(path, { size: entry.size ?? 0, parts, stamp: null, at, unreadable: true });
        state.unreadable.push(path);
        note(`${path} lesen`, e);
      }
    }
  }

  // What a copy that was cut off left behind is not on the list; it only takes up room. A file that
  // failed its check goes too: kept, it would fail again at every start and never be loaded anew.
  const inUse = new Set([...saved.values()].map(f => f.at));
  for (const at of onDevice) {
    if (!inUse.has(at)) await store({ op: 'remove', path: 'files/' + at }).catch(e => note('Speicher aufräumen', e));
  }

  // Both lists are written anew wherever one was missing or unreadable, so the next damage
  // meets two good ones again.
  if (state.dropped.length > 0 || state.adopted || state.listsDamaged > 0) {
    await writeLists(saved).catch(e => note('Sichern auf dem Gerät', e));
  }

  if (state.dropped.length > 0 || state.adopted) toast('Gespeicherte Daten waren beschädigt. Siehe Einstellungen → STATUS.');
  else if (state.unreadable.length > 0 || state.storageFailed) toast('Gespeicherte Daten sind gerade nicht lesbar. Siehe Einstellungen → STATUS.');
}

function walk(folder, prefix, out) {
  for (const name of FS.readdir(folder)) {
    if (name === '.' || name === '..' || isUnfinished(name)) continue;
    const path = `${folder}/${name}`;
    const stat = FS.stat(path);
    if (FS.isDir(stat.mode)) walk(path, prefix + name + '/', out);
    else out.set(prefix + name, { size: stat.size, stamp: +stat.mtime });
  }
  return out;
}

async function writeList(files) {
  listNumber++;
  const entry = f => ({ size: f.size, parts: f.parts, at: f.at });
  const list = { number: listNumber, files: Object.fromEntries([...files].map(([path, f]) => [path, entry(f)])) };
  const buffer = new TextEncoder().encode(JSON.stringify(list)).buffer;
  await store({ op: 'write', path: LISTS[listNumber % LISTS.length], buffer, from: 0, last: true }, [buffer]);
}

// The first write is the switch from the old files to the new ones; the second brings the other
// list up to date, so that it does not name files that are about to be removed.
const writeLists = files => writeList(files).then(() => writeList(files));

const folderOf = path => path.slice(0, path.lastIndexOf('/') + 1);

// The stored files the app has deleted. One that could not be read at the start is missing from
// /data without having been deleted; it goes only together with the last of its folder.
function deletedSince(now) {
  const gone = [...saved].filter(([path, f]) => !f.unreadable && !now.has(path)).map(([path]) => path);
  const emptied = new Set(gone.map(folderOf).filter(folder => ![...now.keys()].some(path => path.startsWith(folder))));
  const withThem = [...saved].filter(([path, f]) => f.unreadable && emptied.has(folderOf(path))).map(([path]) => path);
  return [...gone, ...withThem];
}

const changedSince = now => [...now].filter(([path, f]) => {
  const old = saved.get(path);
  return !old || old.stamp !== f.stamp || old.size !== f.size;
});

const isLoadingMaps = () => FS.analyzePath(`${DATA}/maps`).exists
  && FS.readdir(`${DATA}/maps`).some(name => isUnfinished(name) && name !== '.' && name !== '..');

function hasUnsaved() {
  const now = walk(DATA, '', new Map());
  return state.saving || isLoadingMaps() || changedSince(now).length > 0 || deletedSince(now).length > 0;
}

async function save() {
  if (state.saving || state.storageFailed || !FS) return;
  const now = walk(DATA, '', new Map());
  const changed = changedSince(now);
  const removed = deletedSince(now);
  if (changed.length === 0 && removed.length === 0) return;

  state.saving = true;
  const written = [];
  let listed = false;
  try {
    const next = new Map(saved);
    const suffix = '~' + (listNumber + 1);
    let bytes = 0;
    for (const [path, f] of changed) {
      const at = path + suffix;
      written.push(at);
      const parts = await copyOut(`${DATA}/${path}`, 'files/' + at, f.size);
      if (parts === null) return;
      bytes += f.size;
      next.set(path, { size: f.size, parts, stamp: f.stamp, at });
    }

    for (const path of removed) next.delete(path);

    // The files of a Kartenpaket belong together. Had the app replaced one while they were being
    // written, the list would name some of the old pack and some of the new: the next round
    // starts over with what is there now.
    const still = walk(DATA, '', new Map());
    if (changed.some(([path, f]) => still.get(path)?.stamp !== f.stamp || still.get(path)?.size !== f.size)) return;

    const old = [...saved].filter(([path, f]) => next.get(path)?.at !== f.at).map(([, f]) => f.at);
    // From here on the new list may be on the device, even if the write reports a failure.
    listed = true;
    await writeLists(next);
    saved = next;

    for (const at of old) await store({ op: 'remove', path: 'files/' + at }).catch(e => note('Speicher aufräumen', e));
    state.savedAt = new Date();
    toast(changed.length > 0 ? `Auf dem Gerät gesichert (${mb(bytes)})` : 'Auf dem Gerät gelöscht');
  } catch (e) {
    note('Sichern auf dem Gerät', e);
    toast('Sichern fehlgeschlagen. Siehe Einstellungen → STATUS.');
  } finally {
    // Half a set, or one the app has overtaken: no list names it.
    if (!listed) for (const at of written) await store({ op: 'remove', path: 'files/' + at }).catch(() => {});
    state.saving = false;
  }
}

// What services.js needs of this file.
globalThis.fwassistPage = {
  // Straight from the file system's own array: reading the file first would copy it once more.
  sha256OfFile(path) {
    const { contents, usedBytes } = FS.lookupPath(path, { follow: true }).node;
    return sha256(contents.subarray(0, usedBytes));
  },
  showStatus: () => showStatus(),
  settingsProblem(key, problem) {
    if (problem) {
      state.settings[key] = problem;
      toast(problem + ' Siehe Einstellungen → STATUS.');
    } else {
      delete state.settings[key];
    }
  },
};

// ---- Diagnose: what Safari gave this site, readable without a Mac ----

async function report() {
  const lines = [];
  const add = (label, value) => lines.push(`${label}: ${value}`);
  const standalone = matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;
  add('Version', BUILD);
  add('Adresse', location.origin + location.pathname);
  add('Geöffnet als', standalone ? 'App vom Home-Bildschirm' : 'Seite im Browser');
  add('Netz', navigator.onLine ? 'verbunden' : 'getrennt');
  try { add('Offline-Hülle', await shellStatus()); } catch (e) { add('Offline-Hülle', 'Fehler: ' + e.message); }
  try {
    const persisted = await navigator.storage?.persisted?.();
    add('Dauerhafter Speicher', persisted === undefined ? 'unbekannt' : persisted ? 'gewährt' : 'nicht gewährt');
    const estimate = await navigator.storage?.estimate?.();
    if (estimate) add('Speicher der Seite', `${mb(estimate.usage ?? 0)} belegt von ${mb(estimate.quota ?? 0)}`);
  } catch (e) {
    add('Speicher', 'Fehler: ' + e.message);
  }
  add('Beim Start zurückgeholt', `${state.restoredFiles} Dateien, ${mb(state.restoredBytes)}, geprüft`);
  if (state.dropped.length > 0) add('Verworfen (beschädigt)', state.dropped.join(', '));
  if (state.unreadable.length > 0) add('Gerade nicht lesbar (behalten)', state.unreadable.join(', '));
  if (state.adopted) add('Dateiliste', 'beide Listen unlesbar, vorhandene Dateien übernommen');
  else if (state.listsDamaged > 0) add('Dateiliste', `${state.listsDamaged} von 2 unlesbar, die andere benutzt`);
  let total = 0;
  for (const f of saved.values()) total += f.size;
  add('Gesichert', `${saved.size} Dateien, ${mb(total)}${state.savedAt ? ', zuletzt ' + state.savedAt.toLocaleTimeString('de-DE') : ''}${state.saving ? ' (läuft gerade)' : ''}`);
  for (const path of [...saved.keys()].sort()) lines.push(`  ${path} (${mb(saved.get(path).size)})`);
  let settings = 0;
  try { settings = (localStorage.getItem('fwassist.settings') ?? '').length + (localStorage.getItem('fwassist.device-only') ?? '').length; } catch { /* blocked */ }
  add('Einstellungen', [`${settings} Zeichen`, ...Object.values(state.settings)].join(', '));
  add('Fehler', state.errors.length === 0 ? 'keine' : '\n' + state.errors.join('\n'));
  add('Gerät', navigator.userAgent);
  add('Bildschirm', `${innerWidth} × ${innerHeight}, Faktor ${devicePixelRatio}`);
  add('Zeit', new Date().toLocaleString('de-DE'));
  return lines.join('\n');
}

// ---- STATUS: is this phone ready for an Einsatz without a network? ----

function readJson(path) {
  try { return JSON.parse(FS.readFile(`${DATA}/${path}`, { encoding: 'utf8' })); } catch { return null; }
}

function folders(path) {
  try {
    return FS.readdir(`${DATA}/${path}`).filter(n => !n.startsWith('.') && FS.isDir(FS.stat(`${DATA}/${path}/${n}`).mode));
  } catch {
    return [];
  }
}

const sizeUnder = prefix => [...saved].reduce((sum, [path, f]) => path.startsWith(prefix) ? sum + f.size : sum, 0);

// Each line: 'ok', 'hint' (works, but worth knowing) or 'bad' (not ready), a title and what to do.
async function readiness() {
  const lines = [];
  const add = (level, title, detail) => lines.push({ level, title, detail });

  let shell = null;
  try {
    const expected = await fetch('precache.json').then(r => r.json()).then(j => Object.keys(j.files).length);
    const names = (await caches.keys()).filter(n => n.startsWith('fwassist-shell-'));
    const count = async name => (await (await caches.open(name)).keys()).length;
    const own = names.find(n => n === 'fwassist-shell-' + BUILD);
    shell = { expected, stored: own ? await count(own) : 0, controlled: !!navigator.serviceWorker?.controller, newer: await newerIsStored() };
  } catch { /* no list, no cache: not installed */ }
  if (shell?.newer) {
    add('hint', 'Neue Version geladen', 'NEU STARTEN tippen, dann läuft sie. Sie startet auch ohne Netz.');
  } else if (shell && shell.controlled && shell.stored >= shell.expected) {
    add('ok', 'App ist vollständig auf dem Gerät', `Version ${BUILD}, ${shell.stored} Dateien. Sie startet ohne Netz.`);
  } else if (shell && shell.stored >= shell.expected) {
    add('hint', 'App ist geladen, aber noch nicht aktiv', 'App einmal schließen und neu öffnen, dann startet sie ohne Netz.');
  } else {
    add('bad', 'App ist nicht vollständig auf dem Gerät', 'Mit Netz öffnen und warten, bis „App ist jetzt ohne Netz startbar“ erscheint.');
  }

  const standalone = matchMedia('(display-mode: standalone)').matches || navigator.standalone === true;
  if (standalone) add('ok', 'Vom Home-Bildschirm geöffnet', 'So behält das Telefon die Daten am zuverlässigsten.');
  else add('hint', 'Im Browser geöffnet, nicht als App', 'Teilen → „Zum Home-Bildschirm“. Karten danach in der App laden: sie hat ihren eigenen Speicher.');

  let persisted = null;
  try { persisted = await navigator.storage?.persisted?.(); } catch { /* unknown */ }
  if (persisted) add('ok', 'Dauerhafter Speicher gewährt', 'Das Telefon löscht die Daten nicht von sich aus.');
  else add('hint', 'Dauerhafter Speicher nicht gewährt', 'Bei Platzmangel oder langer Pause darf das Telefon die Daten löschen. Vom Home-Bildschirm öffnen und regelmäßig benutzen.');

  if (state.dropped.length > 0) {
    add('bad', 'Gespeicherte Dateien waren beschädigt', `Entfernt: ${state.dropped.join(', ')}. Karten mit Netz neu laden: Einstellungen → KARTEN.`);
  } else if (state.adopted) {
    add('hint', 'Dateiliste war beschädigt', 'Die vorhandenen Dateien wurden übernommen. Bitte die Karte einmal öffnen und prüfen.');
  }

  if (state.unreadable.length > 0) {
    add('bad', 'Gespeicherte Dateien gerade nicht lesbar', `${state.unreadable.join(', ')}. Sie bleiben auf dem Gerät. App schließen und neu öffnen, vorher andere Apps schließen.`);
  }
  if (state.storageFailed) {
    add('bad', 'Speicher des Telefons nicht lesbar', 'Neues wird jetzt nicht gesichert. App schließen und neu öffnen.');
  }
  for (const problem of Object.values(state.settings)) {
    add('bad', problem, 'Speicherplatz auf dem Telefon prüfen und die Eingabe wiederholen.');
  }

  const readable = path => saved.has(path) && !saved.get(path).unreadable;
  const packs = folders('maps');
  if (packs.length === 0) {
    add('hint', 'Kein Kartenpaket auf dem Gerät', 'Die Hydrantenkarte braucht eines: Einstellungen → KARTEN, mit Netz. Alle anderen Helfer arbeiten ohne.');
  }
  for (const pack of packs) {
    const info = readJson(`maps/${pack}/installed.json`);
    const name = info?.Name ?? info?.name ?? pack;
    const whole = readable(`maps/${pack}/map.pmtiles`) && info !== null;
    const roads = readable(`maps/${pack}/roads.gpkg`);
    if (!whole) add('bad', `Kartenpaket ${name} ist unvollständig`, 'Mit Netz neu laden: Einstellungen → KARTEN.');
    else if (roads) add('ok', `Kartenpaket ${name}`, `${mb(sizeUnder(`maps/${pack}/`))}, mit Straßennetz für den Schlauchweg. Geprüft beim Start.`);
    else add('hint', `Kartenpaket ${name} ohne Straßennetz`, `${mb(sizeUnder(`maps/${pack}/`))}. Für den Schlauchweg über die Straße fehlt das Straßennetz: Einstellungen → KARTEN.`);
  }

  return lines;
}

const MARK = { ok: '✓', hint: '!', bad: '✗' };

async function showStatus() {
  $('status-verdict').textContent = 'Wird geprüft …';
  $('status-list').replaceChildren();
  $('diag-text').textContent = 'Wird gelesen …';
  $('diag').classList.add('open');
  if (await newerIsStored().catch(() => false)) offerRestart();
  let lines = [];
  try { lines = await readiness(); } catch (e) { note('Status', e); }
  const bad = lines.filter(l => l.level === 'bad').length;
  const hints = lines.filter(l => l.level === 'hint').length;
  const verdict = $('status-verdict');
  verdict.textContent = bad > 0 ? 'NICHT EINSATZBEREIT' : hints > 0 ? 'EINSATZBEREIT, MIT HINWEISEN' : 'EINSATZBEREIT';
  verdict.className = bad > 0 ? 'bad' : hints > 0 ? 'hint' : 'ok';
  for (const line of lines) {
    const item = document.createElement('li');
    item.className = line.level;
    const mark = document.createElement('span');
    mark.className = 'mark';
    mark.textContent = MARK[line.level];
    mark.setAttribute('aria-label', line.level === 'ok' ? 'In Ordnung' : line.level === 'hint' ? 'Hinweis' : 'Fehlt');
    const text = document.createElement('div');
    const title = document.createElement('strong');
    title.textContent = line.title;
    const detail = document.createElement('div');
    detail.textContent = line.detail;
    text.append(title, detail);
    item.append(mark, text);
    $('status-list').append(item);
  }

  $('diag-text').textContent = await report();
}

// For the offline tests and for anyone looking from a console: the same facts, not as German text.
globalThis.fwassistStatus = async () => ({ build: BUILD, lines: await readiness(), state: { ...state }, files: Object.fromEntries(saved) });

$('boot-diag').addEventListener('click', showStatus);
$('diag-close').addEventListener('click', () => $('diag').classList.remove('open'));
$('diag-copy').addEventListener('click', async () => {
  try {
    await navigator.clipboard.writeText($('diag-text').textContent);
    toast('Kopiert');
  } catch {
    getSelection().selectAllChildren($('diag-text'));
    toast('Text ist markiert, bitte von Hand kopieren');
  }
});
$('diag-reset').addEventListener('click', async () => {
  if (!confirm('App, Karten und Einstellungen von diesem Gerät löschen? Danach lädt die Seite neu und braucht Netz.')) return;
  clearInterval(saveTimer);
  state.saving = true;
  try {
    // The address is shared with other pages of the same owner: only what is this app's own goes.
    const scope = new URL('./', location.href).href;
    const registration = await navigator.serviceWorker?.getRegistration();
    if (registration?.scope === scope) await registration.unregister();
    for (const name of await caches.keys()) if (name.startsWith('fwassist-shell-')) await caches.delete(name);
    worker.terminate();
    await (await navigator.storage.getDirectory()).removeEntry(STORE, { recursive: true }).catch(() => {});
    for (const key of Object.keys(localStorage)) if (key.startsWith('fwassist.')) localStorage.removeItem(key);
  } finally {
    location.reload();
  }
});

// ---- Start ----

let saveTimer;
let restarted = false;
try {
  restarted = sessionStorage.getItem(RESTARTED) !== null;
  sessionStorage.removeItem(RESTARTED);
} catch { /* blocked */ }

try {
  try { await navigator.storage?.persist?.(); } catch { /* Safari decides by itself */ }

  const runtime = await dotnet.withDiagnosticTracing(false).create();
  FS = runtime.Module.FS;

  $('boot-status').textContent = 'Gespeicherte Daten werden geholt …';
  await restore();

  saveTimer = setInterval(() => { save(); }, 1500);
  document.addEventListener('visibilitychange', () => { if (document.hidden) save(); });

  // Avalonia puts its canvas into #out once the first view is up.
  new MutationObserver((_, observer) => {
    if ($('out').querySelector('canvas')) {
      observer.disconnect();
      setTimeout(() => { $('boot').style.display = 'none'; }, 300);
      if (restarted) toast('Neue Version läuft');
    }
  }).observe($('out'), { childList: true, subtree: true });

  $('boot-status').textContent = 'App startet …';
  await runtime.runMain(runtime.getConfig().mainAssemblyName, [location.origin + location.pathname]);
} catch (e) {
  fail('Start', e);
}
