namespace Hedin.UI;

/// <summary>
/// Helpers for working with <see cref="HUIMenuItem"/> trees.
/// </summary>
public static class HUIMenuItemExtensions
{
    /// <summary>
    /// Finds the item whose <see cref="HUIMenuItem.Url"/> matches <paramref name="url"/> and sets
    /// <see cref="HUIMenuItem.IsExpanded"/> on every ancestor group, so <see cref="HUINavMenu"/> shows the item
    /// the next time it renders. The tree is searched from the roots; <see cref="HUIMenuItem.Parent"/> is not used.
    /// URLs are compared case-insensitively, ignoring leading and trailing slashes, a query string and a fragment.
    /// </summary>
    /// <param name="items">The root items of the menu, as passed to <see cref="HUINavMenu"/>.</param>
    /// <param name="url">The URL of the item to reveal. A relative URL, such as <c>/orders</c>, is expected.</param>
    /// <returns>The matching item, or <c>null</c> when no item matches. Nothing is changed when no item matches.</returns>
    public static HUIMenuItem? ExpandTo(this IEnumerable<HUIMenuItem> items, string url)
    {
        ArgumentNullException.ThrowIfNull(items);
        if (string.IsNullOrWhiteSpace(url))
            return null;

        var target = NormalizeUrl(url);
        var path = new List<HUIMenuItem>();
        foreach (var root in items)
        {
            if (FindPath(root, target, path))
            {
                // path holds the ancestors followed by the match itself.
                for (var i = 0; i < path.Count - 1; i++)
                    path[i].IsExpanded = true;
                return path[^1];
            }
        }
        return null;
    }

    private static bool FindPath(HUIMenuItem item, string target, List<HUIMenuItem> path)
    {
        path.Add(item);
        if (!string.IsNullOrWhiteSpace(item.Url) && NormalizeUrl(item.Url) == target)
            return true;

        foreach (var child in item.SubItems)
        {
            if (FindPath(child, target, path))
                return true;
        }

        path.RemoveAt(path.Count - 1);
        return false;
    }

    internal static string NormalizeUrl(string url)
    {
        var end = url.IndexOfAny(['?', '#']);
        if (end >= 0)
            url = url[..end];
        return url.Trim().Trim('/').ToLowerInvariant();
    }
}
