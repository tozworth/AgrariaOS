using AgrariaOS.Configuration;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Objects;
using StardewValley.Tools;

namespace AgrariaOS.UI;

internal static class ItemGridDrawing
{
    internal const int IconSize = 20;
    private const int Padding = GridView<Item>.Padding;

    internal static void DrawNameCell(SpriteBatch batch, ISalable salable, Rectangle bounds, ModConfig config)
    {
        if (salable is Item item)
            DrawItemIcon(batch, item, new Rectangle(bounds.X + Padding,
                bounds.Y + (bounds.Height - IconSize) / 2, IconSize, IconSize), config.Opacity);
        bounds.X += IconSize + Padding;
        bounds.Width -= IconSize + Padding;
        UiText.DrawCell(batch, salable.DisplayName, bounds, UiStyle.Primary, config);
    }

    internal static void DrawItemIcon(SpriteBatch batch, Item item, Rectangle bounds, float opacity)
    {
        // Registry sprites fit inside the cell without vanilla's 64px recipe/bar overlays.
        // Keep normal 16px item sprites at their native size and fit larger item types.
        var data = ItemRegistry.GetDataOrErrorItem(item is MeleeWeapon weapon ? weapon.GetDrawnItemId() : item.QualifiedItemId);
        Rectangle source = data.GetSourceRect(0, GetIconSpriteIndex(item));
        float scale = Math.Min((float)bounds.Width / source.Width, (float)bounds.Height / source.Height);
        if (scale >= 1)
            scale = MathF.Floor(scale);
        int width = Math.Max(1, (int)(source.Width * scale));
        int height = Math.Max(1, (int)(source.Height * scale));
        Rectangle destination = new(bounds.X + (bounds.Width - width) / 2, bounds.Y + (bounds.Height - height) / 2, width, height);
        Color tint = item is ColoredObject colored && colored.ColorSameIndexAsParentSheetIndex ? colored.color.Value : Color.White;
        batch.Draw(data.GetTexture(), destination, source, tint * opacity);
        if (item is ColoredObject overlay && !overlay.ColorSameIndexAsParentSheetIndex)
            batch.Draw(data.GetTexture(), destination, data.GetSourceRect(1, item.ParentSheetIndex), overlay.color.Value * opacity);

        if (item.Quality > 0)
        {
            Rectangle star = item.Quality < 4 ? new Rectangle(338 + (item.Quality - 1) * 8, 400, 8, 8) : new Rectangle(346, 392, 8, 8);
            batch.Draw(Game1.mouseCursors, new Rectangle(bounds.Right - 8, bounds.Bottom - 8, 8, 8), star, Color.White * opacity);
        }
    }

    private static int? GetIconSpriteIndex(Item item)
        // Object menu sprites support per-instance indices. Tools use the registry's
        // default sprite; their legacy ParentSheetIndex addresses a different layout.
        => item is StardewValley.Object ? item.ParentSheetIndex : null;

    internal static void DrawDrag(SpriteBatch batch, Point cursor, ISalable[] draggedItems, string noun, bool validDrop, ModConfig config)
    {
        int count = draggedItems.Length;
        if (count == 0)
            return;
        string label = $"{count} {noun}{(count == 1 ? "" : "s")}";
        int width = (int)MathF.Ceiling(UiText.Measure(label).X * config.FontScale) + IconSize + Padding * 4 + 1;
        Rectangle badge = new(cursor.X + 16, cursor.Y + 16, Math.Min(width, Game1.uiViewport.Width),
            Math.Max(IconSize + Padding, UiText.LineHeight(config.FontScale)) + Padding * 2);
        badge.X = Math.Clamp(badge.X, 0, Math.Max(0, Game1.uiViewport.Width - badge.Width));
        badge.Y = Math.Clamp(badge.Y, 0, Math.Max(0, Game1.uiViewport.Height - badge.Height));
        batch.Draw(Game1.staminaRect, badge, UiStyle.Background * config.Opacity);
        UiStyle.DrawBorder(batch, badge, config.Opacity);
        if (draggedItems[0] is Item firstItem)
            DrawItemIcon(batch, firstItem, new Rectangle(badge.X + Padding,
                badge.Y + (badge.Height - IconSize) / 2, IconSize, IconSize), config.Opacity);
        Rectangle textBounds = new(badge.X + IconSize + Padding, badge.Y, badge.Width - IconSize - Padding, badge.Height);
        UiText.DrawCell(batch, label, textBounds,
            validDrop ? UiStyle.Positive : UiStyle.Muted, config);
    }

    internal static void DrawDropTarget(SpriteBatch batch, Rectangle rowsBounds, ModConfig config)
    {
        Color color = UiStyle.Positive * config.Opacity;
        batch.Draw(Game1.staminaRect, new Rectangle(rowsBounds.X, rowsBounds.Y, rowsBounds.Width, 1), color);
        batch.Draw(Game1.staminaRect, new Rectangle(rowsBounds.X, rowsBounds.Bottom - 1, rowsBounds.Width, 1), color);
    }
}
