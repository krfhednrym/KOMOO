using System.Windows;
using Komoo.App.Controls;

namespace Komoo.App;

public sealed class KickChatWindow : Window
{
    private readonly KickChatPanel _panel;

    public KickChatWindow(string language)
    {
        System.Windows.Automation.AutomationProperties.SetAutomationId(this, "KOMOO.KickChatWindow");
        _panel = new KickChatPanel();
        SetLanguage(language);
        Title = language == "ar" ? "دردشة Kick" : "Kick Chat";
        Width = 420;
        Height = 720;
        MinWidth = 300;
        MinHeight = 420;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Content = _panel;
        Closed += async (_, _) => await _panel.DisposeAsync();
    }

    public void SetLanguage(string language)
    {
        var normalized = language == "ar" ? "ar" : "en";
        _panel.SetLanguage(normalized);
        Title = normalized == "ar" ? "دردشة Kick" : "Kick Chat";
    }
}
