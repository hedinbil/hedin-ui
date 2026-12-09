using MudBlazor;

namespace Hedin.UI.Demo.Pages.Components.NavMenu.CommandPalette.Examples;

/// <summary>
/// A sample menu for the command palette demo. Every page is a sub-path of the demo page, so opening one stays here.
/// Names such as "Orders" repeat under several groups, as they do in real menus.
/// </summary>
public static class DemoMenu
{
    private const string Base = PageRoute.CommandPalette;

    public static List<HUIMenuItem> Build() =>
    [
        Page("Dashboard", "dashboard", Icons.Material.Outlined.Dashboard),
        Group("Procurement", "procurement",
            Group("Ordering", "procurement/ordering",
                Page("Orders", "procurement/ordering/orders", Icons.Material.Outlined.ShoppingCart),
                Page("Rows", "procurement/ordering/rows")),
            Group("Suppliers", "procurement/suppliers",
                Page("Supplier list", "procurement/suppliers/list"),
                Page("Contracts", "procurement/suppliers/contracts", Icons.Material.Outlined.Description))),
        Group("Sales", "sales",
            Page("Orders", "sales/orders", Icons.Material.Outlined.ShoppingCart),
            Page("Customers", "sales/customers", Icons.Material.Outlined.People),
            Page("Invoices", "sales/invoices", Icons.Material.Outlined.Receipt)),
        // A group with a single child: the menu shows it as "Inventory Stock levels", and so does the palette.
        Group("Inventory", "inventory",
            Page("Stock levels", "inventory/stock-levels", Icons.Material.Outlined.Inventory2)),
        Group("Settings", "settings",
            Page("Users", "settings/users", Icons.Material.Outlined.ManageAccounts),
            Group("Integrations", "settings/integrations",
                Page("Dispatch sync", "settings/integrations/dispatch-sync", Icons.Material.Outlined.Sync),
                Page("Orders", "settings/integrations/orders"),
                Page("Legacy import", "settings/integrations/legacy-import", disabled: true))),
    ];

    private static HUIMenuItem Page(string name, string path, string? icon = null, bool disabled = false) =>
        new(name, $"{Base}/{path}", parentUrl: null, icon: icon, disabled: disabled);

    private static HUIMenuItem Group(string name, string path, params HUIMenuItem[] children)
    {
        var group = new HUIMenuItem(name, $"{Base}/{path}", parentUrl: null);
        group.SubItems.AddRange(children);
        return group;
    }
}
