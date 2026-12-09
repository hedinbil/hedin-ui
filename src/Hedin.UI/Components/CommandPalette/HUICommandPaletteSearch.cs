namespace Hedin.UI;

/// <summary>
/// A page the command palette can open: a menu item with its display name and the names of the groups above it.
/// </summary>
/// <param name="Item">The menu item. It is never changed by the palette's search.</param>
/// <param name="Name">The name to show, translated, and merged with its group's name when the menu merges single children.</param>
/// <param name="Breadcrumb">The translated names of the visible groups above the page, outermost first.</param>
/// <param name="Ancestors">Every group above the page, outermost first, including merged groups that the menu does not show.</param>
public sealed record HUICommandPalettePage(
    HUIMenuItem Item,
    string Name,
    IReadOnlyList<string> Breadcrumb,
    IReadOnlyList<HUIMenuItem> Ancestors)
{
    /// <summary>The breadcrumb joined with " › ".</summary>
    public string BreadcrumbText => string.Join(" › ", Breadcrumb);
}

/// <summary>
/// Options for <see cref="HUICommandPaletteSearch.Flatten"/>.
/// </summary>
public sealed class HUICommandPaletteFlattenOptions
{
    /// <summary>Translates a <see cref="HUIMenuItem.DisplayName"/>. Defaults to returning the name unchanged.</summary>
    public Func<string, string> Localize { get; init; } = name => name;

    /// <summary>
    /// Returns whether the user may see an item. An item that fails hides its whole subtree.
    /// Defaults to every item being visible.
    /// </summary>
    public Func<HUIMenuItem, bool> IsVisible { get; init; } = _ => true;

    /// <summary>Also return groups that have a <see cref="HUIMenuItem.Url"/>.</summary>
    public bool IncludeGroups { get; init; }

    /// <summary>
    /// Mirrors <see cref="HUINavMenu.MergeSubItemWithGroup"/>: a group with exactly one child is not shown,
    /// and the child is named "Group Child".
    /// </summary>
    public bool MergeSubItemWithGroup { get; init; } = true;
}

/// <summary>
/// The page search behind <see cref="HUICommandPalette"/>: flattens a <see cref="HUIMenuItem"/> tree into pages and
/// matches a query against them. It has no UI and can be used on its own.
/// </summary>
public static class HUICommandPaletteSearch
{
    /// <summary>
    /// Flattens a menu tree into searchable pages, in menu order. Leaf items with a non-empty
    /// <see cref="HUIMenuItem.Url"/> are pages; groups are pages only when <see cref="HUICommandPaletteFlattenOptions.IncludeGroups"/>
    /// is set. Disabled items are left out. No <see cref="HUIMenuItem"/> property is changed.
    /// </summary>
    public static IReadOnlyList<HUICommandPalettePage> Flatten(
        IEnumerable<HUIMenuItem> items, HUICommandPaletteFlattenOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(items);
        options ??= new HUICommandPaletteFlattenOptions();

        var pages = new List<HUICommandPalettePage>();
        foreach (var item in items)
            Walk(item, options, [], [], namePrefix: null, pages);
        return pages;
    }

    private static void Walk(
        HUIMenuItem item,
        HUICommandPaletteFlattenOptions options,
        List<string> breadcrumb,
        List<HUIMenuItem> ancestors,
        string? namePrefix,
        List<HUICommandPalettePage> pages)
    {
        if (!options.IsVisible(item))
            return;

        var localized = options.Localize(item.DisplayName ?? string.Empty);
        var name = namePrefix is null ? localized : $"{namePrefix} {localized}";
        var isGroup = item.SubItems.Count > 0;

        if (isGroup && options.MergeSubItemWithGroup && item.SubItems.Count == 1)
        {
            // The menu hides this group and shows its only child as "Group Child".
            ancestors.Add(item);
            Walk(item.SubItems[0], options, breadcrumb, ancestors, name, pages);
            ancestors.RemoveAt(ancestors.Count - 1);
            return;
        }

        var isPage = !item.Disabled
                     && !string.IsNullOrWhiteSpace(item.Url)
                     && (!isGroup || options.IncludeGroups);
        if (isPage)
            pages.Add(new HUICommandPalettePage(item, name, breadcrumb.ToArray(), ancestors.ToArray()));

        if (!isGroup)
            return;

        breadcrumb.Add(name);
        ancestors.Add(item);
        foreach (var child in item.SubItems)
            Walk(child, options, breadcrumb, ancestors, namePrefix: null, pages);
        breadcrumb.RemoveAt(breadcrumb.Count - 1);
        ancestors.RemoveAt(ancestors.Count - 1);
    }

    /// <summary>
    /// Matches <paramref name="query"/> against <paramref name="pages"/>. The query is split on whitespace and every
    /// word must occur, case-insensitively, in the page name or its breadcrumb. Results are ranked: name starts with the
    /// first word, then name contains a word, then breadcrumb-only matches; menu order is kept within each rank.
    /// An empty query returns the first pages in menu order.
    /// </summary>
    /// <param name="pages">Pages from <see cref="Flatten"/>, in menu order.</param>
    /// <param name="query">The text the user typed.</param>
    /// <param name="maxResults">The most pages to return.</param>
    public static IReadOnlyList<HUICommandPalettePage> Search(
        IReadOnlyList<HUICommandPalettePage> pages, string? query, int maxResults = 8)
    {
        ArgumentNullException.ThrowIfNull(pages);
        if (maxResults <= 0)
            return [];

        var words = SplitWords(query);
        if (words.Length == 0)
            return pages.Take(maxResults).ToList();

        const StringComparison cmp = StringComparison.CurrentCultureIgnoreCase;
        var ranked = new List<(int Rank, int Index, HUICommandPalettePage Page)>();
        for (var i = 0; i < pages.Count; i++)
        {
            var page = pages[i];
            var crumb = page.BreadcrumbText;
            var all = words.All(w => page.Name.Contains(w, cmp) || crumb.Contains(w, cmp));
            if (!all)
                continue;

            int rank;
            if (page.Name.StartsWith(words[0], cmp))
                rank = 0;
            else if (words.Any(w => page.Name.Contains(w, cmp)))
                rank = 1;
            else
                rank = 2;
            ranked.Add((rank, i, page));
        }

        return ranked
            .OrderBy(r => r.Rank)
            .ThenBy(r => r.Index)
            .Take(maxResults)
            .Select(r => r.Page)
            .ToList();
    }

    /// <summary>
    /// True when every word of <paramref name="query"/> occurs, case-insensitively, in the provider's
    /// <see cref="IHUICommandPaletteProvider.GroupTitle"/> or one of its <see cref="IHUICommandPaletteProvider.Keywords"/>.
    /// An empty query matches.
    /// </summary>
    public static bool MatchesScope(IHUICommandPaletteProvider provider, string? query)
    {
        ArgumentNullException.ThrowIfNull(provider);
        var words = SplitWords(query);
        if (words.Length == 0)
            return true;

        const StringComparison cmp = StringComparison.CurrentCultureIgnoreCase;
        var keywords = provider.Keywords ?? [];
        return words.All(w =>
            provider.GroupTitle.Contains(w, cmp) || keywords.Any(k => k.Contains(w, cmp)));
    }

    /// <summary>
    /// Finds a scoped provider whose keyword starts <paramref name="query"/> and is followed by whitespace, such as
    /// "so 1002". Returns the provider and the query after the keyword, or null when none matches.
    /// </summary>
    public static (IHUICommandPaletteProvider Provider, string Query)? MatchKeyword(
        IEnumerable<IHUICommandPaletteProvider> providers, string? query)
    {
        ArgumentNullException.ThrowIfNull(providers);
        if (string.IsNullOrEmpty(query))
            return null;

        var text = query.TrimStart();
        var space = -1;
        for (var i = 0; i < text.Length; i++)
        {
            if (char.IsWhiteSpace(text[i]))
            {
                space = i;
                break;
            }
        }
        if (space <= 0)
            return null;

        var word = text[..space];
        foreach (var provider in providers)
        {
            if (provider.Mode != HUICommandPaletteProviderMode.Scoped)
                continue;
            if ((provider.Keywords ?? []).Any(k => string.Equals(k.Trim(), word, StringComparison.CurrentCultureIgnoreCase)))
                return (provider, text[(space + 1)..].TrimStart());
        }
        return null;
    }

    internal static string[] SplitWords(string? query) =>
        string.IsNullOrWhiteSpace(query)
            ? []
            : query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
}
