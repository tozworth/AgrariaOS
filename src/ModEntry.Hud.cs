using AgrariaOS.Desktop;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;

namespace AgrariaOS;

partial class ModEntry
{
    private bool UseCompactToolbar => toolbarPatchInstalled && config.Enabled && Screen.HudActive && Context.IsWorldReady;

    private bool UsePelicom => patchInstalled && config.Enabled && Screen.HudActive && Context.IsWorldReady;

    private void UpdateHardwareCursor()
    {
        // Stardew disables hardware cursors in split screen. Only the primary screen
        // manages the process-wide cursor so another screen can't overwrite it.
        if (Context.ScreenId != 0)
            return;
        if (!UsePelicom || !Game1.options.hardwareCursor || !Game1.game1.IsActiveNoOverlay)
        {
            hardwareCursor.Reset();
            return;
        }
        Point cursor = UiInput.Cursor;
        if (Screen.Pelicom.isWithinBounds(cursor.X, cursor.Y) && !Screen.Desktop.IsContextMenuOpen)
        {
            hardwareCursor.Reset();
            return;
        }
        WindowResizeEdges edges = Screen.Desktop.GetResizeCursorEdges(cursor);
        bool textField = edges == WindowResizeEdges.None && Screen.Desktop.IsTextFieldHovered(cursor);
        hardwareCursor.Update(edges, textField);
    }

    private void RestoreVanillaHud(string operation, Exception error)
    {
        Screen.HudActive = false;
        hardwareCursor.Reset();
        Monitor.Log($"{operation} failed; restored the vanilla HUD.\n{error}", LogLevel.Error);
    }

    private bool UseTextVitals => vitalsPatchInstalled && UseCompactToolbar
        && Game1.onScreenMenus.OfType<Toolbar>().Any();
}
