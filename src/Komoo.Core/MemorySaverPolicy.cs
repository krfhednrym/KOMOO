namespace Komoo.Core;

public sealed class TabRuntimeActivity
{
    public bool IsAudible { get; init; }
    public bool IsPlayingMedia { get; init; }
    public bool HasActiveDownload { get; init; }
}

public static class MemorySaverPolicy
{
    public static bool ShouldSuspend(
        BrowserTabState tab,
        Guid activeTabId,
        DateTime nowUtc,
        TimeSpan inactivityThreshold,
        TabRuntimeActivity activity)
    {
        ArgumentNullException.ThrowIfNull(tab);
        ArgumentNullException.ThrowIfNull(activity);

        if (tab.Id == activeTabId || tab.IsPinned || tab.IsProtected || !tab.MemorySaverEnabled || tab.IsSuspended)
            return false;
        if (activity.IsAudible || activity.IsPlayingMedia || activity.HasActiveDownload)
            return false;
        if (inactivityThreshold <= TimeSpan.Zero)
            return false;

        var lastActive = tab.LastActiveUtc.Kind == DateTimeKind.Utc
            ? tab.LastActiveUtc
            : tab.LastActiveUtc.ToUniversalTime();

        return nowUtc.ToUniversalTime() - lastActive >= inactivityThreshold;
    }
}
