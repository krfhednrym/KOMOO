using KickLib.Client;
using KickLib.Client.Models.Args;

namespace Komoo.Core.Kick;

/// <summary>
/// Anonymous, read-only connection to a public Kick chatroom.
/// No Kick login, cookies, chat sending, or moderation actions are used.
/// Events are raised on the transport callback thread; WPF consumers must marshal to the UI dispatcher.
/// </summary>
public sealed class KickChatService : IAsyncDisposable
{
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(15);
    private readonly SemaphoreSlim _gate = new(1, 1);
    private KickClient? _client;
    private int? _chatroomId;
    private bool _disposed;

    public bool IsConnected => _client?.IsConnected == true;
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
            if (_chatroomId == chatroomId && _client?.IsConnected == true) return;

            await DisconnectCoreAsync();

            var client = new KickClient();
            Attach(client);
            try
            {
                // KickLib requires channel subscriptions to be registered before ConnectAsync.
                await client.ListenToChatRoomAsync(chatroomId);
                cancellationToken.ThrowIfCancellationRequested();
                _client = client;
                _chatroomId = chatroomId;
                await client.ConnectAsync().WaitAsync(ConnectTimeout, cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
            }
            catch
            {
                if (ReferenceEquals(_client, client))
                {
                    _client = null;
                    _chatroomId = null;
                }
                Detach(client);
                try { await client.DisconnectAsync(); }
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
        var client = _client;
        _client = null;
        _chatroomId = null;
        if (client is null) return;

        Detach(client);
        try { await client.DisconnectAsync(); }
        catch (Exception exception) { RaiseError(exception); }
        RaiseConnectionChanged(false);
    }

    private void Attach(KickClient client)
    {
        client.OnMessage += HandleMessage;
        client.OnMessageDeleted += HandleMessageDeleted;
        client.OnConnected += HandleConnected;
        client.OnDisconnected += HandleDisconnected;
    }

    private void Detach(KickClient client)
    {
        client.OnMessage -= HandleMessage;
        client.OnMessageDeleted -= HandleMessageDeleted;
        client.OnConnected -= HandleConnected;
        client.OnDisconnected -= HandleDisconnected;
    }

    private void HandleMessage(object? sender, ChatMessageEventArgs args)
    {
        try { MessageReceived?.Invoke(KickChatMessageMapper.From(args.Data)); }
        catch (Exception exception) { RaiseError(exception); }
    }

    private void HandleMessageDeleted(object? sender, MessageDeletedEventArgs args)
    {
        var messageId = args.Data.Message?.Id ?? args.Data.Id;
        if (messageId != Guid.Empty)
        {
            try { MessageDeleted?.Invoke(messageId.ToString("D")); }
            catch (Exception exception) { RaiseError(exception); }
        }
    }

    private void HandleConnected(object? sender, ClientConnectedArgs args) =>
        RaiseConnectionChanged(true);

    private void HandleDisconnected(object? sender, EventArgs args) =>
        RaiseConnectionChanged(false);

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
