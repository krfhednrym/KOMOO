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
    this.textContent = label;
    this.attributes = { 'aria-label': label };
    this.clicked = 0;
  }
  getAttribute(name) { return this.attributes[name] ?? null; }
  hasAttribute(name) { return Object.hasOwn(this.attributes, name) && this.attributes[name] !== null; }
  closest(selector) { return selector === '[role="menuitemradio"]' ? this : null; }
  click() { this.clicked++; }
}
class FakeDomElement {
  constructor(tag, elements) { this.tagName = tag; this.style = {}; this.listeners = new Map(); this.elements = elements; this.children = []; }
  setAttribute(name, value) { this[name] = value; }
  addEventListener(name, callback) { this.listeners.set(name, callback); }
  attachShadow() { const shadow = { append: child => this.children.push(child) }; return shadow; }
  append(child) { this.children.push(child); }
  remove() { if (this.id) this.elements.delete(this.id); }
}

const localStorage = new FakeStorage();
const sessionStorage = new FakeStorage();
const documentListeners = new Map();
const webviewListeners = new Map();
const postedMessages = [];
let timerCallback = null;
const rewardButton = new FakeElement('Claim Reward');
const video = { isConnected: true, readyState: 1, currentTime: 0, duration: 300, volume: 1, playbackRate: 1, seekable: { length: 1, end() { return 300; } }, addEventListener() {} };
const location = { hostname: 'kick.com', pathname: '/channel-a' };
const domElements = new Map();
const body = { append(element) { if (element.id) domElements.set(element.id, element); } };
const window = {
  localStorage, sessionStorage, location,
  addEventListener() {},
  chrome: { webview: {
    addEventListener(name, callback) { webviewListeners.set(name, callback); },
    postMessage(raw) { postedMessages.push(JSON.parse(raw)); }
  } }
};
window.top = window;
const document = {
  visibilityState: 'visible',
  body, documentElement: body,
  addEventListener(name, callback) { documentListeners.set(name, callback); },
  getElementById(id) { return domElements.get(id) || null; },
  createElement(tag) { return new FakeDomElement(tag, domElements); },
  querySelector(selector) { return selector === 'video' && location.pathname.includes('/videos/') ? video : null; },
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
  window, document, location, history, localStorage, sessionStorage, Storage: FakeStorage, HTMLElement: FakeElement,
  setInterval(callback) { timerCallback = callback; return 1; },
  clearInterval() {}, setTimeout() { return 1; }, queueMicrotask(callback) { callback(); },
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

// Returning to channel-a restores only that channel's saved preference.
history.pushState({}, '', '/channel-a');
assert.equal(sessionStorage.getItem('stream_quality'), '1080');
click({ isTrusted: false, target: new FakeElement('480p') });
assert.equal(localStorage.getItem('komoo_kick_quality_v1:channel-a'), '1080',
  'synthetic page clicks must not overwrite a trusted user preference');

// Selecting Auto hands control back to Kick on channel-b.
history.pushState({}, '', '/channel-b');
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
assert.ok(localStorage.getItem('__komooKickRewardOpenedDay'));
assert.equal(sessionStorage.getItem('__komooKickRewardOpenedDay'), null);

// VOD position, volume and playback rate are restored through the WebView2 bridge.
history.pushState({}, '', '/channel-b/videos/vod-123');
timerCallback();
assert.ok(postedMessages.some(message => message.type === 'ready' && message.vodId === 'vod-123'));
webviewMessage({ data: {
  type: 'restore', channel: 'channel-b', vodId: 'vod-123',
  currentTime: 90, volume: 0.8, playbackRate: 1.25
} });
assert.equal(video.currentTime, 90);
assert.equal(video.volume, 0.8);
assert.equal(video.playbackRate, 1.25);
document.visibilityState = 'hidden';
documentListeners.get('visibilitychange')();
const savedState = postedMessages.filter(message => message.type === 'state').at(-1);
assert.equal(savedState.currentTime, 90);
assert.equal(savedState.volume, 0.8);
assert.equal(savedState.playbackRate, 1.25);
const undoHost = document.getElementById('__komooKickResumeUndo');
assert.ok(undoHost, 'automatic VOD resume exposes an Undo affordance');
assert.match(undoHost.children[0].textContent, /Undo/);
undoHost.children[0].listeners.get('click')();
assert.equal(video.currentTime, 0, 'Undo returns to the previous VOD position');
assert.equal(document.getElementById('__komooKickResumeUndo'), null, 'Undo dismisses its affordance');

console.log('PASS Kick playback memory: per-channel quality, VOD restore/Undo, local state save, Auto, and one-shot reward dialog');
