using System.IO;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Web.WebView2.Core;

namespace Komoo.App;

/// <summary>
/// Stores only local Kick playback preferences. It deliberately never stores page URLs,
/// cookies, chat messages, or authentication data.
/// </summary>
internal sealed class KickPlaybackMemory
{
    private readonly string _path;
    private readonly object _gate = new();
    private readonly JsonSerializerOptions _json = new() { WriteIndented = true };
    private State _state;

    public event Action<string>? Diagnostic;

    public KickPlaybackMemory(string dataFolder)
    {
        var root = Path.Combine(dataFolder, "kick-monitor");
        Directory.CreateDirectory(root);
        _path = Path.Combine(root, "playback-memory.json");
        _state = Load();
    }

    public async Task InstallAsync(CoreWebView2 core)
    {
        await core.AddScriptToExecuteOnDocumentCreatedAsync(DocumentCreatedScript);
        core.WebMessageReceived += (_, e) => HandleMessage(core, e);
    }

    public void SetMonitorEnabled(CoreWebView2 core, bool enabled)
    {
        if (!Uri.TryCreate(core.Source, UriKind.Absolute, out var source)
            || !(source.Host.Equals("kick.com", StringComparison.OrdinalIgnoreCase)
                || source.Host.EndsWith(".kick.com", StringComparison.OrdinalIgnoreCase)))
            return;
        try { core.PostWebMessageAsJson(JsonSerializer.Serialize(new { type = "config", monitorEnabled = enabled })); }
        catch (Exception e) when (e is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            Diagnostic?.Invoke($"Could not update Kick Monitor state: {e.Message}");
        }
    }


    private void HandleMessage(CoreWebView2 core, CoreWebView2WebMessageReceivedEventArgs e)
    {
        if (!Uri.TryCreate(e.Source, UriKind.Absolute, out var source)
            || !(source.Host.Equals("kick.com", StringComparison.OrdinalIgnoreCase)
                || source.Host.EndsWith(".kick.com", StringComparison.OrdinalIgnoreCase)))
            return;

        string raw;
        try { raw = e.TryGetWebMessageAsString(); }
        catch (InvalidOperationException) { return; }

        Message? message;
        try { message = JsonSerializer.Deserialize<Message>(raw); }
        catch (JsonException) { return; }
        if (message is null || message.Source != "komoo-kick-playback"
            || !IsSafeKey(message.Channel) || (message.VodId is not null && !IsSafeKey(message.VodId)))
            return;

        if (message.Type == "ready")
        {
            var saved = Read(message.Channel, message.VodId);
            var restore = JsonSerializer.Serialize(new
            {
                type = "restore",
                channel = message.Channel,
                vodId = message.VodId,
                volume = saved.Volume,
                currentTime = saved.CurrentTime,
                playbackRate = saved.PlaybackRate,
                qualityHeight = saved.QualityHeight
            });
            try { core.PostWebMessageAsJson(restore); }
            catch (Exception ex) when (e is InvalidOperationException or System.Runtime.InteropServices.COMException)
            {
                Diagnostic?.Invoke($"Could not restore Kick playback state: {ex.Message}");
            }
            return;
        }

        if (message.Type == "quality")
        {
            if (message.QualityHeight is null)
            {
                SaveQuality(message.Channel, null);
                return;
            }
            if (message.QualityHeight is >= 144 and <= 4320)
                SaveQuality(message.Channel, message.QualityHeight);
            return;
        }

        if (message.Type != "state" || message.Volume is null
            || !double.IsFinite(message.Volume.Value) || message.Volume is < 0 or > 1)
            return;

        var currentTime = message.CurrentTime;
        if (message.VodId is not null
            && (currentTime is null || !double.IsFinite(currentTime.Value) || currentTime < 0 || currentTime > 60 * 60 * 24 * 30))
            currentTime = null;

        var playbackRate = message.PlaybackRate;
        if (playbackRate is null || !double.IsFinite(playbackRate.Value) || playbackRate < 0.25 || playbackRate > 4)
            playbackRate = 1;

        try { Save(message.Channel, message.VodId, message.Volume.Value, currentTime, playbackRate.Value); }
        catch (Exception ex) when (e is IOException or UnauthorizedAccessException)
        {
            Diagnostic?.Invoke($"Could not persist local Kick playback state: {ex.Message}");
        }
    }

    private (double? Volume, double? CurrentTime, double? PlaybackRate, int? QualityHeight) Read(string channel, string? vodId)
    {
        lock (_gate)
        {
            _state.Channels.TryGetValue(channel, out var channelState);
            VodState? vodState = null;
            if (vodId is not null)
                _state.Vods.TryGetValue(Key(channel, vodId), out vodState);
            return (channelState?.Volume, vodState?.CurrentTime, vodState?.PlaybackRate, channelState?.QualityHeight);
        }
    }

    private void SaveQuality(string channel, int? qualityHeight)
    {
        lock (_gate)
        {
            if (!_state.Channels.TryGetValue(channel, out var channelState))
                _state.Channels[channel] = channelState = new ChannelState();
            channelState.QualityHeight = qualityHeight;
            Persist();
        }
    }

    private void Save(string channel, string? vodId, double volume, double? currentTime, double playbackRate)
    {
        lock (_gate)
        {
            if (!_state.Channels.TryGetValue(channel, out var channelState))
                _state.Channels[channel] = channelState = new ChannelState();
            channelState.Volume = volume;
            if (vodId is not null && currentTime is not null)
            {
                var key = Key(channel, vodId);
                if (!_state.Vods.TryGetValue(key, out var vod))
                    _state.Vods[key] = vod = new VodState();
                vod.CurrentTime = currentTime;
                vod.PlaybackRate = playbackRate;
            }
            Persist();
        }
    }

    private State Load()
    {
        if (!File.Exists(_path)) return new State();
        try
        {
            var loaded = JsonSerializer.Deserialize<State>(File.ReadAllText(_path), _json);
            if (loaded is null || loaded.Channels is null || loaded.Vods is null)
                throw new JsonException("Kick playback-memory file has an invalid shape.");
            return loaded;
        }
        catch (JsonException)
        {
            // Preserve a damaged file for diagnosis; never overwrite the only copy silently.
            var backup = _path + "." + DateTime.UtcNow.Ticks + ".broken";
            File.Copy(_path, backup);
            return new State();
        }
    }

    private void Persist()
    {
        var temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(_state, _json));
            File.Move(temp, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temp)) File.Delete(temp);
        }
    }

    private static bool IsSafeKey(string value) =>
        !string.IsNullOrWhiteSpace(value) && value.Length <= 128
        && Regex.IsMatch(value, "^[a-zA-Z0-9_-]+$", RegexOptions.CultureInvariant);

    private static string Key(string channel, string vodId) => channel + "/" + vodId;

    private sealed class State
    {
        public State() { }
        public Dictionary<string, ChannelState> Channels { get; set; } = new(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, VodState> Vods { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class ChannelState { public ChannelState() { } public double? Volume { get; set; } public int? QualityHeight { get; set; } }
    private sealed class VodState { public VodState() { } public double? CurrentTime { get; set; } public double? PlaybackRate { get; set; } }

    private sealed class Message
    {
        public Message() { }
        public string Source { get; set; } = "";
        public string Type { get; set; } = "";
        public string Channel { get; set; } = "";
        public string? VodId { get; set; }
        public double? CurrentTime { get; set; }
        public double? Volume { get; set; }
        public double? PlaybackRate { get; set; }
        public int? QualityHeight { get; set; }
    }

    private const string DocumentCreatedScript = """
    (() => {
      if (window.top !== window || !window.chrome?.webview) return;
      const host = location.hostname.toLowerCase();
      if (host !== 'kick.com' && !host.endsWith('.kick.com')) return;
      if (window.__komooKickPlaybackMemory) return;
      window.__komooKickPlaybackMemory = true;

      const context = () => {
        const parts = location.pathname.split('/').filter(Boolean);
        const channel = (parts[0] || '').toLowerCase();
        const match = location.pathname.match(/\/(?:video|videos)\/([a-zA-Z0-9_-]{1,128})(?:\/|$)/i);
        const vodId = match ? match[1] : null;
        const reserved = new Set(['categories', 'browse', 'following', 'search', 'clips', 'videos', 'video', 'dashboard', 'settings', 'subscriptions', 'events', 'rewards', 'drops']);
        const isChannelPage = parts.length === 1 && !reserved.has(channel);
        return (vodId || isChannelPage) ? { channel, vodId } : { channel: '', vodId: null };
      };

      // Quality memory follows Kick's own storage contract: stream_quality is a
      // plain resolution height ("1080", "720", ...). The preference is saved
      // per channel in this WebView2 profile, which KOMOO places under its data folder.
      // Adapted from the MIT-licensed Quality Lock for Kick storage-layer approach;
      // no Kick cookies, private APIs, or player-store prototype hooks are used.
      const kickQualityKey = 'stream_quality';
      const qualityPreferencePrefix = 'komoo_kick_quality_v1:';
      const storageGetItem = Storage.prototype.getItem;
      const storageSetItem = Storage.prototype.setItem;
      const storageRemoveItem = Storage.prototype.removeItem;
      let localStorageRef = null, sessionStorageRef = null;
      try { localStorageRef = window.localStorage; sessionStorageRef = window.sessionStorage; } catch (e) {}
      let qualityChannel = '';
      let activeQualityPreference = null;

      const applyChannelQualityPreference = () => {
        const channel = context().channel;
        if (channel === qualityChannel) return;
        qualityChannel = channel;
        activeQualityPreference = null;
        if (!channel || !localStorageRef || !sessionStorageRef) return;
        try {
          const saved = storageGetItem.call(localStorageRef, qualityPreferencePrefix + channel);
          if (saved === 'auto' || /^\d{3,4}$/.test(saved || '')) activeQualityPreference = saved;
          if (activeQualityPreference && activeQualityPreference !== 'auto')
            storageSetItem.call(sessionStorageRef, kickQualityKey, activeQualityPreference);
          else
            storageRemoveItem.call(sessionStorageRef, kickQualityKey);
        } catch (e) {}
      };

      Storage.prototype.setItem = function (key, value) {
        if (key === kickQualityKey && this === sessionStorageRef
            && String(value) === '' && activeQualityPreference && activeQualityPreference !== 'auto')
          value = activeQualityPreference;
        return storageSetItem.call(this, key, value);
      };
      Storage.prototype.removeItem = function (key) {
        if (key === kickQualityKey && this === sessionStorageRef
            && activeQualityPreference && activeQualityPreference !== 'auto')
          return storageSetItem.call(this, key, activeQualityPreference);
        return storageRemoveItem.call(this, key);
      };

      document.addEventListener('click', event => {
        if (!event.isTrusted || !localStorageRef || !sessionStorageRef) return;
        const item = event.target && event.target.closest && event.target.closest('[role="menuitemradio"]');
        if (!item) return;
        const channel = context().channel;
        if (!channel) return;
        const label = (item.textContent || '').trim();
        const match = label.match(/^(\d{3,4})p/i);
        const preference = match ? match[1] : (/^auto$/i.test(label) ? 'auto' : null);
        if (!preference) return;
        activeQualityPreference = preference;
        qualityChannel = channel;
        try {
          storageSetItem.call(localStorageRef, qualityPreferencePrefix + channel, preference);
          if (preference === 'auto') storageRemoveItem.call(sessionStorageRef, kickQualityKey);
          else storageSetItem.call(sessionStorageRef, kickQualityKey, preference);
        } catch (e) {}
      }, true);

      try {
        const originalPushState = history.pushState;
        const originalReplaceState = history.replaceState;
        history.pushState = function () {
          const result = originalPushState.apply(this, arguments);
          queueMicrotask(applyChannelQualityPreference);
          return result;
        };
        history.replaceState = function () {
          const result = originalReplaceState.apply(this, arguments);
          queueMicrotask(applyChannelQualityPreference);
          return result;
        };
        window.addEventListener('popstate', applyChannelQualityPreference);
  
      } catch (e) {}
      applyChannelQualityPreference();

      let announced = '';
      let restored = '';
      let lastSaved = 0;
      let pendingRestore = null;
      let monitorEnabled = false;
      let rewardAutoOpened = false;

      const rewardDialogOpen = () => {
        return [...document.querySelectorAll('[role="dialog"]')].some(dialog =>
          /claim your reward|daily rewards/i.test((dialog.innerText || '').trim())
        );
      };
      const maybeOpenReward = () => {
        if (!monitorEnabled || rewardAutoOpened || document.visibilityState === 'hidden') return;
        const day = new Date().toISOString().slice(0, 10);
        // localStorage is shared by Kick tabs in this WebView2 profile and survives restarts.
        try { if (localStorage.getItem('__komooKickRewardOpenedDay') === day) return; } catch (e) {}
        if (rewardDialogOpen()) {
          rewardAutoOpened = true;
          try { localStorage.setItem('__komooKickRewardOpenedDay', day); } catch (e) {}
          return;
        }
        const button = [...document.querySelectorAll('button,[role="button"]')].find(element => {
          if (!(element instanceof HTMLElement) || element.hasAttribute('disabled')
              || element.getAttribute('aria-disabled') === 'true') return false;
          return [element.getAttribute('aria-label'), element.getAttribute('title'), element.innerText]
            .filter(Boolean).some(label => /^claim reward$/i.test(label.replace(/\s+/g, ' ').trim()));
        });
        if (!button) return;
        // Kick's own top-bar Claim Reward button opens the reward dialog.
        // Never press the Claim button inside the dialog: claiming remains the user's action.
        button.click();
        rewardAutoOpened = true;
        try { localStorage.setItem('__komooKickRewardOpenedDay', day); } catch (e) {}
      };

      const send = (type) => {
        const c = context();
        const video = document.querySelector('video');
        if (!c.channel || !video) return;
        window.chrome.webview.postMessage(JSON.stringify({
          source: 'komoo-kick-playback',
          type,
          channel: c.channel,
          vodId: c.vodId,
          currentTime: c.vodId && Number.isFinite(video.currentTime) ? video.currentTime : null,
          volume: Number.isFinite(video.volume) ? video.volume : 1,
          playbackRate: Number.isFinite(video.playbackRate) ? video.playbackRate : 1
        }));
      };

      const showResumeUndo = (video, previousTime, resumedTime) => {
        document.getElementById('__komooKickResumeUndo')?.remove();
        const host = document.createElement('div');
        host.id = '__komooKickResumeUndo';
        const shadow = host.attachShadow({ mode: 'closed' });
        const button = document.createElement('button');
        const formatTime = seconds => {
          const value = Math.max(0, Math.floor(seconds));
          return Math.floor(value / 60) + ':' + String(value % 60).padStart(2, '0');
        };
        button.textContent = 'Resumed at ' + formatTime(resumedTime) + ' · Undo';
        button.setAttribute('aria-label', 'Undo automatic VOD resume');
        button.style.cssText = 'all:initial;display:block;padding:10px 14px;border-radius:8px;background:#182536;color:#fff;border:1px solid #38bdf8;font:13px/1.4 system-ui,sans-serif;box-shadow:0 4px 18px #0008;cursor:pointer';
        button.addEventListener('click', () => {
          if (video.isConnected && Number.isFinite(previousTime)) video.currentTime = previousTime;
          host.remove();
        }, { once: true });
        shadow.append(button);
        host.style.cssText = 'all:initial;position:fixed;right:20px;bottom:84px;z-index:2147483647;direction:ltr';
        (document.body || document.documentElement).append(host);
        setTimeout(() => host.remove(), 10000);
      };

      const applyRestore = () => {
        if (!pendingRestore) return;
        const video = document.querySelector('video');
        if (!video || video.readyState < 1) return;
        const c = context();
        if (pendingRestore.channel !== c.channel || pendingRestore.vodId !== c.vodId) return;
        const key = c.channel + '/' + (c.vodId || 'live');
        if (restored === key) return;
        if (typeof pendingRestore.volume === 'number')
          video.volume = Math.max(0, Math.min(1, pendingRestore.volume));
        if (typeof pendingRestore.playbackRate === 'number')
          video.playbackRate = Math.max(0.25, Math.min(4, pendingRestore.playbackRate));
        if (c.vodId && typeof pendingRestore.currentTime === 'number'
            && Number.isFinite(video.duration) && video.duration > 0) {
          const target = Math.max(0, Math.min(video.duration - 1, pendingRestore.currentTime));
          if (target > 3 && Math.abs(video.currentTime - target) > 3) {
            const previousTime = video.currentTime;
            video.currentTime = target;
            showResumeUndo(video, previousTime, target);
          }
        }
        restored = key;
        pendingRestore = null;
      };

      window.chrome.webview.addEventListener('message', event => {
        const data = event.data;
        if (!data) return;
        if (data.type === 'config') {
          monitorEnabled = data.monitorEnabled === true;
          maybeOpenReward();
          return;
        }
        if (data.type !== 'restore') return;
        pendingRestore = data;
        applyRestore();
      });

      const announce = () => {
        applyChannelQualityPreference();
        maybeOpenReward();
        const c = context();
        if (!c.channel || !document.querySelector('video')) return;
        const key = c.channel + '/' + (c.vodId || 'live');
        if (key !== announced) {
          announced = key;
          restored = '';
          send('ready');
        }
        applyRestore();
      };

      // A small fixed poll avoids observing Kick's very chatty DOM subtree.
      // Route/video/reward changes are picked up within 1.5 seconds.
      const timer = setInterval(() => {
        announce();
        const now = Date.now();
        if (now - lastSaved >= 8000) {
          lastSaved = now;
          send('state');
        }
      }, 1500);
      document.addEventListener('visibilitychange', () => {
        if (document.visibilityState === 'hidden') send('state');
      });
      window.addEventListener('pagehide', () => {
        send('state');
        clearInterval(timer);
      });
      announce();
    })();
    """;
}
