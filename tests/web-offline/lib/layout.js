'use strict';
// EVERY CANVAS COORDINATE OF THE SUITE IS HERE. The app is one <canvas>, so the tests tap by
// position. The positions depend on the layout at this viewport: home screen order
// (CompositionRoot.Modules), tile heights, texts, fonts and the settings tabs. When one of those
// changes, take new screenshots (they are written to out/web-offline-shots/) and correct this file.

const viewport = { width: 390, height: 844 };

// Wheel distance from the top of the home screen at which the tiles below stand where listed.
const scrolls = { top: 0, middle: 600, bottom: 5000 };

const helpers = [
  ['Schaummittel', 'top', 153],
  ['Baustoffe im Brand', 'top', 246],
  ['Hydrantenkarte', 'top', 330],
  ['Wasserförderung', 'top', 414],
  ['RTH-Landeplatz', 'top', 550],
  ['Sandsack', 'top', 634],
  ['Schneelast', 'top', 718],
  ['Seilwinde', 'middle', 202],
  ['Motorsäge', 'middle', 286],
  ['Elektro', 'middle', 378],
  ['Gefahrgut-Erstmaßnahmen', 'middle', 523],
  ['Kennzeichnungen', 'middle', 624],
  ['TUIS', 'bottom', 197],
  ['Strahlenschutz', 'bottom', 289],
  ['Dekon-Platz', 'bottom', 381],
  ['Stoppuhr', 'bottom', 526],
  ['Buchstabieralphabet', 'bottom', 610],
  ['ZMZ', 'bottom', 711],
].map(([name, at, y]) => ({ name, scroll: at, tap: [195, y] }));

module.exports = {
  viewport,
  scrolls,
  helpers,
  // "Wichtiger Hinweis" on the first start: the checkbox, then WEITER.
  disclaimerBox: [27, 741],
  disclaimerContinue: [195, 803],
  back: [28, 30],
  // EINSTELLUNGEN at the foot of the home screen, its tab STATUS, and STATUS PRÜFEN on it.
  settings: [325, 812],
  statusTab: [334, 84],
  showStatus: [195, 221],
  // Title bar: "FwAssist" on the home screen, arrow and name on a page.
  titleBar: [0, 6, 320, 43],
  hydrantenTile: [195, 330],
  // Hydrantenkarte without a map: ZU DEN KARTENPAKETEN.
  toMapPacks: [195, 143],
  // Einstellungen, tab KARTEN.
  loadCatalog: [195, 399],
  downloadPack: [102, 513],
  // After the first pack: "Sollen die Kartenpakete aktuell gehalten werden?" NEIN, so that a start
  // asks nothing of the network.
  keepCurrentNo: [280, 289],
  keepCurrentYes: [109, 289],
  loadRoads: [195, 619],
  // [left, top, right, bottom] of the map that no banner or button covers.
  mapArea: [0, 140, 320, 500],
};
