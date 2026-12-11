using AgrariaOS.UI;
using AgrariaOS.Movement;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace AgrariaOS;

public sealed partial class ModEntry
{
    private bool TryBeginMachineCollectDrag(Vector2 pixel, Point tile)
    {
        try
        {
            if (Screen.WorldInteractionsFailed || Game1.player.ActiveObject is StardewValley.Objects.Furniture)
                return false;
            return TryBeginInteractionStroke(TargetStrokeKind.Collect, pixel, tile);
        }
        catch (Exception ex)
        {
            OnClickToMoveFailed(ex);
            return true;
        }
    }

    private bool TryBeginAnimalHarvestDrag(Vector2 pixel, Point tile)
        => !HasManualMovement() && TryBeginInteractionStroke(TargetStrokeKind.HarvestAnimal, pixel, tile);

    private static InteractRequest? ProbeStroke(TargetStrokeKind kind, Point tile)
        => kind == TargetStrokeKind.HarvestAnimal
            ? InteractProbe.TryResolveAnimalHarvest(Game1.currentLocation, Game1.player, tile)
            : InteractProbe.TryResolveCollection(Game1.currentLocation, Game1.player, tile);

    private bool TryBeginInteractionStroke(TargetStrokeKind kind, Vector2 pixel, Point tile)
    {
        InteractRequest? request = ProbeStroke(kind, tile);
        if (request == null || (!Screen.Movement.HasQueuedRequest(request)
            && !Screen.Movement.EnqueueInteract(request, tile, startImmediately: CanClickToMove)))
            return false;
        Screen.TargetStroke.Begin(Game1.currentLocation, Game1.player, Game1.stats.DaysPlayed, pixel, kind, request.Tool);
        return true;
    }

    private void TryBeginRockMiningDrag(Vector2 pixel, Point tile)
    {
        if (!HasManualMovement() && ToolTarget.ResolveRock(Game1.currentLocation, Game1.player, tile) != null)
            Screen.TargetStroke.Begin(Game1.currentLocation, Game1.player, Game1.stats.DaysPlayed, pixel, TargetStrokeKind.Mine);
    }

    private bool CanContinueWorldDrag => CanSelectCollections && !ShiftDown && !HasManualMovement()
        && Game1.activeClickableMenu == null;

    private bool IsOverDragBlockingUi()
    {
        Point cursor = UiInput.Cursor;
        return Screen.Desktop.IsOverWindow(cursor) || UiInput.IsOverHud(cursor);
    }

    private void UpdateTargetStroke()
    {
        TargetStroke stroke = Screen.TargetStroke;
        if (!stroke.IsActive)
            return;
        SButton button = stroke.Kind == TargetStrokeKind.Collect ? SButton.MouseRight : SButton.MouseLeft;
        if (!UiInput.IsHeld(Helper.Input, button) || !CanContinueWorldDrag
            || (stroke.Kind == TargetStrokeKind.Collect && Screen.WorldInteractionsFailed)
            || (stroke.Kind == TargetStrokeKind.HarvestAnimal && Game1.player.CurrentTool != stroke.Tool)
            || !stroke.Matches(Game1.currentLocation, Game1.player, Game1.stats.DaysPlayed) || IsOverDragBlockingUi())
        {
            stroke.Reset();
            return;
        }
        try
        {
            Helper.Input.Suppress(button);
            foreach (Point tile in stroke.Sample(Helper.Input.GetCursorPosition().AbsolutePixels))
            {
                if (stroke.Kind == TargetStrokeKind.Mine)
                    Screen.Movement.EnqueueRock(tile, startImmediately: CanClickToMove);
                else if (ProbeStroke(stroke.Kind, tile) is { } request && !Screen.Movement.HasQueuedRequest(request))
                    Screen.Movement.EnqueueInteract(request, tile, startImmediately: CanClickToMove);
            }
        }
        catch (Exception ex)
        {
            OnClickToMoveFailed(ex);
        }
    }
}
