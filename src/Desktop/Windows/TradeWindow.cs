using AgrariaOS.Configuration;
using AgrariaOS.Integration;
using AgrariaOS.Interactions;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AgrariaOS.Desktop.Windows;

internal sealed partial class TradeWindow : OsWindow
{
    internal const string WindowId = "Trade";
    private const int Padding = GridView<ISalable>.Padding;
    private const int IconSize = ItemGridDrawing.IconSize;
    private readonly LookupAnythingIntegration? lookupAnything;
    private readonly Action<ISalable[]> requestBuy;
    private readonly GridView<ISalable> grid;
    private ShopMenu? shop;
    private uint shopDay;
    private readonly RowSelection<ISalable> selection = new();

    internal ShopMenu? Shop => shop;
    internal string? TransferStatus { get; set; }
    internal bool ContainsDropPoint(Point cursor) => grid.RowsBounds.Contains(cursor);

    internal TradeWindow(ShopMenu initialShop,
        LookupAnythingIntegration? lookupAnything, Action<ISalable[]> requestBuy)
    {
        this.lookupAnything = lookupAnything;
        this.requestBuy = requestBuy;
        grid = new GridView<ISalable>(
            GridColumn<ISalable>.Create("Name", 264, 44, item => item.DisplayName, item => item.DisplayName,
                comparer: StringComparer.CurrentCultureIgnoreCase, drawCell: ItemGridDrawing.DrawNameCell, id: "name"),
            GridColumn<ISalable>.Create("Price", 110, 36, item => shop == null ? "" : TradeActions.PriceText(shop, item),
                item => shop == null ? null : TradeActions.PriceValue(shop, item),
                rightAligned: true, id: "price"),
            GridColumn<ISalable>.Create("Stock", 60, 28, item => shop == null ? "" : TradeActions.StockText(shop, item),
                item => shop == null ? 0 : TradeActions.StockSort(shop, item),
                rightAligned: true, id: "stock"),
            GridColumn<ISalable>.Create("Category", 150, 36, GetCategoryName, GetCategoryName,
                textColor: UiStyle.Muted, comparer: StringComparer.CurrentCultureIgnoreCase, id: "category"));
        ShowShop(initialShop);
    }

    internal void ShowShop(ShopMenu target)
    {
        if (ReferenceEquals(shop, target) && IsValid)
            return;
        EndContentDrag();
        grid.Clear();
        selection.Clear();
        TransferStatus = null;
        shop = target;
        shopDay = Game1.stats.DaysPlayed;
    }

    internal override string Id => WindowId;
    internal override string Title => shop == null ? "Trade" : $"Trade ({shop.ShopId})";
    internal override string TitleSubtext
        => shop == null ? "No shop" : $"{shop.forSale.Count} for sale";
    internal override bool IsValid => shop != null && Context.IsWorldReady
        && Game1.stats.DaysPlayed == shopDay;
    internal override int Icon => UiStyle.InventoryIcon;
    internal override Point DefaultSize => new(600, 420);

    protected override Point GetMinimumSize(ModConfig config)
        => new(320, TitleHeight + 2 + Padding * 2 + grid.GetRowHeight(Game1.smallFont, config.FontScale, IconSize + Padding) * 3 + 1);

    protected override void DrawContent(SpriteBatch batch, Rectangle contentBounds, ModConfig config)
    {
        if (shop == null)
        {
            UiText.DrawCell(batch, "No shop.", contentBounds, UiStyle.Muted, config);
            return;
        }
        grid.SetRows(shop.forSale);
        selection.Refresh(shop.forSale);
        string? footer = TransferStatus ?? (selection.Count > 0 ? $"{selection.Count} selected" : null);
        Point cursor = UiInput.Cursor;
        grid.Draw(batch, contentBounds, grid.GetRowHeight(Game1.smallFont, config.FontScale, IconSize + Padding),
            config, cursor, "Sold out.", selection.Contains, footer);
    }

    internal override void ReceiveContentClick(Point cursor, bool leftClick) => grid.ReceiveClick(cursor, leftClick);
    internal override IGridColumns Columns => grid;
    internal override void DragContent(Point cursor) => grid.Drag(cursor);
    internal override void EndContentDrag() => grid.EndDrag();
    internal override void ReceiveScroll(int delta) => grid.ReceiveScroll(delta);

    internal void DrawDropTarget(SpriteBatch batch, ModConfig config)
        => ItemGridDrawing.DrawDropTarget(batch, grid.RowsBounds, config);

    private static string GetCategoryName(ISalable salable)
        => salable is Item item ? item.getCategoryName() : "";
}
