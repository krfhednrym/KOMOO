using System.Collections.Concurrent;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Threading;
using Komoo.Core.Kick;

namespace Komoo.App.Controls;

/// <summary>
/// Reusable read-only Kick chat panel. The host window decides where to place it.
/// It owns the transport and marshals all incoming messages to the WPF dispatcher.
/// </summary>
public sealed class KickChatPanel : UserControl, IAsyncDisposable
{
    private const int MaxMessages = 300;
    private const int MaxPendingMessages = 500;
    private const int MaxMessagesPerTick = 40;

    private readonly HttpClient _httpClient = new();
    private readonly KickChatroomResolver _resolver;
    private readonly KickChatService _chat = new();
    private readonly CancellationTokenSource _lifetime = new();
    private readonly TextBlock _channelLabel = new();
    private readonly TextBlock _chatroomLabel = new();
    private readonly TextBox _channelInput = new() { Margin = new Thickness(0, 2, 0, 6) };
    private readonly TextBox _chatroomInput = new() { Margin = new Thickness(0, 2, 0, 6) };
    private readonly Button _connectButton = new() { MinWidth = 88, Margin = new Thickness(0, 0, 6, 0) };
    private readonly Button _clearButton = new() { MinWidth = 72 };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
    private readonly StackPanel _messages = new();
    private readonly ScrollViewer _scrollViewer;
    private readonly Dictionary<string, Border> _messageRows = new(StringComparer.Ordinal);
    private readonly Queue<string> _messageOrder = new();
    private readonly ConcurrentQueue<KickChatMessage> _pendingMessages = new();
    private readonly ConcurrentQueue<string> _pendingDeletions = new();
    private readonly DispatcherTimer _flushTimer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private int _pendingMessageCount;
    private string _language = "en";
    private bool _autoScroll = true;
    private bool _busy;
    private bool _disposed;

    public int? ConnectedChatroomId => _chat.ConnectedChatroomId;
    public bool IsConnected => _chat.IsConnected;

    public void SetChannel(string? channelSlug)
    {
        if (_disposed) return;
        _channelInput.Text = channelSlug?.Trim().Trim('/') ?? "";
    }
    public bool IsSubscribed => _chat.IsSubscribed;

    public KickChatPanel()
    {
        _resolver = new KickChatroomResolver(_httpClient);
        System.Windows.Automation.AutomationProperties.SetAutomationId(_channelInput, "KOMOO.KickChatChannel");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_chatroomInput, "KOMOO.KickChatroomId");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_connectButton, "KOMOO.KickChatConnect");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_clearButton, "KOMOO.KickChatClear");
        System.Windows.Automation.AutomationProperties.SetAutomationId(_status, "KOMOO.KickChatStatus");
        _scrollViewer = new ScrollViewer
        {
            Content = _messages,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            CanContentScroll = true
        };
        BuildLayout();
        _flushTimer.Tick += FlushPendingMessages;
        _flushTimer.Start();
        _chat.MessageReceived += HandleMessageReceived;
        _chat.MessageDeleted += HandleMessageDeleted;
        _chat.ConnectionChanged += HandleConnectionChanged;
        _chat.ErrorOccurred += HandleErrorOccurred;
        SetLanguage("en");
        SetStatus(Text("disconnected"));
    }

    public void SetLanguage(string language)
    {
        if (_disposed) return;
        _language = language == "ar" ? "ar" : "en";
        FlowDirection = _language == "ar" ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        _channelLabel.Text = Text("channel");
        _chatroomLabel.Text = Text("chatroomId");
        _channelInput.ToolTip = Text("channelTip");
        _chatroomInput.ToolTip = Text("chatroomTip");
        _connectButton.ToolTip = Text("connectTip");
        _clearButton.Content = Text("clear");
        _clearButton.ToolTip = Text("clearTip");
        UpdateConnectButton();
        _status.TextAlignment = _language == "ar" ? TextAlignment.Right : TextAlignment.Left;
        SetStatus(_chat.IsSubscribed && _chat.ConnectedChatroomId is int roomId
            ? $"{Text("connected")} · {roomId}"
            : _chat.IsConnected ? Text("subscribing") : Text("disconnected"));
    }

    public async Task ConnectAsync(
        string channelSlug,
        int? manualChatroomId = null,
        CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_busy) return;

        _busy = true;
        UpdateConnectButton();
        SetStatus(Text("resolving"));
        using var linkedCancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, _lifetime.Token);
        try
        {
            var chatroomId = await _resolver.ResolveAsync(channelSlug, manualChatroomId, linkedCancellation.Token);
            SetStatus(Text("connecting"));
            await _chat.ConnectAsync(chatroomId, linkedCancellation.Token);
            SetStatus($"{Text("connected")} · {chatroomId}");
        }
        catch (Exception exception)
        {
            if (!_disposed) SetStatus($"{Text("error")}: {exception.Message}");
            throw;
        }
        finally
        {
            _busy = false;
            if (!_disposed) UpdateConnectButton();
        }
    }

    public async Task DisconnectAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_busy) return;

        _busy = true;
        UpdateConnectButton();
        try
        {
            await _chat.DisconnectAsync(cancellationToken);
            SetStatus(Text("disconnected"));
        }
        finally
        {
            _busy = false;
            UpdateConnectButton();
        }
    }

    public void ClearMessages()
    {
        if (_disposed) return;
        _messageRows.Clear();
        _messageOrder.Clear();
        _messages.Children.Clear();
        while (_pendingMessages.TryDequeue(out _)) Interlocked.Decrement(ref _pendingMessageCount);
        while (_pendingDeletions.TryDequeue(out _)) { }
        _autoScroll = true;
    }

    private void BuildLayout()
    {
        MinWidth = 250;
        BorderBrush = ResourceBrush("Surface", SystemColors.ControlLightBrush);
        BorderThickness = new Thickness(1);
        Background = ResourceBrush("Back", SystemColors.WindowBrush);
        Foreground = ResourceBrush("Fore", SystemColors.ControlTextBrush);
        _status.Foreground = Foreground;

        var header = new StackPanel { Margin = new Thickness(8) };
        header.Children.Add(_channelLabel);
        header.Children.Add(_channelInput);
        header.Children.Add(_chatroomLabel);
        header.Children.Add(_chatroomInput);

        var actions = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(0, 2, 0, 0)
        };
        actions.Children.Add(_connectButton);
        actions.Children.Add(_clearButton);
        actions.Children.Add(_status);
        header.Children.Add(actions);

        DockPanel.SetDock(header, Dock.Top);
        var root = new DockPanel();
        root.Children.Add(header);
        root.Children.Add(_scrollViewer);
        Content = root;

        _connectButton.Click += async (_, _) => await HandleConnectClickAsync();
        _clearButton.Click += (_, _) => ClearMessages();
        _scrollViewer.ScrollChanged += (_, e) =>
        {
            if (e.ExtentHeightChange == 0)
                _autoScroll = _scrollViewer.VerticalOffset >= _scrollViewer.ScrollableHeight - 12;
        };
    }

    private async Task HandleConnectClickAsync()
    {
        if (_busy || _disposed) return;

        if (_chat.IsConnected)
        {
            try { await DisconnectAsync(); }
            catch (Exception exception) { SetStatus($"{Text("error")}: {exception.Message}"); }
            return;
        }

        int? manualChatroomId = null;
        if (!string.IsNullOrWhiteSpace(_chatroomInput.Text))
        {
            if (!int.TryParse(_chatroomInput.Text.Trim(), out var parsedId) || parsedId <= 0)
            {
                SetStatus(Text("invalidChatroomId"));
                return;
            }
            manualChatroomId = parsedId;
        }

        try
        {
            await ConnectAsync(_channelInput.Text.Trim(), manualChatroomId);
        }
        catch
        {
            // ConnectAsync already presents a concise status message.
        }
    }

    private void HandleMessageReceived(KickChatMessage message)
    {
        if (_disposed) return;
        _pendingMessages.Enqueue(message);
        Interlocked.Increment(ref _pendingMessageCount);

        // Bound pending work so a very busy channel cannot flood the WPF dispatcher or grow memory.
        while (Volatile.Read(ref _pendingMessageCount) > MaxPendingMessages
            && _pendingMessages.TryDequeue(out _))
            Interlocked.Decrement(ref _pendingMessageCount);
    }

    private void HandleMessageDeleted(string messageId)
    {
        if (!_disposed) _pendingDeletions.Enqueue(messageId);
    }

    private void FlushPendingMessages(object? sender, EventArgs e)
    {
        if (_disposed) return;

        for (var i = 0; i < MaxMessagesPerTick; i++)
        {
            if (!_pendingMessages.TryDequeue(out var message)) break;
            Interlocked.Decrement(ref _pendingMessageCount);
            AddMessage(message);
        }

        for (var i = 0; i < MaxMessagesPerTick; i++)
        {
            if (!_pendingDeletions.TryDequeue(out var messageId)) break;
            RemoveMessage(messageId);
        }
    }

    private void HandleConnectionChanged(bool connected) =>
        PostToUi(() =>
        {
            if (_busy) return;
            if (connected)
                SetStatus(_chat.IsSubscribed ? Text("connected") : Text("subscribing"));
            else
                SetStatus(Text("disconnected"));
            UpdateConnectButton();
        });

    private void HandleErrorOccurred(Exception exception) =>
        PostToUi(() =>
        {
            if (!_busy)
                SetStatus($"{Text("error")}: {exception.Message}");
        });

    private void PostToUi(Action action)
    {
        if (_disposed || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished) return;
        if (Dispatcher.CheckAccess()) action();
        else _ = Dispatcher.BeginInvoke(action);
    }

    private void AddMessage(KickChatMessage message)
    {
        if (_disposed) return;

        var key = string.IsNullOrWhiteSpace(message.Id) ? Guid.NewGuid().ToString("N") : message.Id;
        if (_messageRows.ContainsKey(key)) return;

        var text = new TextBlock
        {
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(4, 2, 4, 2),
            FlowDirection = FlowDirection,
            Foreground = ResourceBrush("Fore", SystemColors.ControlTextBrush)
        };
        text.Inlines.Add(new Run($"[{message.CreatedAtUtc.ToLocalTime():HH:mm}] ")
        {
            Foreground = ResourceBrush("Fore", SystemColors.GrayTextBrush),
            FontSize = 10
        });

        text.Inlines.Add(new Run($"{message.Username}: ")
        {
            FontWeight = FontWeights.SemiBold,
            Foreground = ParseColor(message.Color)
        });

        foreach (var badge in message.Badges)
        {
            var label = string.IsNullOrWhiteSpace(badge.Text) ? badge.Type : badge.Text;
            if (!string.IsNullOrWhiteSpace(label))
                text.Inlines.Add(new Run($"[{label}] ")
                {
                    Foreground = ResourceBrush("Accent", SystemColors.HighlightBrush),
                    FontSize = 10
                });
        }

        foreach (var segment in message.Segments)
        {
            if (segment.Kind == KickChatSegmentKind.Emote)
            {
                var emoteName = segment.EmoteName ?? segment.EmoteId?.ToString() ?? "emote";
                text.Inlines.Add(new Run($":{emoteName}:")
                {
                    Foreground = ResourceBrush("Accent", SystemColors.HotTrackBrush),
                    FontWeight = FontWeights.SemiBold
                });
            }
            else
            {
                text.Inlines.Add(new Run(segment.Text));
            }
        }

        var row = new Border
        {
            Child = text,
            BorderBrush = ResourceBrush("Surface", SystemColors.ControlLightBrush),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(2)
        };

        _messages.Children.Add(row);
        _messageRows[key] = row;
        _messageOrder.Enqueue(key);

        while (_messageOrder.Count > MaxMessages)
        {
            var oldest = _messageOrder.Dequeue();
            if (_messageRows.Remove(oldest, out var oldRow))
                _messages.Children.Remove(oldRow);
        }

        if (_autoScroll)
            _scrollViewer.ScrollToEnd();
    }

    private void RemoveMessage(string messageId)
    {
        if (_messageRows.Remove(messageId, out var row))
            _messages.Children.Remove(row);
    }

    private static Brush ResourceBrush(string key, Brush fallback) =>
        Application.Current?.TryFindResource(key) is Brush brush ? brush : fallback;

    private static Brush ParseColor(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return SystemColors.ControlTextBrush;
        try
        {
            if (ColorConverter.ConvertFromString(value) is Color color)
                return new SolidColorBrush(color);
        }
        catch (FormatException) { }
        catch (NotSupportedException) { }
        return SystemColors.ControlTextBrush;
    }

    private void UpdateConnectButton()
    {
        if (_disposed) return;
        _connectButton.Content = _chat.IsConnected ? Text("disconnect") : Text("connect");
        _connectButton.IsEnabled = !_busy && !_disposed;
        _clearButton.IsEnabled = !_disposed;
    }

    private void SetStatus(string value)
    {
        if (!_disposed) _status.Text = value;
    }

    private string Text(string key) => (_language, key) switch
    {
        ("ar", "channel") => "اسم قناة Kick",
        ("ar", "chatroomId") => "معرّف غرفة الدردشة (اختياري)",
        ("ar", "channelTip") => "اسم القناة مثل xqc",
        ("ar", "chatroomTip") => "استخدمه يدويًا إذا تعذر حل اسم القناة",
        ("ar", "connectTip") => "اتصال أو قطع اتصال بالدردشة العامة للقراءة فقط",
        ("ar", "clear") => "مسح",
        ("ar", "clearTip") => "مسح الرسائل الظاهرة",
        ("ar", "connect") => "اتصال",
        ("ar", "disconnect") => "قطع الاتصال",
        ("ar", "resolving") => "جارٍ تحديد غرفة الدردشة…",
        ("ar", "connecting") => "جارٍ الاتصال…",
        ("ar", "connected") => "متصل بالدردشة",
        ("ar", "subscribing") => "تم الاتصال؛ جارٍ الاشتراك في القنوات…",
        ("ar", "disconnected") => "غير متصل",
        ("ar", "error") => "خطأ",
        ("ar", "invalidChatroomId") => "أدخل معرّف غرفة دردشة رقميًا صحيحًا.",
        ("en", "channel") => "Kick channel",
        ("en", "chatroomId") => "Chatroom ID (optional)",
        ("en", "channelTip") => "Channel slug, for example xqc",
        ("en", "chatroomTip") => "Enter manually if the public channel endpoint is blocked",
        ("en", "connectTip") => "Connect to public read-only Kick chat",
        ("en", "clear") => "Clear",
        ("en", "clearTip") => "Clear visible messages",
        ("en", "connect") => "Connect",
        ("en", "disconnect") => "Disconnect",
        ("en", "resolving") => "Resolving chatroom…",
        ("en", "connecting") => "Connecting…",
        ("en", "connected") => "Connected to chat",
        ("en", "subscribing") => "Connected; subscribing to channels…",
        ("en", "disconnected") => "Disconnected",
        ("en", "error") => "Error",
        ("en", "invalidChatroomId") => "Enter a valid numeric Chatroom ID.",
        _ => key
    };

    public async ValueTask DisposeAsync()
    {
        if (_disposed) return;
        _disposed = true;
        _lifetime.Cancel();
        _flushTimer.Stop();
        _flushTimer.Tick -= FlushPendingMessages;

        _chat.MessageReceived -= HandleMessageReceived;
        _chat.MessageDeleted -= HandleMessageDeleted;
        _chat.ConnectionChanged -= HandleConnectionChanged;
        _chat.ErrorOccurred -= HandleErrorOccurred;

        await _chat.DisposeAsync();
        _httpClient.Dispose();
        _lifetime.Dispose();
    }
}
