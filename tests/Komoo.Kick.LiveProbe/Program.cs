using Komoo.Core.Kick;

const int publicTestChatroomId = 668; // xQc public Kick channel; no login is required.
var receivedMessages = 0;

try
{
    await using var chat = new KickChatService();
    chat.MessageReceived += _ => Interlocked.Increment(ref receivedMessages);
    chat.ErrorOccurred += exception =>
        Console.Error.WriteLine($"Transport diagnostic: {exception.GetType().Name}");

    await chat.ConnectAsync(publicTestChatroomId).WaitAsync(TimeSpan.FromSeconds(45));

    if (!chat.IsConnected || !chat.IsSubscribed)
        throw new InvalidOperationException("Pusher connected without confirmed chatroom subscriptions.");

    Console.WriteLine($"PASS: public Kick chatroom {chat.ConnectedChatroomId} connected and all channels subscribed.");

    await Task.Delay(TimeSpan.FromSeconds(10));
    Console.WriteLine($"Chat messages observed during smoke window: {Volatile.Read(ref receivedMessages)} (content not logged).");

    await chat.DisconnectAsync();
    if (chat.IsConnected || chat.IsSubscribed)
        throw new InvalidOperationException("Pusher remained connected after disconnect.");
}
catch (Exception exception)
{
    Console.Error.WriteLine($"FAIL: {exception.GetType().Name}: {exception.Message}");
    return 1;
}

return 0;
