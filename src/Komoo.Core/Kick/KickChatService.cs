using PusherClient;

namespace Komoo.Core.Kick;

/// <summary>
/// Anonymous, read-only connection to a public Kick chatroom using its public Pusher channels.
/// No Kick login, cookies, chat sending, or moderation actions are used.
/// Events are raised on the transport callback thread; WPF consumers must marshal to the UI dispatcher.
/// </summary>
public sealed class KickChatService : IAsyncDisposable
{
    private const string PusherApplicationKey = "34bf7a0ff419a2a775b9";
    private const string PusherCluster = "us2";
    private const int MaxRememberedMessageIds = 2_000;
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan SubscriptionTimeout = TimeSpan.FromSeconds(15);

    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _seenGate = new();
    private readonly HashSet<string> _seenMessageIds = new(StringComparer.Ordinal);
    private readonly Queue<string> _seenMessageOrder = new();
    private Pusher? _pusher;
    private IReadOnlyList<Channel>? _channels;
    private int? _chatroomId;
    private bool _disposed;

    public bool IsConnected => _pusher?.State == ConnectionState.Connected;
    public bool IsSubscribed => IsConnected && _channels is { Count: > 0 } && _channels.All(channel => channel.IsSubscribed);
    public int? ConnectedChatroomId => _chatroomId;

    public event Action<KickChatMessage>? MessageReceived;
    public event Action<string>? MessageDeleted;
    public event Action<bool>? ConnectionChanged;
    public event Action<Exception>? ErrorOccurred;

    public async Task ConnectAsync(int chatroomId, CancellationToken cancellationToken = default)
    {
        if (chatroomId <= 0) throw new ArgumentOutOfRangeException(nameof(chatroomId));

        await _gate.WaitAsync(cancellationToken);
        try
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            if (_chatroomId == chatroomId && IsSubscribed) return;

            await DisconnectCoreAsync();

            var pusher = new Pusher(PusherApplicationKey, new PusherOptions
            {
                Cluster = PusherCluster,
                Encrypted = true,
                ClientTimeout = ConnectTimeout
            });
            pusher.BindAll(HandlePusherEvent);
            pusher.ConnectionStateChanged += HandleConnectionStateChanged;
            pusher.Error += HandlePusherError;

            try
            {
                // Kick currently publishes chat events on these public channel variants.
                // Subscribe before ConnectAsync; PusherClient queues subscriptions until connected.
                var channels = new List<Channel>();
                foreach (var channelName in GetChatroomChannels(chatroomId))
                    channels.Add(await pusher.SubscribeAsync(channelName));

                cancellationToken.ThrowIfCancellationRequested();
                _pusher = pusher;
                _channels = channels;
                _chatroomId = chatroomId;
                await pusher.ConnectAsync().WaitAsync(ConnectTimeout, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                await WaitForSubscriptionsAsync(channels, cancellationToken);

                if (pusher.State == ConnectionState.Connected)
                    RaiseConnectionChanged(true);
            }
            catch
            {
                if (ReferenceEquals(_pusher, pusher))
                {
                    _pusher = null;
                    _channels = null;
                    _chatroomId = null;
                }
                Detach(pusher);
                try { await pusher.DisconnectAsync(); }
                catch (Exception exception) { RaiseError(exception); }
                throw;
            }
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (!_disposed) await DisconnectCoreAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task DisconnectCoreAsync()
    {
        var pusher = _pusher;
        _pusher = null;
        _channels = null;
        _chatroomId = null;
        if (pusher is null) return;

        Detach(pusher);
        try { await pusher.DisconnectAsync(); }
        catch (Exception exception) { RaiseError(exception); }
        RaiseConnectionChanged(false);
    }

    private static async Task WaitForSubscriptionsAsync(
        IReadOnlyCollection<Channel> channels,
        CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + SubscriptionTimeout;
        while (channels.Any(channel => !channel.IsSubscribed))
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DateTimeOffset.UtcNow >= deadline)
                throw new TimeoutException("Kick Pusher connected, but the chatroom channels did not confirm subscription.");
            await Task.Delay(TimeSpan.FromMilliseconds(100), cancellationToken);
        }
    }

    private static IEnumerable<string> GetChatroomChannels(int chatroomId)
    {
        yield return $"chatroom_{chatroomId}";
        yield return $"chatrooms.{chatroomId}";
        yield return $"chatrooms.{chatroomId}.v2";
    }

    private void HandlePusherEvent(string eventName, PusherEvent eventData)
    {
        try
        {
            var json = eventData.Data?.ToString();
            if (string.IsNullOrWhiteSpace(json)) return;

            if (eventName == "App\\Events\\ChatMessageEvent")
            {
                var message = KickChatMessageParser.ParseMessage(json);
                if (message is not null && RememberMessageId(message.Id))
                    RaiseMessage(message);
            }
            else if (eventName == "App\\Events\\MessageDeletedEvent")
            {
                var messageId = KickChatMessageParser.ParseDeletedMessageId(json);
                if (!string.IsNullOrWhiteSpace(messageId))
                    RaiseMessageDeleted(messageId);
            }
        }
        catch (Exception exception)
        {
            RaiseError(exception);
        }
    }

    private bool RememberMessageId(string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId)) return true;

        lock (_seenGate)
        {
            if (!_seenMessageIds.Add(messageId)) return false;
            _seenMessageOrder.Enqueue(messageId);
            while (_seenMessageOrder.Count > MaxRememberedMessageIds)
                _seenMessageIds.Remove(_seenMessageOrder.Dequeue());
            return true;
        }
    }

    private void HandleConnectionStateChanged(object sender, ConnectionState state) =>
        RaiseConnectionChanged(state == ConnectionState.Connected);

    private void HandlePusherError(object sender, PusherException exception) =>
        RaiseError(exception);

    private void Detach(Pusher pusher)
    {
        pusher.ConnectionStateChanged -= HandleConnectionStateChanged;
        pusher.Error -= HandlePusherError;
        pusher.UnbindAll();
    }

    private void RaiseMessage(KickChatMessage message)
    {
        try { MessageReceived?.Invoke(message); }
        catch (Exception exception) { RaiseError(exception); }
    }

    private void RaiseMessageDeleted(string messageId)
    {
        try { MessageDeleted?.Invoke(messageId); }
        catch (Exception exception) { RaiseError(exception); }
    }

    private void RaiseConnectionChanged(bool connected)
    {
        try { ConnectionChanged?.Invoke(connected); }
        catch (Exception exception) { RaiseError(exception); }
    }

    private void RaiseError(Exception exception)
    {
        try { ErrorOccurred?.Invoke(exception); }
        catch { /* A diagnostic subscriber must not break the Pusher event loop. */ }
    }

    public async ValueTask DisposeAsync()
    {
        await _gate.WaitAsync();
        try
        {
            if (_disposed) return;
            _disposed = true;
            await DisconnectCoreAsync();
        }
        finally
        {
            _gate.Release();
        }
    }
}
