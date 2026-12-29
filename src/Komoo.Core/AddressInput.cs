namespace Komoo.Core;

public static class AddressInput
{
    /// <summary>Turns what the user typed into a web address or a Google search.</summary>
    public static Uri Resolve(string input)
    {
        var text = input.Trim();
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return uri;
        var host = text.Split('/', 2)[0];
        if (!text.Contains(' ') && host.Contains('.') && !host.Contains(':') && !host.EndsWith('.')
            && Uri.TryCreate("https://" + text, UriKind.Absolute, out var guessed))
            return guessed;
        return new Uri("https://www.google.com/search?q=" + Uri.EscapeDataString(text));
    }
}
