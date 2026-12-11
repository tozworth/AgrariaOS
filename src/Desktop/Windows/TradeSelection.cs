using Microsoft.Xna.Framework;
using StardewValley;

namespace AgrariaOS.Desktop.Windows;

partial class TradeWindow
{
    internal ISalable? SelectRow(Point cursor, bool control, bool shift)
    {
        if (shop == null)
            return null;
        ISalable? item = grid.GetRow(cursor);
        if (item == null)
        {
            if (grid.RowsBounds.Contains(cursor) && !control && !shift)
            {
                selection.Clear();
                TransferStatus = null;
            }
            return null;
        }
        if (!shop.forSale.Any(current => ReferenceEquals(current, item)))
            return null;
        ISalable[] displayed = grid.Rows.Where(displayed => shop.forSale.Any(current => ReferenceEquals(current, displayed))).ToArray();
        selection.Click(item, displayed, control, shift);
        TransferStatus = null;
        return selection.Contains(item) ? item : null;
    }

    internal void CollapseSelection(ISalable item)
        => selection.SelectOnly(item);

    internal ISalable? GetRowAt(Point cursor) => grid.GetRow(cursor);

    internal Rectangle? GetRowBoundsAt(Point cursor) => grid.GetRowBounds(cursor);

    internal void SelectAll()
    {
        if (shop == null)
            return;
        selection.SelectAll(shop.forSale);
        TransferStatus = null;
    }

    internal ISalable[] SelectedItems => shop == null ? Array.Empty<ISalable>() : selection.InSourceOrder(shop.forSale);
}
