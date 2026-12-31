using System.Collections.Concurrent;
using System.Text.RegularExpressions;

namespace Komoo.Core.Updates;

/// <summary>Runtime adapter for components that need live activation/deactivation (for example WebView2 extensions).</summary>
public interface IComponentRuntimeHandler
{
    string ComponentId { get; }
    Task ApplyAsync(bool enabled, string? activeContentDirectory, CancellationToken cancellationToken = default);

    // Runtime adapters with external registrations should override this to remove them.
    // The default preserves compatibility for data-only handlers.
    Task UninstallAsync(CancellationToken cancellationToken = default) => ApplyAsync(false, null, cancellationToken);
}

/// <summary>
/// Optional live runtime handlers. Data-only components can omit a handler and will take effect
/// the next time their content is consumed; executable/browser components should register one.
/// </summary>
public static class ComponentRuntimeRegistry
{
    private static readonly ConcurrentDictionary<string, IComponentRuntimeHandler> Handlers =
        new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates =
        new(StringComparer.Ordinal);

    public static void Register(IComponentRuntimeHandler handler)
    {
        ArgumentNullException.ThrowIfNull(handler);
        if (string.IsNullOrWhiteSpace(handler.ComponentId)
            || !Regex.IsMatch(handler.ComponentId, "^[a-z0-9][a-z0-9._-]{0,63}$"))
            throw new ArgumentException("Runtime handler component ID is invalid.", nameof(handler));
        if (!Handlers.TryAdd(handler.ComponentId, handler))
            throw new InvalidOperationException($"A runtime handler is already registered for '{handler.ComponentId}'.");
    }

    public static bool Unregister(string componentId, IComponentRuntimeHandler handler)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        return ((ICollection<KeyValuePair<string, IComponentRuntimeHandler>>)Handlers)
            .Remove(new KeyValuePair<string, IComponentRuntimeHandler>(componentId, handler));
    }

    public static bool IsRegistered(string componentId) =>
        !string.IsNullOrWhiteSpace(componentId) && Handlers.ContainsKey(componentId);

    public static async Task<bool> UninstallAsync(
        string componentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        var gate = Gates.GetOrAdd(componentId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!Handlers.TryGetValue(componentId, out var handler))
                return false;

            await handler.UninstallAsync(cancellationToken);
            return ((ICollection<KeyValuePair<string, IComponentRuntimeHandler>>)Handlers)
                .Remove(new KeyValuePair<string, IComponentRuntimeHandler>(componentId, handler));
        }
        finally
        {
            gate.Release();
        }
    }

    public static async Task<bool> ApplyAsync(
        string componentId,
        bool enabled,
        string? activeContentDirectory,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(componentId);
        if (enabled && string.IsNullOrWhiteSpace(activeContentDirectory))
            throw new ArgumentException("Enabled runtime components require an active content directory.", nameof(activeContentDirectory));
        if (!enabled && activeContentDirectory is not null)
            throw new ArgumentException("Disabled runtime components cannot have an active content directory.", nameof(activeContentDirectory));

        var gate = Gates.GetOrAdd(componentId, static _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(cancellationToken);
        try
        {
            if (!Handlers.TryGetValue(componentId, out var handler))
                return false;
            await handler.ApplyAsync(enabled, activeContentDirectory, cancellationToken);
            return true;
        }
        finally
        {
            gate.Release();
        }
    }
}
