using AgrariaOS.UI;
using AgrariaOS.Configuration;
using AgrariaOS.Hud;
using AgrariaOS.Movement;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;

namespace AgrariaOS;

public sealed partial class ModEntry
{
    private bool TryBeginBoxSelectDrag(Vector2 pixel, Point tile)
    {
        if (Screen.WorldInteractionsFailed || Game1.player.ActiveObject is StardewValley.Objects.Furniture
            || !Game1.currentLocation.isTileOnMap(tile) || HasManualMovement())
            return false;
        Screen.BoxSelectDrag.Begin(Game1.currentLocation, Game1.player, Game1.stats.DaysPlayed, pixel);
        Game1.player.Halt();
        return true;
    }

    private void UpdateBoxSelectDrag()
    {
        BoxSelectDrag drag = Screen.BoxSelectDrag;
        if (!drag.IsActive)
            return;
        // Check cancellation before release, so a release over UI or after a warp
        // never commits a stale box. Suppression lasts until physical release.
        if (!CanContinueWorldDrag || Screen.WorldInteractionsFailed || config.RightClickDrag != RightClickDragMode.BoxSelect
            || !drag.Matches(Game1.currentLocation, Game1.player, Game1.stats.DaysPlayed) || IsOverDragBlockingUi())
        {
            drag.Reset();
            return;
        }
        try
        {
            drag.Update(Helper.Input.GetCursorPosition().AbsolutePixels);
            if (UiInput.IsHeld(Helper.Input, SButton.MouseRight))
            {
                Helper.Input.Suppress(SButton.MouseRight);
                return;
            }
            GameLocation here = Game1.currentLocation;
            Farmer who = Game1.player;
            InteractRequest? Probe(Point tile) => InteractProbe.TryResolveCollection(here, who, tile)
                ?? InteractProbe.TryResolve(here, who, tile, includeInRange: true);
            bool box = drag.HasDragged;
            Point anchor = drag.AnchorTile;
            var requests = box
                ? drag.ResolveTargets(new Rectangle(0, 0, here.Map.Layers[0].LayerWidth, here.Map.Layers[0].LayerHeight), Probe)
                : Array.Empty<InteractRequest>();
            // Release our pause before starting work. A click without a drag keeps
            // the usual single-target action, but dispatches it on mouse release.
            drag.Reset();
            if (box)
            {
                if (requests.Count > 0)
                    Screen.Movement.EnqueueInteractions(requests);
            }
            else if (Probe(anchor) is { } request)
                Screen.Movement.EnqueueInteract(request, anchor, startImmediately: CanClickToMove);
            else
            {
                bool previous = Screen.RightClickAction;
                Screen.RightClickAction = true;
                try { TryShowLookupWorldMenu(); }
                finally { Screen.RightClickAction = previous; }
            }
        }
        catch (Exception ex)
        {
            OnClickToMoveFailed(ex);
        }
    }

    private void DrawBoxSelectDrag(SpriteBatch batch)
    {
        BoxSelectDrag drag = Screen.BoxSelectDrag;
        if (!UsePelicom || Screen.ClickToMoveFailed || !Context.IsWorldReady || !drag.IsActive || !drag.HasDragged)
            return;
        Rectangle world = drag.Bounds;
        Vector2 local = Game1.GlobalToLocal(Game1.viewport, new Vector2(world.X, world.Y));
        BoxSelectRenderer.Draw(batch, new Rectangle((int)local.X, (int)local.Y, world.Width, world.Height),
            new Rectangle(0, 0, Game1.viewport.Width, Game1.viewport.Height));
    }
}
