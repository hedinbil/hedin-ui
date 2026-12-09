using System.Security.Claims;
using Bunit;
using Hedin.UI.Tests.Base;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Localization;
using MudBlazor;
using Shouldly;
using static Hedin.UI.Tests.Components.HUICommandPaletteTests.HUICommandPaletteSearchTests;

namespace Hedin.UI.Tests.Components.HUICommandPaletteTests;

public class HUICommandPaletteTests : UiTestBase
{
    private IRenderedComponent<MudDialogProvider> _provider = default!;

    private async Task<IRenderedComponent<MudDialogProvider>> OpenAsync(
        List<HUIMenuItem> items,
        IEnumerable<IHUICommandPaletteProvider>? providers = null,
        bool requireAuthorization = false,
        bool merge = true,
        IHUICommandPaletteProvider? initialScope = null)
    {
        _provider = Render<MudDialogProvider>();
        var dialogService = Services.GetRequiredService<IDialogService>();
        await _provider.InvokeAsync(() => dialogService.ShowAsync<HUICommandPalette>(null,
            new DialogParameters<HUICommandPalette>
            {
                { p => p.Items, items },
                { p => p.Providers, providers ?? [] },
                { p => p.RequireAuthorization, requireAuthorization },
                { p => p.MergeSubItemWithGroup, merge },
                { p => p.ProviderDebounce, TimeSpan.Zero },
                { p => p.InitialScope, initialScope },
            },
            HUICommandPalette.DefaultDialogOptions));
        _provider.WaitForElement(".hui-cp-input");
        return _provider;
    }

    private void Type(string query) => _provider.Find(".hui-cp-input").Input(query);

    private void Key(string key) => _provider.Find(".hui-cp-input").KeyDown(new KeyboardEventArgs { Key = key });

    private List<string> RowTitles() =>
        _provider.FindAll(".hui-cp-row-title").Select(e => e.TextContent).ToList();

    private string SelectedTitle() => _provider.Find(".hui-cp-row-selected .hui-cp-row-title").TextContent;

    [Fact]
    public async Task Shows_First_Pages_When_Opened()
    {
        await OpenAsync(SampleMenu());

        RowTitles().First().ShouldBe("Dashboard");
        RowTitles().Count.ShouldBe(8);
    }

    [Fact]
    public async Task Finds_Page_By_Words_From_Name_And_Path()
    {
        await OpenAsync(SampleMenu());

        Type("ordering orders");

        RowTitles().ShouldBe(["Orders"]);
        _provider.Find(".hui-cp-row-subtitle").TextContent.ShouldBe("Procurement › Ordering");
    }

    [Fact]
    public async Task Shows_No_Results_Message_With_Query()
    {
        await OpenAsync(SampleMenu());

        Type("zzz");

        RowTitles().ShouldBeEmpty();
        _provider.Find(".hui-cp-empty").TextContent.ShouldContain("zzz");
    }

    [Fact]
    public async Task Input_Is_A_Combobox_Pointing_At_The_Selected_Option()
    {
        await OpenAsync(SampleMenu());

        var input = _provider.Find(".hui-cp-input");
        input.GetAttribute("role").ShouldBe("combobox");
        var listId = input.GetAttribute("aria-controls");
        _provider.Find($"#{listId}").GetAttribute("role").ShouldBe("listbox");
        var active = input.GetAttribute("aria-activedescendant");
        _provider.Find($"#{active}").GetAttribute("aria-selected").ShouldBe("true");
    }

    [Fact]
    public async Task Arrow_Keys_Move_Selection_And_Wrap()
    {
        await OpenAsync(SampleMenu());
        Type("orders");
        RowTitles().ShouldBe(["Orders", "Orders", "Customer orders history"]);

        SelectedTitle().ShouldBe("Orders");
        Key("ArrowUp");
        SelectedTitle().ShouldBe("Customer orders history");
        Key("ArrowDown");
        Key("ArrowDown");
        _provider.Find(".hui-cp-row-selected .hui-cp-row-subtitle").TextContent.ShouldBe("Sales");
    }

    [Fact]
    public async Task Enter_Navigates_Expands_Ancestors_And_Closes()
    {
        var menu = SampleMenu();
        // The user collapsed the group by hand.
        menu.Single(i => i.Url == "/procurement").IsExpanded = false;
        await OpenAsync(menu);

        Type("ordering rows");
        Key("Enter");

        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/procurement/ordering/rows");
        var procurement = menu.Single(i => i.Url == "/procurement");
        procurement.IsExpanded.ShouldBeTrue();
        procurement.SubItems.Single(i => i.Url == "/procurement/ordering").IsExpanded.ShouldBeTrue();
        _provider.WaitForAssertion(() => _provider.FindAll(".hui-cp-input").ShouldBeEmpty());
    }

    [Fact]
    public async Task Click_Opens_A_Row()
    {
        await OpenAsync(SampleMenu());
        Type("users");

        _provider.Find(".hui-cp-row").Click();

        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/settings/users");
    }

    [Fact]
    public async Task Merged_Names_Match_The_Menu()
    {
        await OpenAsync(SampleMenu(), merge: true);

        Type("stock");

        RowTitles().ShouldBe(["Inventory Stock levels"]);
    }

    [Fact]
    public async Task Items_With_A_Failing_Policy_Are_Hidden_With_Their_Children()
    {
        Services.AddSingleton<IAuthorizationService>(new PolicyAuthorizationService(denied: "Admin"));
        List<HUIMenuItem> menu =
        [
            Page("Public", "/public", policy: "User"),
            Page("Admin page", "/admin-page", policy: "Admin"),
            GroupWithPolicy("Admin tools", "/tools", "Admin",
                Page("Tool one", "/tools/one"),
                Page("Tool two", "/tools/two")),
        ];

        await OpenAsync(menu, requireAuthorization: true);

        RowTitles().ShouldBe(["Public"]);
    }

    [Fact]
    public async Task Without_RequireAuthorization_All_Policies_Show()
    {
        Services.AddSingleton<IAuthorizationService>(new PolicyAuthorizationService(denied: "Admin"));

        await OpenAsync([Page("Admin page", "/admin-page", policy: "Admin")], requireAuthorization: false);

        RowTitles().ShouldBe(["Admin page"]);
    }

    [Fact]
    public async Task Names_Are_Translated()
    {
        Services.AddSingleton<HUILocalizer>(new MapLocalizer(new() { ["Orders"] = "Beställningar" }));
        await OpenAsync(SampleMenu());

        Type("beställningar");

        RowTitles().ShouldBe(["Beställningar", "Beställningar"]);
    }

    [Fact]
    public async Task Provider_Results_Are_Listed_After_Pages()
    {
        var provider = new FakeProvider((q, _) => Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>(
            [new HUICommandPaletteResult($"PO-{q}", "Supplier", $"/orders/{q}", Monospace: true)]));
        await OpenAsync(SampleMenu(), [provider]);

        Type("orders");

        _provider.WaitForAssertion(() => RowTitles().Last().ShouldBe("PO-orders"));
        _provider.FindAll(".hui-cp-group-title").Select(e => e.TextContent.Trim()).ShouldContain("Fake group");
        _provider.FindAll(".hui-cp-mono").Count.ShouldBe(1);
    }

    [Fact]
    public async Task Provider_Is_Not_Called_Below_Min_Query_Length()
    {
        var provider = new FakeProvider((_, _) => Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>([]));
        await OpenAsync(SampleMenu(), [provider]);

        Type("o");

        provider.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Failing_Provider_Hides_Its_Group_And_Keeps_Pages()
    {
        var provider = new FakeProvider((_, _) => throw new InvalidOperationException("boom"));
        await OpenAsync(SampleMenu(), [provider]);

        Type("orders");

        _provider.WaitForAssertion(() => _provider.FindAll(".hui-cp-spinner").ShouldBeEmpty());
        RowTitles().ShouldBe(["Orders", "Orders", "Customer orders history"]);
        _provider.FindAll(".hui-cp-group-title").Select(e => e.TextContent.Trim()).ShouldBe(["Pages"]);
    }

    [Fact]
    public async Task Stale_Provider_Results_Never_Replace_Newer_Ones()
    {
        var slow = new TaskCompletionSource<IReadOnlyList<HUICommandPaletteResult>>();
        var provider = new FakeProvider((q, _) => q == "ord"
            ? slow.Task // Ignores cancellation and finishes late.
            : Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>([new HUICommandPaletteResult("NEW", null, "/new")]));
        await OpenAsync(SampleMenu(), [provider]);

        Type("ord");
        _provider.WaitForAssertion(() => provider.Calls.ShouldContain("ord"));
        Type("orde");
        _provider.WaitForAssertion(() => RowTitles().ShouldContain("NEW"));

        await _provider.InvokeAsync(() => slow.SetResult([new HUICommandPaletteResult("OLD", null, "/old")]));

        RowTitles().ShouldContain("NEW");
        RowTitles().ShouldNotContain("OLD");
    }

    private static FakeProvider ScopedProvider() => new(
        (q, _) => Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>(
            [new HUICommandPaletteResult($"SO-{q}", "Customer", $"/sales-orders/{q}")]),
        HUICommandPaletteProviderMode.Scoped) { MinQueryLength = 1 };

    private string InputValue() => _provider.Find(".hui-cp-input").GetAttribute("value") ?? string.Empty;

    private bool InScope() => _provider.FindAll(".hui-cp-scope").Count > 0;

    [Fact]
    public async Task Scoped_Provider_Is_Not_Called_For_Page_Searches()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider]);

        Type("orders");

        RowTitles().ShouldBe(["Orders", "Orders", "Customer orders history"]);
        provider.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Scoped_Providers_Are_Offered_When_Opened()
    {
        await OpenAsync(SampleMenu(), [ScopedProvider()]);

        RowTitles().Last().ShouldBe("Search Fake group");
        _provider.FindAll(".hui-cp-group-title").Select(e => e.TextContent.Trim()).ShouldBe(["Pages", "Search in"]);
    }

    [Fact]
    public async Task Typing_The_Scope_Name_Offers_It_And_Tab_Enters_It()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider]);

        Type("fake gr");
        RowTitles().ShouldBe(["Search Fake group"]);
        _provider.Find(".hui-cp-input").GetAttribute("data-tab-scope").ShouldBe("true");

        Key("Tab");

        InScope().ShouldBeTrue();
        _provider.Find(".hui-cp-scope-title").TextContent.ShouldBe("Fake group");
        InputValue().ShouldBe(string.Empty);
        _provider.Find(".hui-cp-input").GetAttribute("data-scoped").ShouldBe("true");
        _provider.Find(".hui-cp-input").GetAttribute("placeholder").ShouldBe("Search Fake group…");
        _provider.Find(".hui-cp-empty").TextContent.ShouldBe("Type to search Fake group");
        provider.Calls.ShouldBeEmpty();

        Type("10021");

        _provider.WaitForAssertion(() => RowTitles().ShouldBe(["SO-10021"]));
        provider.Calls.ShouldBe(["10021"]);
    }

    [Fact]
    public async Task Inside_A_Scope_Pages_And_Other_Providers_Are_Not_Searched()
    {
        var scoped = ScopedProvider();
        var global = new FakeProvider((_, _) => Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>([]));
        await OpenAsync(SampleMenu(), [scoped, global], initialScope: scoped);

        Type("orders");

        _provider.WaitForAssertion(() => RowTitles().ShouldBe(["SO-orders"]));
        global.Calls.ShouldBeEmpty();
    }

    [Fact]
    public async Task Tab_Enters_The_Offered_Scope_Even_When_A_Page_Is_Selected()
    {
        var provider = new FakeProvider(
            (_, _) => Task.FromResult<IReadOnlyList<HUICommandPaletteResult>>([]),
            HUICommandPaletteProviderMode.Scoped) { GroupTitle = "Sales orders" };
        await OpenAsync(SampleMenu(), [provider]);

        Type("orders");
        SelectedTitle().ShouldBe("Orders");
        RowTitles().Last().ShouldBe("Search Sales orders");

        Key("Tab");

        InScope().ShouldBeTrue();
        _provider.Find(".hui-cp-scope-title").TextContent.ShouldBe("Sales orders");
    }

    [Fact]
    public async Task Tab_Does_Nothing_With_An_Empty_Query_On_A_Page_Row()
    {
        await OpenAsync(SampleMenu(), [ScopedProvider()]);

        Key("Tab");

        InScope().ShouldBeFalse();
    }

    [Fact]
    public async Task Enter_On_The_Scope_Row_Enters_It()
    {
        await OpenAsync(SampleMenu(), [ScopedProvider()]);

        Type("fake");
        Key("Enter");

        InScope().ShouldBeTrue();
    }

    [Fact]
    public async Task Keyword_And_Space_Enters_The_Scope_With_The_Rest()
    {
        var provider = ScopedProvider();
        provider.Keywords = ["fg"];
        await OpenAsync(SampleMenu(), [provider]);

        Type("fg 10021");

        InScope().ShouldBeTrue();
        InputValue().ShouldBe("10021");
        _provider.WaitForAssertion(() => provider.Calls.ShouldBe(["10021"]));
    }

    [Fact]
    public async Task Keyword_Without_Space_Does_Not_Enter_The_Scope()
    {
        var provider = ScopedProvider();
        provider.Keywords = ["fg"];
        await OpenAsync(SampleMenu(), [provider]);

        Type("fg");

        InScope().ShouldBeFalse();
        RowTitles().ShouldBe(["Search Fake group"]);
    }

    [Fact]
    public async Task Query_Without_Pages_Offers_To_Search_Scopes_For_It()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider]);

        Type("10021");

        RowTitles().ShouldBe(["Search Fake group for \"10021\""]);
        _provider.FindAll(".hui-cp-empty").ShouldBeEmpty();
        provider.Calls.ShouldBeEmpty();

        Key("Enter");

        InScope().ShouldBeTrue();
        InputValue().ShouldBe("10021");
        _provider.WaitForAssertion(() => RowTitles().ShouldBe(["SO-10021"]));
    }

    [Fact]
    public async Task Backspace_On_Empty_Input_Leaves_The_Scope()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider], initialScope: provider);
        InScope().ShouldBeTrue();

        Key("Backspace");

        InScope().ShouldBeFalse();
        RowTitles().First().ShouldBe("Dashboard");
    }

    [Fact]
    public async Task Backspace_With_Text_Stays_In_The_Scope()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider], initialScope: provider);

        Type("1");
        Key("Backspace");

        InScope().ShouldBeTrue();
    }

    [Fact]
    public async Task Clear_Button_And_Escape_Leave_The_Scope()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider], initialScope: provider);

        _provider.Find(".hui-cp-scope-clear").Click();
        InScope().ShouldBeFalse();

        Type("fake");
        Key("Tab");
        InScope().ShouldBeTrue();

        var palette = _provider.FindComponent<HUICommandPalette>();
        await palette.InvokeAsync(() => palette.Instance.ExitScopeFromKey());
        InScope().ShouldBeFalse();
        _provider.FindAll(".hui-command-palette").Count.ShouldBe(1); // Still open.
    }

    [Fact]
    public async Task Tab_Is_Left_Alone_When_No_Scope_Is_Offered()
    {
        await OpenAsync(SampleMenu(), [ScopedProvider()]);

        Type("dashboard");

        _provider.Find(".hui-cp-input").GetAttribute("data-tab-scope").ShouldBe("false");
        Key("Tab");
        InScope().ShouldBeFalse();
    }

    [Fact]
    public async Task Initial_Scope_Need_Not_Be_In_Providers()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), initialScope: provider);

        InScope().ShouldBeTrue();
        Type("7");
        _provider.WaitForAssertion(() => RowTitles().ShouldBe(["SO-7"]));
    }

    [Fact]
    public async Task Scope_Result_Navigates_And_Closes()
    {
        var provider = ScopedProvider();
        await OpenAsync(SampleMenu(), [provider], initialScope: provider);

        Type("7");
        _provider.WaitForAssertion(() => RowTitles().ShouldBe(["SO-7"]));
        Key("Enter");

        Services.GetRequiredService<NavigationManager>().Uri.ShouldEndWith("/sales-orders/7");
        _provider.FindAll(".hui-command-palette").ShouldBeEmpty();
    }

    private sealed class FakeProvider(
        Func<string, CancellationToken, Task<IReadOnlyList<HUICommandPaletteResult>>> search,
        HUICommandPaletteProviderMode mode = HUICommandPaletteProviderMode.Global)
        : IHUICommandPaletteProvider
    {
        public List<string> Calls { get; } = [];
        public string GroupTitle { get; init; } = "Fake group";
        public string? GroupIcon => null;
        public HUICommandPaletteProviderMode Mode => mode;
        public int MinQueryLength { get; init; } = 2;
        public IReadOnlyList<string> Keywords { get; set; } = [];

        public Task<IReadOnlyList<HUICommandPaletteResult>> SearchAsync(string query, CancellationToken ct)
        {
            Calls.Add(query);
            return search(query, ct);
        }
    }

    private sealed class PolicyAuthorizationService(string denied) : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements) =>
            Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName) =>
            Task.FromResult(policyName == denied ? AuthorizationResult.Failed() : AuthorizationResult.Success());
    }

    private sealed class MapLocalizer(Dictionary<string, string> map) : HUILocalizer
    {
        public override LocalizedString this[string key] =>
            map.TryGetValue(key, out var value) ? new(key, value, false) : new(key, key, true);
    }
}
