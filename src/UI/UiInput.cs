using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace AgrariaOS.UI;

internal static class UiInput
{
    internal static Point Cursor => new(Game1.getMouseX(ui_scale: true), Game1.getMouseY(ui_scale: true));

    internal static bool IsOverHud(Point cursor) => Game1.onScreenMenus.Any(menu =>
        (Game1.IsHudDrawn || menu == Game1.chatBox) && menu.isWithinBounds(cursor.X, cursor.Y));

    // SMAPI keeps a button suppressed until physical release. IsDown alone misses those ticks.
    internal static bool IsHeld(IInputHelper input, SButton button) => input.IsDown(button) || input.IsSuppressed(button);
}
