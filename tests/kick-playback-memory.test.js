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
    this.style = { cssText: '' };
    this.children = [];
    this.listeners = new Map();
    this.isConnected = true;
  }
  getAttribute(name) { return this.attributes[name] ?? null; }
  hasAttribute(name) { return Object.hasOwn(this.attributes, name) && this.attributes[name] !== null; }
  setAttribute(name, value) { this.attributes[name] = String(value); }
  closest(selector) { return selector === '[role="menuitemradio"]' ? this : null; }
  attachShadow() { this.shadow = new FakeElement(); return this.shadow; }
  append(element) { this.children.push(element); }
  addEventListener(name, callback) { this.listeners.set(name, callback); }
  remove() { this.isConnected = false; }
  click() { this.clicked++; this.listeners.get('click')?.({}); }
}

const localStorage = new FakeStorage();
const sessionStorage = new FakeStorage();
const documentListeners = new Map();
const webviewListeners = new Map();
const postedMessages = [];
let timerCallback = null;
const rewardButton = new FakeElement('Claim Reward');
const rewardDialog = new FakeElement('Daily Rewards');
const claimInsideDialog = new FakeElement('Claim Reward');
let rewardDialogVisible = false;
const video = { isConnected: true, readyState: 1, currentTime: 0, duration: 300, volume: 1, playbackRate: 1, seekable: { length: 1, end() { return 300; } }, addEventListener() {} };
const location = { hostname: 'kick.com', pathname: '/channel-a' };
const window = {
  localStorage, sessionStorage, location,
  addEventListener() {},
  chrome: { webview: {
    addEventListener(name, callback) { webviewListeners.set(name, callback); },
    postMessage(raw) { postedMessages.push(JSON.parse(raw)); }
  } }
};
window.top = window;
const body = new FakeElement();
const document = {
  visibilityState: 'visible',
  body,
  documentElement: body,
  addEventListener(name, callback) { documentListeners.set(name, callback); },
  getElementById(id) { return body.children.find(element => element.id === id && element.isConnected) || null; },
  createElement() { return new FakeElement(); },
  querySelector(selector) { return selector === 'video' && location.pathname.includes('/videos/') ? video : null; },
  querySelectorAll(selector) {
    if (selector === '[role="dialog"]') return rewardDialogVisible ? [rewardDialog] : [];
    if (selector === 'button,[role="button"]') return rewardDialogVisible ? [claimInsideDialog, rewardButton] : [rewardButton];
    return [];
  }
};
const history = {
  pushState(_state, _title, path) { if (path) location.pathname = path; },
  replaceState(_state, _title, path) { if (path) location.pathname = path; }
};
const sandbox = {
  window, document, location, history, localStorage, sessionStorage, Storage: FakeStorage, HTMLElement: FakeElement,
  setTimeout() { return 2; },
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

// A dialog that is already open counts as today's opening: nothing gets clicked.
// A fresh page (new context) is needed because the first one already opened it.
localStorage.removeItem('__komooKickRewardOpenedDay');
rewardDialogVisible = true;
const clicksBefore = rewardButton.clicked;
const secondWebview = new Map();
const secondWindow = { localStorage, sessionStorage, location, addEventListener() {},
  chrome: { webview: { addEventListener(name, callback) { secondWebview.set(name, callback); }, postMessage() {} } } };
secondWindow.top = secondWindow;
class SecondStorage extends FakeStorage {}
vm.runInNewContext(script, { ...sandbox, window: secondWindow, Storage: SecondStorage, document: { ...document, addEventListener() {} },
  history: { pushState() {}, replaceState() {} }, setInterval() { return 3; } }, { timeout: 1000 });
secondWebview.get('message')({ data: { type: 'config', monitorEnabled: true } });
assert.equal(rewardButton.clicked, clicksBefore, 'an already-open reward dialog is not clicked again');
assert.equal(claimInsideDialog.clicked, 0, 'the in-dialog Claim action is never automated');
assert.ok(localStorage.getItem('__komooKickRewardOpenedDay'));
rewardDialogVisible = false;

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
const undoHost = body.children.find(element => element.id === '__komooKickResumeUndo');
assert.ok(undoHost, 'automatic VOD resume displays an Undo control');
const undoButton = undoHost.shadow.children[0];
assert.match(undoButton.textContent, /Undo/);
undoButton.click();
assert.equal(video.currentTime, 0, 'Undo restores the pre-resume playhead');
document.visibilityState = 'hidden';
documentListeners.get('visibilitychange')();
const savedState = postedMessages.filter(message => message.type === 'state').at(-1);
assert.equal(savedState.currentTime, 0, 'state saved after Undo reflects the restored playhead');
assert.equal(savedState.volume, 0.8);
assert.equal(savedState.playbackRate, 1.25);

console.log('PASS Kick playback memory: per-channel quality, VOD restore, local state save, Auto, and one-shot reward dialog');
