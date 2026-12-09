using Shouldly;

namespace Hedin.UI.Tests.Components.HUICommandPaletteTests;

public class HUICommandPaletteSearchTests
{
    internal static HUIMenuItem Page(string name, string url, string policy = "", bool disabled = false) =>
        new(name, url, parentUrl: null, policy: policy, disabled: disabled);

    internal static HUIMenuItem Group(string name, string url, params HUIMenuItem[] children) =>
        GroupWithPolicy(name, url, "", children);

    internal static HUIMenuItem GroupWithPolicy(string name, string url, string policy, params HUIMenuItem[] children)
    {
        var group = new HUIMenuItem(name, url, parentUrl: null, policy: policy);
        group.SubItems.AddRange(children);
        return group;
    }

    /// <summary>A tree where "Orders" and "Rows" repeat under several groups.</summary>
    internal static List<HUIMenuItem> SampleMenu() =>
    [
        Page("Dashboard", "/dashboard"),
        Group("Procurement", "/procurement",
            Group("Ordering", "/procurement/ordering",
                Page("Orders", "/procurement/ordering/orders"),
                Page("Rows", "/procurement/ordering/rows")),
            Group("Suppliers", "/procurement/suppliers",
                Page("Supplier list", "/procurement/suppliers/list"))),
        Group("Sales", "/sales",
            Page("Orders", "/sales/orders"),
            Page("Rows", "/sales/rows"),
            Page("Customer orders history", "/sales/history")),
        Group("Inventory", "/inventory",
            Page("Stock levels", "/inventory/stock")),
        Group("Settings", "/settings",
            Page("Users", "/settings/users"),
            Page("Legacy import", "/settings/legacy", disabled: true)),
    ];

    private static IReadOnlyList<HUICommandPalettePage> Flatten(List<HUIMenuItem> items, bool merge = true) =>
        HUICommandPaletteSearch.Flatten(items, new HUICommandPaletteFlattenOptions { MergeSubItemWithGroup = merge });

    [Fact]
    public void Every_Word_Must_Match_Name_Or_Breadcrumb_Across_Segments()
    {
        var pages = Flatten(SampleMenu());

        var results = HUICommandPaletteSearch.Search(pages, "ordering orders");

        results.Select(r => r.Item.Url).ShouldBe(["/procurement/ordering/orders"]);
    }

    [Fact]
    public void Matching_Is_Case_Insensitive()
    {
        var pages = Flatten(SampleMenu());

        HUICommandPaletteSearch.Search(pages, "PROCUREMENT ROWS").Select(r => r.Item.Url)
            .ShouldBe(["/procurement/ordering/rows"]);
    }

    [Fact]
    public void Repeated_Names_Have_Distinct_Breadcrumbs()
    {
        var pages = Flatten(SampleMenu());

        var results = HUICommandPaletteSearch.Search(pages, "orders");

        var exact = results.Where(r => r.Name == "Orders").ToList();
        exact.Count.ShouldBe(2);
        exact.Select(r => r.BreadcrumbText).ShouldBe(["Procurement › Ordering", "Sales"]);
    }

    [Fact]
    public void Ranks_Name_Prefix_Then_Name_Contains_Then_Breadcrumb_Only()
    {
        var pages = Flatten(SampleMenu());

        var results = HUICommandPaletteSearch.Search(pages, "ordering");

        // "Ordering" only occurs in breadcrumbs, so both its pages rank as breadcrumb matches, in menu order.
        results.Select(r => r.Item.Url).ShouldBe(["/procurement/ordering/orders", "/procurement/ordering/rows"]);

        var orders = HUICommandPaletteSearch.Search(pages, "orders");
        // Name starts with "orders" (menu order), then name contains "orders".
        orders.Select(r => r.Item.Url).ShouldBe(["/procurement/ordering/orders", "/sales/orders", "/sales/history"]);
    }

    [Fact]
    public void Breadcrumb_Only_Matches_Rank_After_Name_Matches()
    {
        List<HUIMenuItem> menu =
        [
            Group("Sales", "/s", Page("Overview", "/s/overview")),
            Page("Sales report", "/report"),
            Group("Other", "/o", Page("Sales targets", "/o/targets"), Page("Stuff", "/o/stuff")),
        ];
        var pages = Flatten(menu, merge: false);

        var results = HUICommandPaletteSearch.Search(pages, "sales");

        results.Select(r => r.Item.Url).ShouldBe(["/report", "/o/targets", "/s/overview"]);
    }

    [Fact]
    public void Empty_Query_Returns_First_Pages_In_Menu_Order()
    {
        var pages = Flatten(SampleMenu());

        var results = HUICommandPaletteSearch.Search(pages, "  ", maxResults: 3);

        results.Select(r => r.Item.Url).ShouldBe(["/dashboard", "/procurement/ordering/orders", "/procurement/ordering/rows"]);
    }

    [Fact]
    public void Respects_Max_Results()
    {
        var pages = Flatten(SampleMenu());

        HUICommandPaletteSearch.Search(pages, "o", maxResults: 2).Count.ShouldBe(2);
        HUICommandPaletteSearch.Search(pages, "o", maxResults: 0).ShouldBeEmpty();
    }

    [Fact]
    public void Disabled_Items_Are_Left_Out()
    {
        var pages = Flatten(SampleMenu());

        pages.ShouldNotContain(p => p.Item.Url == "/settings/legacy");
    }

    [Fact]
    public void Invisible_Group_Hides_Its_Children()
    {
        var pages = HUICommandPaletteSearch.Flatten(SampleMenu(), new HUICommandPaletteFlattenOptions
        {
            IsVisible = item => item.DisplayName != "Procurement",
        });

        pages.ShouldNotContain(p => p.Item.Url.StartsWith("/procurement"));
        pages.ShouldContain(p => p.Item.Url == "/sales/orders");
    }

    [Fact]
    public void Groups_Are_Left_Out_Unless_IncludeGroups()
    {
        Flatten(SampleMenu()).ShouldNotContain(p => p.Item.Url == "/sales");

        var withGroups = HUICommandPaletteSearch.Flatten(SampleMenu(), new HUICommandPaletteFlattenOptions { IncludeGroups = true });
        withGroups.ShouldContain(p => p.Item.Url == "/sales");
        withGroups.ShouldContain(p => p.Item.Url == "/procurement/ordering");
    }

    [Fact]
    public void Merged_Single_Child_Gets_Group_Name_Like_The_Menu()
    {
        var merged = Flatten(SampleMenu()).Single(p => p.Item.Url == "/inventory/stock");
        merged.Name.ShouldBe("Inventory Stock levels");
        merged.Breadcrumb.ShouldBeEmpty();
        merged.Ancestors.Select(a => a.Url).ShouldBe(["/inventory"]);

        var unmerged = Flatten(SampleMenu(), merge: false).Single(p => p.Item.Url == "/inventory/stock");
        unmerged.Name.ShouldBe("Stock levels");
        unmerged.Breadcrumb.ShouldBe(["Inventory"]);
    }

    [Fact]
    public void Names_Go_Through_Localize()
    {
        var pages = HUICommandPaletteSearch.Flatten(SampleMenu(), new HUICommandPaletteFlattenOptions
        {
            Localize = name => name == "Orders" ? "Beställningar" : name,
        });

        HUICommandPaletteSearch.Search(pages, "beställningar").Count.ShouldBe(2);
    }

    [Fact]
    public void Flattening_Does_Not_Change_Any_Item()
    {
        var menu = SampleMenu();
        var before = Snapshot(menu);

        HUICommandPaletteSearch.Flatten(menu, new HUICommandPaletteFlattenOptions
        {
            Localize = n => n.ToUpperInvariant(),
            IncludeGroups = true,
        });

        Snapshot(menu).ShouldBe(before);
    }

    private static List<string> Snapshot(IEnumerable<HUIMenuItem> items) =>
        items.SelectMany(i => new[]
        {
            $"{i.DisplayName}|{i.Url}|{i.IsExpanded}|{i.Disabled}|{i.Policy}|{i.SubItems.Count}|{i.Parent?.Url}"
        }.Concat(Snapshot(i.SubItems))).ToList();
}

public class HUIMenuItemExtensionsTests
{
    [Fact]
    public void ExpandTo_Expands_Every_Ancestor_And_Returns_The_Item()
    {
        var menu = HUICommandPaletteSearchTests.SampleMenu();

        var found = menu.ExpandTo("/procurement/ordering/rows");

        found.ShouldNotBeNull();
        found.Url.ShouldBe("/procurement/ordering/rows");
        var procurement = menu.Single(i => i.Url == "/procurement");
        procurement.IsExpanded.ShouldBeTrue();
        procurement.SubItems.Single(i => i.Url == "/procurement/ordering").IsExpanded.ShouldBeTrue();
        procurement.SubItems.Single(i => i.Url == "/procurement/suppliers").IsExpanded.ShouldBeFalse();
        menu.Single(i => i.Url == "/sales").IsExpanded.ShouldBeFalse();
    }

    [Fact]
    public void ExpandTo_Does_Not_Need_Parent()
    {
        var menu = HUICommandPaletteSearchTests.SampleMenu();
        menu.SelectMany(i => i.SubItems).ShouldAllBe(i => i.Parent == null);

        menu.ExpandTo("/sales/orders").ShouldNotBeNull();
        menu.Single(i => i.Url == "/sales").IsExpanded.ShouldBeTrue();
    }

    [Theory]
    [InlineData("procurement/ordering/orders")]
    [InlineData("/Procurement/Ordering/Orders/")]
    [InlineData("/procurement/ordering/orders?id=4#top")]
    public void ExpandTo_Ignores_Slashes_Case_And_Query(string url)
    {
        var menu = HUICommandPaletteSearchTests.SampleMenu();

        menu.ExpandTo(url).ShouldNotBeNull();
    }

    [Theory]
    [InlineData("/nowhere")]
    [InlineData("")]
    public void ExpandTo_Unknown_Url_Returns_Null_And_Changes_Nothing(string url)
    {
        var menu = HUICommandPaletteSearchTests.SampleMenu();

        menu.ExpandTo(url).ShouldBeNull();

        Flatten(menu).ShouldAllBe(i => !i.IsExpanded);
    }

    private static IEnumerable<HUIMenuItem> Flatten(IEnumerable<HUIMenuItem> items) =>
        items.SelectMany(i => new[] { i }.Concat(Flatten(i.SubItems)));
}

public class HUICommandPaletteScopeMatchTests
{
    private sealed class Scope(string title, HUICommandPaletteProviderMode mode, params string[] keywords) : IHUICommandPaletteProvider
    {
        public string GroupTitle => title;
        public string? GroupIcon => null;
        public HUICommandPaletteProviderMode Mode => mode;
        public IReadOnlyList<string> Keywords => keywords;
        public Task<IReadOnlyList<HUICommandPaletteResult>> SearchAsync(string query, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>([]);
    }

    private static readonly Scope SalesOrders = new("Sales orders", HUICommandPaletteProviderMode.Scoped, "so");
    private static readonly Scope Vehicles = new("Vehicles", HUICommandPaletteProviderMode.Scoped, "vin", "reg");
    private static readonly Scope Recent = new("Recent", HUICommandPaletteProviderMode.Global, "rc");

    [Theory]
    [InlineData("", true)]
    [InlineData("sales", true)]
    [InlineData("SALES ORD", true)]
    [InlineData("orders sales", true)]
    [InlineData("so", true)]
    [InlineData("sales vin", false)]
    [InlineData("1002", false)]
    public void MatchesScope_Needs_Every_Word_In_Title_Or_Keywords(string query, bool expected) =>
        HUICommandPaletteSearch.MatchesScope(SalesOrders, query).ShouldBe(expected);

    [Fact]
    public void MatchKeyword_Returns_Provider_And_Query()
    {
        var match = HUICommandPaletteSearch.MatchKeyword([SalesOrders, Vehicles], "  VIN  YV1 23");

        match.ShouldNotBeNull();
        match.Value.Provider.ShouldBe(Vehicles);
        match.Value.Query.ShouldBe("YV1 23");
    }

    [Theory]
    [InlineData("so")]          // No space yet.
    [InlineData("sol 1")]       // Not a whole keyword.
    [InlineData("sales 1002")]  // The title is not a keyword.
    [InlineData("rc 1")]        // Global providers have no scope.
    [InlineData("")]
    public void MatchKeyword_Returns_Null_Without_A_Whole_Scoped_Keyword_And_Space(string query) =>
        HUICommandPaletteSearch.MatchKeyword([SalesOrders, Vehicles, Recent], query).ShouldBeNull();

    [Fact]
    public void MatchKeyword_Allows_Empty_Query()
    {
        var match = HUICommandPaletteSearch.MatchKeyword([SalesOrders], "so ");

        match.ShouldNotBeNull();
        match.Value.Query.ShouldBe(string.Empty);
    }
}
