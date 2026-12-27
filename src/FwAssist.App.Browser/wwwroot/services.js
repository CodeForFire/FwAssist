// The browser side of the platform services: position, compass, signal, alarm, screen wake lock,
// dialler, links and screen reader announcements. Imported by .NET as
// "fwassist-services" (BrowserServicesModule.cs). Nothing here makes a network request.

// ---- Checksums of downloaded files, which main.js holds ----

export function sha256OfFile(path) {
  return globalThis.fwassistPage.sha256OfFile(path);
}

// ---- Position: navigator.geolocation ----

// A first position older than this is of no use; the same limit as on Android.
const FRESH_MS = 30000;

const loc = { granted: false, wanted: false, watch: null, run: 0, pending: null, settle: null, onFix: null };

export async function initLocation() {
  try {
    const status = await navigator.permissions?.query({ name: 'geolocation' });
    if (!status) return;
    loc.granted = status.state === 'granted';
    status.addEventListener('change', () => { loc.granted = status.state === 'granted'; });
  } catch {
    // No Permissions API for geolocation: granted only once a fix has arrived.
  }
}

export function locationGranted() {
  return loc.granted;
}

function answerStart(answer) {
  const settle = loc.settle;
  loc.settle = null;
  loc.pending = null;
  settle?.(answer);
}

function clearWatch() {
  loc.run++;
  if (loc.watch !== null) navigator.geolocation.clearWatch(loc.watch);
  loc.watch = null;
}

function watch() {
  clearWatch();
  const run = loc.run;
  const since = Date.now();
  const hand = position => {
    // A one-off position cannot be cancelled, so one that answers after a stop is dropped here.
    if (run !== loc.run) return;
    loc.granted = true;
    const taken = position.timestamp;
    const earlier = taken < since - 1000;
    const age = earlier ? Math.min(Math.max(Date.now() - taken, 0), FRESH_MS) : 0;
    answerStart('granted');
    loc.onFix?.({
      latitude: position.coords.latitude,
      longitude: position.coords.longitude,
      accuracy: position.coords.accuracy,
      age,
      earlier,
    });
  };

  loc.watch = navigator.geolocation.watchPosition(hand, error => {
    if (error.code === error.PERMISSION_DENIED) {
      loc.granted = false;
      clearWatch();
      answerStart('denied');
    } else {
      // "Unavailable" is what Safari says while the GPS has found nothing yet, which takes minutes
      // without a SIM card or indoors. The permission is given and the watch goes on.
      loc.granted = true;
      answerStart('granted');
    }
  }, { enableHighAccuracy: true, maximumAge: 0 });

  // As on Android, a recent position is handed out at once as well, where the browser still has one.
  // It is only a head start: the watch alone says what is wrong, and a still phone gets a new fix.
  navigator.geolocation.getCurrentPosition(hand, () => {}, { enableHighAccuracy: true, maximumAge: FRESH_MS, timeout: 0 });
}

// Resolves with 'granted', 'denied' or, in a browser without positions, 'off'. While the permission dialog is open it stays pending.
export function startLocation(onFix) {
  if (!navigator.geolocation) return Promise.resolve('off');
  loc.onFix = onFix;
  loc.wanted = true;
  if (loc.pending) return loc.pending;
  if (loc.granted) {
    watch();
    return Promise.resolve('granted');
  }

  const pending = new Promise(resolve => { loc.settle = resolve; });
  loc.pending = pending;
  watch();
  return pending;
}

export function stopLocation() {
  loc.wanted = false;
  // A start that still waits for its answer keeps its watch, or it would never be answered.
  if (!loc.pending && navigator.geolocation) clearWatch();
}

document.addEventListener('visibilitychange', () => {
  if (loc.pending || !loc.wanted) return;
  if (document.hidden) clearWatch(); else if (loc.watch === null) watch();
});

// ---- Compass: deviceorientation ----

const COMPASS_INTERVAL_MS = 60;
const compass = { onHeading: null, asking: false, allowed: false, last: 0 };

const screenAngle = () => screen.orientation?.angle ?? window.orientation ?? 0;

function onOrientation(event) {
  let heading;
  if (typeof event.webkitCompassHeading === 'number') {
    // iOS: clockwise from magnetic north already; a negative accuracy marks an unusable reading.
    if (event.webkitCompassAccuracy < 0) return;
    heading = event.webkitCompassHeading;
  } else if (event.absolute && typeof event.alpha === 'number') {
    heading = 360 - event.alpha;
  } else {
    return;
  }

  const now = performance.now();
  if (now - compass.last < COMPASS_INTERVAL_MS) return;
  compass.last = now;
  compass.onHeading?.(((heading + screenAngle()) % 360 + 360) % 360);
}

const compassEvent = () => 'ondeviceorientationabsolute' in window ? 'deviceorientationabsolute' : 'deviceorientation';

// iOS only answers from within a user gesture. The position is awaited before the compass starts, so
// the tap that opened the arrow may be over; then the next tap asks.
const GESTURES = ['click', 'touchend', 'pointerup'];

async function askForCompass() {
  if (compass.asking || compass.allowed || !compass.onHeading) return;
  compass.asking = true;
  try {
    const answer = await DeviceOrientationEvent.requestPermission();
    // 'denied' is the user's answer: asking again in this page shows no dialog.
    compass.allowed = answer === 'granted';
    stopAsking();
  } catch {
    // Not a gesture: ask again with the next one.
  } finally {
    compass.asking = false;
  }
}

function stopAsking() {
  for (const type of GESTURES) document.removeEventListener(type, askForCompass, true);
}

export function startCompass(onHeading) {
  if (!('DeviceOrientationEvent' in window)) return false;
  stopCompass();
  compass.onHeading = onHeading;
  compass.last = 0;
  window.addEventListener(compassEvent(), onOrientation);
  if (typeof DeviceOrientationEvent.requestPermission === 'function' && !compass.allowed) {
    for (const type of GESTURES) document.addEventListener(type, askForCompass, true);
    askForCompass();
  }

  return true;
}

export function stopCompass() {
  compass.onHeading = null;
  stopAsking();
  window.removeEventListener(compassEvent(), onOrientation);
}

// ---- Attention signal: Web Audio and navigator.vibrate ----

const BEEP_HZ = 1200;
const BEEP_SECONDS = 0.1;
const GAP_SECONDS = 0.1;
const VIBRATION_MS = 400;
let audio = null;

function audioContext() {
  const Context = window.AudioContext ?? window.webkitAudioContext;
  if (!audio && Context) audio = new Context();
  return audio;
}

// Safari keeps audio shut until a gesture, and shuts it again after the app was in the background.
function unlockAudio() {
  const context = audioContext();
  if (context && context.state !== 'running') context.resume().catch(() => {});
}

for (const type of ['pointerdown', 'pointerup', 'touchend', 'click', 'keydown']) {
  document.addEventListener(type, unlockAudio, true);
}

function beep(context, at) {
  const tone = context.createOscillator();
  const gain = context.createGain();
  tone.frequency.value = BEEP_HZ;
  gain.gain.setValueAtTime(0, at);
  gain.gain.linearRampToValueAtTime(0.8, at + 0.01);
  gain.gain.setValueAtTime(0.8, at + BEEP_SECONDS - 0.01);
  gain.gain.linearRampToValueAtTime(0, at + BEEP_SECONDS);
  tone.connect(gain).connect(context.destination);
  tone.start(at);
  tone.stop(at + BEEP_SECONDS);
}

function doubleBeep(context) {
  const at = context.currentTime;
  beep(context, at);
  beep(context, at + BEEP_SECONDS + GAP_SECONDS);
}

export function playSignal() {
  // Chrome refuses, with a console message, to vibrate a page nobody has touched yet.
  if (navigator.userActivation?.hasBeenActive !== false) navigator.vibrate?.(VIBRATION_MS);

  const context = audioContext();
  if (!context) return;
  if (context.state === 'running') {
    doubleBeep(context);
    return;
  }

  // A signal that could only sound much later, at the next tap, is left out.
  const asked = performance.now();
  context.resume().then(() => { if (performance.now() - asked < 1000) doubleBeep(context); }).catch(() => {});
}

// ---- Alarm: the two-tone alarm of the Android app, over and over until it is stopped ----

const ALARM_HZ = [2600, 2000];
const ALARM_TONE_SECONDS = 0.25;
const ALARM_LOOP_SECONDS = 1;
const alarm = { wanted: false, source: null, buffer: null, vibration: null };

function alarmTones(context) {
  if (alarm.buffer) return alarm.buffer;
  const rate = context.sampleRate;
  alarm.buffer = context.createBuffer(1, Math.round(rate * ALARM_LOOP_SECONDS), rate);
  const samples = alarm.buffer.getChannelData(0);
  for (let i = 0; i < samples.length; i++) {
    const second = i / rate;
    const hertz = ALARM_HZ[Math.floor(second / ALARM_TONE_SECONDS)];
    if (hertz) samples[i] = 0.9 * Math.sin(2 * Math.PI * hertz * second);
  }

  return alarm.buffer;
}

// iOS mutes a page's audio on a silent phone, unless the page says that it plays something the user
// asked for. Only the alarm does; the signal above goes on following the ringer switch. Safari has
// this from iOS 16.4 on; before, the alarm is quiet on a silent phone.
function soundOnSilent(on) {
  if (navigator.audioSession) navigator.audioSession.type = on ? 'playback' : 'auto';
}

// In the background it is quiet, as on Android, and goes on when the app comes back.
function tendAlarm() {
  const sounds = alarm.wanted && !document.hidden;
  if (sounds && !alarm.vibration) {
    navigator.vibrate?.(500);
    alarm.vibration = setInterval(() => navigator.vibrate?.(500), 1000);
  } else if (!sounds && alarm.vibration) {
    clearInterval(alarm.vibration);
    alarm.vibration = null;
    navigator.vibrate?.(0);
  }

  const context = sounds ? audioContext() : null;
  if (context && !alarm.source) {
    soundOnSilent(true);
    alarm.source = context.createBufferSource();
    alarm.source.buffer = alarmTones(context);
    alarm.source.loop = true;
    alarm.source.connect(context.destination);
    alarm.source.start();
    // Shut by the browser until the next tap: the source waits, and unlockAudio starts it then.
    unlockAudio();
  } else if (!sounds && alarm.source) {
    alarm.source.stop();
    alarm.source.disconnect();
    alarm.source = null;
    soundOnSilent(false);
  }
}

export function setAlarm(wanted) {
  alarm.wanted = wanted;
  tendAlarm();
}

document.addEventListener('visibilitychange', tendAlarm);

// ---- Screen awake: Screen Wake Lock API ----

const wake = { wanted: false, lock: null, asking: false };

async function lockScreen() {
  if (!wake.wanted || wake.lock || wake.asking || document.hidden || !navigator.wakeLock) return;
  wake.asking = true;
  try {
    const lock = await navigator.wakeLock.request('screen');
    if (wake.wanted) {
      wake.lock = lock;
      lock.addEventListener('release', () => { if (wake.lock === lock) wake.lock = null; });
    } else {
      await lock.release();
    }
  } catch {
    // Refused, such as with a low battery: tried again at the next tap or return to the page.
  } finally {
    wake.asking = false;
  }
}

export function setScreenAwake(wanted) {
  wake.wanted = wanted;
  if (wanted) {
    lockScreen();
  } else if (wake.lock) {
    const lock = wake.lock;
    wake.lock = null;
    lock.release().catch(() => {});
  }
}

document.addEventListener('visibilitychange', lockScreen);
document.addEventListener('pointerup', lockScreen, true);

// ---- Dialler and links ----

export function dial(telUri) {
  if (!telUri.startsWith('tel:')) return false;
  const link = document.createElement('a');
  link.href = telUri;
  link.click();
  return true;
}

export function openLink(url) {
  if (!/^https?:\/\//i.test(url)) return false;
  // With noopener, window.open returns null either way; without a gesture Safari would block it.
  if (navigator.userActivation?.isActive === false) return false;
  window.open(url, '_blank', 'noopener');
  return true;
}

// ---- Screen reader: an aria-live region ----

// Long enough for the next digit of a number being typed, as on Android.
const PAUSE_MS = 700;
const live = document.createElement('div');
live.id = 'fwassist-announcer';
live.setAttribute('aria-live', 'polite');
live.setAttribute('aria-atomic', 'true');
live.style.cssText = 'position:fixed;top:0;left:0;width:1px;height:1px;margin:-1px;padding:0;overflow:hidden;clip:rect(0 0 0 0);clip-path:inset(50%);white-space:nowrap;border:0;';
document.body.append(live);
let waiting;
let writing;

function say(text) {
  clearTimeout(writing);
  live.textContent = '';
  // Set a little later, so the same text again is a change and is read again.
  writing = setTimeout(() => { live.textContent = text; }, 50);
}

export function announce(text, atOnce) {
  if (atOnce) {
    say(text);
    return;
  }

  clearTimeout(waiting);
  waiting = setTimeout(() => say(text), PAUSE_MS);
}

// ---- Keyboard: which one the phone shows ----

// Avalonia types through hidden input elements of this class and leaves their inputmode alone.
// Set on those there are and kept for one made later, so the keyboard is right when it comes up.
let inputMode = 'text';

function applyInputMode() {
  for (const input of document.querySelectorAll('.avalonia-input-element')) {
    if (input.inputMode !== inputMode) input.inputMode = inputMode;
  }
}

// Going from one field to the next, Avalonia hides its input element and shows it again. Hidden,
// the element loses the focus and the phone takes the keyboard away; the focus Avalonia then asks
// for comes too late for iOS, which opens a keyboard only from within a tap, so the keyboard stayed
// away until the user left the fields and tapped one again. The element is therefore kept in the
// page whatever Avalonia sets (style.css), and the focus is taken from it here, a moment after it was hidden
// and only if it was not shown again: that is leaving the fields, and the keyboard goes.
const LEAVE_MS = 150;
const leaving = new WeakMap();

function watchHiding(input) {
  if (leaving.has(input)) return;
  leaving.set(input, null);
  new MutationObserver(() => {
    clearTimeout(leaving.get(input));
    if (input.style.display !== 'none') return;
    leaving.set(input, setTimeout(() => {
      if (input.style.display === 'none' && document.activeElement === input) input.blur();
    }, LEAVE_MS));
  }).observe(input, { attributes: true, attributeFilter: ['style'] });
}

function tendInputs() {
  for (const input of document.querySelectorAll('.avalonia-input-element')) watchHiding(input);
  applyInputMode();
}

// A second guard for the same trouble, as neither cause could be watched on an iPhone: iOS takes
// the focus from the input element when a tap lands on the canvas, and Avalonia, for which the
// next field has the focus by then, does not ask for it again. .NET says when a field was tapped
// (BrowserKeyboard), and for a moment after that the element is given the focus back: at once
// where it loses it, and in the tap's own events, from which iOS lets a keyboard open. Outside that
// moment nothing is forced, so the keyboard's own "Fertig" still closes it.
const WANTED_MS = 700;
let wantedUntil = 0;

function shownInput() {
  return [...document.querySelectorAll('.avalonia-input-element')].find(i => i.style.display !== 'none') ?? null;
}

function giveFocusBack() {
  if (performance.now() > wantedUntil) return;
  const input = shownInput();
  if (input && document.activeElement !== input) input.focus({ preventScroll: true });
}

export function fieldTapped() {
  wantedUntil = performance.now() + WANTED_MS;
  giveFocusBack();
}

for (const type of ['touchend', 'pointerup', 'mouseup', 'click']) document.addEventListener(type, giveFocusBack, true);
document.addEventListener('focusout', event => {
  if (event.target.classList?.contains('avalonia-input-element')) giveFocusBack();
}, true);

new MutationObserver(tendInputs).observe(document.body, { childList: true, subtree: true });
document.addEventListener('focusin', applyInputMode, true);
tendInputs();

export function setInputMode(mode) {
  inputMode = mode;
  applyInputMode();
}

// ---- The app comes to the front ----

/** Calls back now and each time the page can be seen again, as Android's OnResume does. */
export function onFront(callback) {
  callback();
  document.addEventListener('visibilitychange', () => { if (!document.hidden) callback(); });
}

// ---- Settings that could not be read or written: STATUS names them ----

export function settingsProblem(key, problem) {
  globalThis.fwassistPage?.settingsProblem(key, problem);
}

/** Opens the STATUS page over the app. */
export function showStatus() {
  globalThis.fwassistPage?.showStatus();
}
