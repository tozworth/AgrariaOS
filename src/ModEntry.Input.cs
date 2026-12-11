using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Menus;

namespace AgrariaOS;

partial class ModEntry
{
    private bool ShiftDown => Helper.Input.IsDown(SButton.LeftShift) || Helper.Input.IsDown(SButton.RightShift);

    private void OnButtonPressed(object? sender, ButtonPressedEventArgs e)
    {
        if (e.Button is not (SButton.LeftControl or SButton.RightControl or SButton.LeftAlt or SButton.RightAlt))
        {
            Screen.TargetStroke.Reset();
            Screen.BoxSelectDrag.Reset();
        }
        // New destinations, UI clicks and ordinary controls all release our route first.
        // This only clears a controller we own, never one installed by an event/other mod.
        // Mouse clicks manage the queue themselves (replace vs append); clearing here
        // would drop the queue before an explicit Ctrl+click or auto-queued rock can append.
        if (e.Button is not (SButton.LeftShift or SButton.RightShift or SButton.LeftControl or SButton.RightControl
            or SButton.LeftAlt or SButton.RightAlt or SButton.MouseLeft or SButton.MouseRight))
        {
            // Opening the overview is UI chrome, not a new destination or tool action.
            if (e.Button != config.OverviewKey)
                Screen.Movement.Cancel();
        }
        // Release the modal before evaluating the usual player-free F8 fallback.
        if (e.Button == config.ToggleKey && Game1.activeClickableMenu is NumberEntryMenu numberEntry)
            numberEntry.exitThisMenu(playSound: false);

        if (UsePelicom && !e.IsSuppressed() && e.Button is SButton.MouseLeft or SButton.MouseRight
            && ReceiveDesktopClick(e.Button == SButton.MouseLeft))
        {
            Helper.Input.Suppress(e.Button);
            return;
        }

        if (UsePelicom && e.Button != config.ToggleKey && !e.IsSuppressed()
            && Screen.Desktop.ReceiveKeyboardButton(e.Button, Helper.Input))
        {
            Helper.Input.Suppress(e.Button);
            return;
        }

        if (e.Button is SButton.MouseLeft or SButton.MouseRight && !e.IsSuppressed()
            && (CanSelectCollections || CanClickToMove || CanAppendToQueue) && !UiInput.IsOverHud(UiInput.Cursor))
        {
            Vector2 pixel = e.Cursor.AbsolutePixels;
            Point tile = new((int)MathF.Floor(pixel.X / Game1.tileSize), (int)MathF.Floor(pixel.Y / Game1.tileSize));
            if (e.Button == SButton.MouseLeft)
            {
                HandleWorldLeftClick(pixel, tile);
                return;
            }
            if (!ShiftDown)
            {
                if (CanSelectCollections && config.RightClickDrag == RightClickDragMode.BoxSelect && TryBeginBoxSelectDrag(pixel, tile))
                {
                    Helper.Input.Suppress(e.Button);
                    return;
                }
                if ((CanSelectCollections && TryBeginMachineCollectDrag(pixel, tile))
                    || ((CanClickToMove || CanAppendToQueue) && TryStartRightClickInteract(tile)))
                    Helper.Input.Suppress(e.Button);
            }
        }

        if (UsePelicom && !Game1.IsChatting && !e.IsSuppressed() && e.Button == config.OverviewKey)
        {
            Screen.Desktop.OpenOverview();
            Helper.Input.Suppress(e.Button);
            return;
        }

        if (!patchInstalled || !config.Enabled || !Context.IsWorldReady || !Context.IsPlayerFree || e.Button != config.ToggleKey)
            return;

        Screen.HudActive = !Screen.HudActive;
        Screen.Desktop.InvalidateLayout();
        hardwareCursor.Reset();
        Helper.Input.Suppress(e.Button);
        // Restore click targets before the next input update, including while the HUD is hidden.
        foreach (Toolbar toolbar in Game1.onScreenMenus.OfType<Toolbar>())
        {
            if (!UseCompactToolbar)
                Screen.Toolbar.RestoreLayout(toolbar);
        }
        Monitor.Log(Screen.HudActive ? "Agraria OS HUD enabled." : "Vanilla HUD enabled.", LogLevel.Info);
    }

    private bool ReceiveDesktopClick(bool leftClick)
    {
        Point cursor = UiInput.Cursor;
        if (Screen.Desktop.ReceiveClick(cursor, leftClick, Helper.Input, () =>
        {
            if (Game1.IsChatting || !Screen.Pelicom.isWithinBounds(cursor.X, cursor.Y))
                return false;
            if (leftClick)
                Screen.Pelicom.ReceivePress(cursor);
            else
                Screen.Pelicom.receiveRightClick(cursor.X, cursor.Y);
            return true;
        }))
            return true;
        if (!Game1.IsChatting && Screen.Pelicom.IsInteractive && Screen.StatusReadout.Contains(cursor))
        {
            if (leftClick)
                // Invoke before vanilla hover handling can reposition the clock's controls.
                Game1.dayTimeMoneyBox.receiveLeftClick(cursor.X, cursor.Y);
            else
                Screen.Desktop.ShowContextMenu(cursor,
                    Screen.StatusReadout.GetContextMenuItems(config, SaveConfig),
                    title: "Status readout", isValid: () => UsePelicom && Screen.Pelicom.IsInteractive);
            return true;
        }
        if (!Game1.IsChatting && !UiInput.IsOverHud(cursor))
            Screen.Desktop.FocusWorld();
        return false;
    }

    private void HandleWorldLeftClick(Vector2 pixel, Point tile)
    {
        try
        {
            bool furnitureClick = IsFurnitureLeftClick(Game1.currentLocation, Game1.player, tile);
            if (!furnitureClick && ShiftDown)
                return;
            if (!furnitureClick && CanSelectCollections && TryBeginAnimalHarvestDrag(pixel, tile))
            {
                Helper.Input.Suppress(SButton.MouseLeft);
                return;
            }
            bool moveAllowed = CanClickToMove;
            if ((furnitureClick || moveAllowed) && (furnitureClick
                    || !Helper.Input.IsDown(SButton.LeftControl) && !Helper.Input.IsDown(SButton.RightControl))
                && ShouldUseVanillaLeftClick(Game1.currentLocation, Game1.player, tile))
            {
                // Release our route before vanilla swings or places/picks up furniture.
                // Leave the mouse unsuppressed so native targeting and removal
                // rules run exactly as they do for the keyboard tool binding.
                Screen.Movement.Cancel();
                return;
            }
            bool queued = TryQueueLeftClick(tile);
            bool started = false;
            // Append-only mode (mid-swing) must never Start: that would hijack
            // the swing with a fresh route and wipe the repeat session.
            if (!queued && moveAllowed)
                started = Screen.Movement.Start(tile);
            if (queued || started)
            {
                TryBeginRockMiningDrag(pixel, tile);
                Helper.Input.Suppress(SButton.MouseLeft);
            }
        }
        catch (Exception ex)
        {
            OnClickToMoveFailed(ex);
        }
    }
}
