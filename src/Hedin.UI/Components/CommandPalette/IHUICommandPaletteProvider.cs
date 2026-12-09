namespace Hedin.UI;

/// <summary>
/// Adds a search that is not menu pages to <see cref="HUICommandPalette"/>, such as orders found by number.
/// <para>
/// By default a provider is <see cref="HUICommandPaletteProviderMode.Scoped"/>: the palette offers a
/// "Search <see cref="GroupTitle"/>" row, and only searches the provider after the user picks that row (Tab or Enter)
/// or types one of its <see cref="Keywords"/> followed by a space. Page searches then never call your service.
/// A <see cref="HUICommandPaletteProviderMode.Global"/> provider is searched on every query, after the page results.
/// </para>
/// <para>
/// The palette calls <see cref="SearchAsync"/> after the user stops typing and cancels the previous call on each keystroke.
/// A provider that throws or times out hides its group and does not affect page results.
/// </para>
/// </summary>
public interface IHUICommandPaletteProvider
{
    /// <summary>The heading shown above this provider's results, and the name of its scope, such as "Sales orders".</summary>
    string GroupTitle { get; }

    /// <summary>An optional icon for the group heading and for results that set no icon of their own.</summary>
    string? GroupIcon { get; }

    /// <summary>The shortest query, after trimming, that is sent to <see cref="SearchAsync"/>.</summary>
    int MinQueryLength => 2;

    /// <summary>Whether the provider is searched only inside its scope (the default) or on every query.</summary>
    HUICommandPaletteProviderMode Mode => HUICommandPaletteProviderMode.Scoped;

    /// <summary>
    /// Extra words that find the scope row, besides <see cref="GroupTitle"/>. Typing one of them followed by a space,
    /// such as "so 1002", enters the scope at once. Keep them short and unlike page names.
    /// </summary>
    IReadOnlyList<string> Keywords => [];

    /// <summary>The input placeholder inside the scope, such as "Order number…". Defaults to a translated "Search {GroupTitle}…".</summary>
    string? ScopePlaceholder => null;

    /// <summary>Returns results for <paramref name="query"/>. Honour <paramref name="ct"/>; it is cancelled on the next keystroke.</summary>
    Task<IReadOnlyList<HUICommandPaletteResult>> SearchAsync(string query, CancellationToken ct);
}

/// <summary>When <see cref="HUICommandPalette"/> searches an <see cref="IHUICommandPaletteProvider"/>.</summary>
public enum HUICommandPaletteProviderMode
{
    /// <summary>Only after the user enters the provider's scope. Use it for anything that calls a service.</summary>
    Scoped,

    /// <summary>On every query, after the page results. Use it for cheap, local searches.</summary>
    Global,
}

/// <summary>
/// One result from an <see cref="IHUICommandPaletteProvider"/>.
/// </summary>
/// <param name="Title">The main text of the row.</param>
/// <param name="Subtitle">Secondary text shown under the title.</param>
/// <param name="Url">Where the row navigates to.</param>
/// <param name="Icon">An optional icon; the provider's <see cref="IHUICommandPaletteProvider.GroupIcon"/> is used when null.</param>
/// <param name="Monospace">Shows the title in a monospace font, for codes and numbers.</param>
public sealed record HUICommandPaletteResult(
    string Title, string? Subtitle, string Url, string? Icon = null, bool Monospace = false);
