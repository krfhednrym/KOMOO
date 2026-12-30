const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');

const sourcePath = process.argv[2];
assert.ok(sourcePath, 'expected the extracted Kick playback script path');
const script = fs.readFileSync(sourcePath, 'utf8');

class FakeStorage {
  constructor() { this.values = new Map(); }
  getItem(key) { return this.values.has(String(key)) ? this.values.get(String(key)) : null; }
  setItem(key, value) { this.values.set(String(key), String(value)); }
  removeItem(key) { this.values.delete(String(key)); }
}
class FakeElement {
  constructor(label = '') {
    this.innerText = label;
    this.attributes = { 'aria-label': label };
    this.clicked = 0;
  }
  getAttribute(name) { return this.attributes[name] ?? null; }
  hasAttribute(name) { return Object.hasOwn(this.attributes, name) && this.attributes[name] !== null; }
  closest(selector) { return selector === '[role="menuitemradio"]' ? this : null; }
  click() { this.clicked++; }
}

const localStorage = new FakeStorage();
const sessionStorage = new FakeStorage();
const documentListeners = new Map();
const webviewListeners = new Map();
let timerCallback = null;
const rewardButton = new FakeElement('Claim Reward');
const location = { hostname: 'kick.com', pathname: '/channel-a' };
const window = {
  localStorage, sessionStorage, location,
  addEventListener() {},
  chrome: { webview: {
    addEventListener(name, callback) { webviewListeners.set(name, callback); },
    postMessage() {}
  } }
};
window.top = window;
const document = {
  visibilityState: 'visible',
  addEventListener(name, callback) { documentListeners.set(name, callback); },
  querySelector() { return null; },
  querySelectorAll(selector) {
    if (selector === 'button,[role="button"]') return [rewardButton];
    return [];
  }
};
const history = {
  pushState(_state, _title, path) { if (path) location.pathname = path; },
  replaceState(_state, _title, path) { if (path) location.pathname = path; }
};
const sandbox = {
  window, document, location, history, Storage: FakeStorage, HTMLElement: FakeElement,
  setInterval(callback) { timerCallback = callback; return 1; },
  clearInterval() {}, queueMicrotask(callback) { callback(); },
  console, Date, JSON, Math, Number, String, RegExp, Array, Object, Set
};
vm.runInNewContext(script, sandbox, { timeout: 1000 });

const click = documentListeners.get('click');
assert.equal(typeof click, 'function', 'quality menu listener installed');
click({ isTrusted: true, target: new FakeElement('1080p60') });
assert.equal(localStorage.getItem('komoo_kick_quality_v1:channel-a'), '1080');
assert.equal(sessionStorage.getItem('stream_quality'), '1080');

// Kick clears its native key when a new stream starts; the saved choice is restored.
sessionStorage.setItem('stream_quality', '');
assert.equal(sessionStorage.getItem('stream_quality'), '1080');
sessionStorage.removeItem('stream_quality');
assert.equal(sessionStorage.getItem('stream_quality'), '1080');

// A different channel does not inherit the previous channel's resolution.
history.pushState({}, '', '/channel-b');
assert.equal(sessionStorage.getItem('stream_quality'), null);
click({ isTrusted: true, target: new FakeElement('720p60') });
assert.equal(localStorage.getItem('komoo_kick_quality_v1:channel-b'), '720');
assert.equal(sessionStorage.getItem('stream_quality'), '720');

// Selecting Auto hands control back to Kick.
click({ isTrusted: true, target: new FakeElement('Auto') });
assert.equal(localStorage.getItem('komoo_kick_quality_v1:channel-b'), 'auto');
assert.equal(sessionStorage.getItem('stream_quality'), null);

// Background tabs stay quiet until the host enables the monitor for the active tab.
const webviewMessage = webviewListeners.get('message');
assert.equal(typeof webviewMessage, 'function', 'WebView2 configuration listener installed');
webviewMessage({ data: { type: 'config', monitorEnabled: false } });
timerCallback();
assert.equal(rewardButton.clicked, 0);
webviewMessage({ data: { type: 'config', monitorEnabled: true } });
timerCallback();
assert.equal(rewardButton.clicked, 1, 'native Claim Reward button opens once');
timerCallback();
assert.equal(rewardButton.clicked, 1, 'reward dialog does not repeatedly reopen');
assert.ok(sessionStorage.getItem('__komooKickRewardOpenedDay'));

console.log('PASS Kick playback memory: per-channel quality, native clear recovery, Auto, and one-shot reward dialog');
