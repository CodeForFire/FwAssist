'use strict';
// Plan test 9: what the page lets in, what a long press can mark, and the alarm on a silent iPhone.

const test = require('node:test');
const assert = require('node:assert/strict');
const { Phone } = require('./lib/app');

async function started(t, prepare = async () => {}) {
  const phone = new Phone();
  await phone.start();
  t.after(() => phone.dispose());
  const page = await phone.newPage();
  await prepare(page);
  await page.goto(phone.server.url);
  await phone.firstStart(page);
  return page;
}

test('the Content-Security-Policy lets the app run and refuses inline scripts and other addresses', async t => {
  const page = await started(t);
  assert.deepEqual(page.problems.consoleErrors, []);

  const refused = await page.evaluate(async () => {
    const directives = [];
    document.addEventListener('securitypolicyviolation', e => directives.push(e.effectiveDirective));
    const script = document.createElement('script');
    script.textContent = 'globalThis.injected = true;';
    document.body.append(script);
    await fetch('https://example.org/').catch(() => {});
    await new Promise(resolve => setTimeout(resolve, 200));
    return { directives, injected: globalThis.injected === true };
  });
  assert.deepEqual(refused, { directives: ['script-src-elem', 'connect-src'], injected: false });
});

// The effect of a long press shows only on an iPhone; this holds the styles that decide it.
test('the browser can mark the texts of STATUS and of an input, not the app itself', async t => {
  const page = await started(t);
  const styles = await page.evaluate(() => {
    const input = document.querySelector('.avalonia-input-element') ?? document.querySelector('#out').appendChild(document.createElement('input'));
    const of = element => getComputedStyle(element).userSelect;
    return { app: of(document.querySelector('#out canvas')), input: of(input), status: of(document.querySelector('#diag .scroll')) };
  });
  assert.deepEqual(styles, { app: 'none', input: 'text', status: 'text' });
});

// Safari alone has navigator.audioSession. Without 'playback' it mutes the page on a silent phone.
test('the alarm asks to sound on a silent phone, and only while it runs', async t => {
  const page = await started(t, p => p.addInitScript(() => {
    Object.defineProperty(navigator, 'audioSession', { value: { type: 'auto' } });
  }));

  const types = await page.evaluate(async () => {
    const services = await import('./services.js');
    const seen = [];
    const note = () => seen.push(navigator.audioSession.type);
    services.playSignal();
    note();
    services.setAlarm(true);
    services.setAlarm(true);
    note();
    services.setAlarm(false);
    note();
    return seen;
  });
  assert.deepEqual(types, ['auto', 'playback', 'auto']);
});
