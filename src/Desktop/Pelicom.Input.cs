using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;

namespace AgrariaOS.Desktop;

partial class Pelicom
{
    private const int DragThreshold = 6;

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (!IsInteractive || !drawnBounds.Contains(x, y))
            return;
        for (int i = 0; i < Entries.Length; i++)
        {
            if (!drawnSlots[i].IsEmpty && drawnSlots[i].Contains(x, y))
            {
                ActivateEntry(i);
                return;
            }
        }
    }

    public override void receiveRightClick(int x, int y, bool playSound = true)
    {
        if (isWithinBounds(x, y))
        {
            CancelPress();
            desktop.ShowContextMenu(new Point(x, y), new[]
            {
                new ContextMenuItem("Reset icon order", () => ResetOrder())
            });
        }
    }

    private void ActivateEntry(int entry)
    {
        if (!IsInteractive)
            return;
        DesktopApp app = Entries[entry];
        if (app.WindowId == null || !desktop.TryMinimize(app.WindowId))
            app.Open();
    }

    internal bool ReceivePress(Point cursor)
    {
        if (!IsInteractive || !drawnBounds.Contains(cursor.X, cursor.Y))
            return false;
        pressedOnStrip = true;
        pressCursor = cursor;
        pressedEntry = null;
        for (int i = 0; i < Entries.Length; i++)
        {
            if (!drawnSlots[i].IsEmpty && drawnSlots[i].Contains(cursor.X, cursor.Y))
            {
                pressedEntry = i;
                break;
            }
        }
        dragging = false;
        dropPosition = null;
        return true;
    }

    internal void Update(IInputHelper input, bool contextMenuOpen)
    {
        UpdateAutoHide(input, contextMenuOpen);
        if (!pressedOnStrip)
            return;
        if (!IsInteractive)
        {
            CancelPress();
            return;
        }
        bool held;
        try { held = UiInput.IsHeld(input, SButton.MouseLeft); }
        catch { held = false; }
        if (!held)
        {
            int? entry = pressedEntry;
            bool wasDragging = dragging;
            int? drop = dropPosition;
            bool intoEndGroup = dropInEndGroup;
            pressedOnStrip = false;
            pressedEntry = null;
            dragging = false;
            dropPosition = null;
            if (wasDragging)
            {
                if (entry.HasValue && drop.HasValue)
                    CommitReorder(entry.Value, drop.Value, intoEndGroup);
            }
            else if (entry.HasValue)
                ActivateEntry(entry.Value);
            return;
        }
        if (!pressedEntry.HasValue)
            return;
        if (!dragging)
        {
            Point cursor = UiInput.Cursor;
            if (Math.Abs(cursor.X - pressCursor.X) < DragThreshold && Math.Abs(cursor.Y - pressCursor.Y) < DragThreshold)
                return;
            dragging = true;
        }
        UpdateDropPosition();
    }

    private void UpdateAutoHide(IInputHelper input, bool contextMenuOpen)
    {
        if (!IsInteractive)
        {
            autoHide.Reset();
            return;
        }
        Point cursor = UiInput.Cursor;
        // A window resize/drag or world press reaching the edge must not summon the rail.
        bool outsidePress = !pressedOnStrip && (UiInput.IsHeld(input, SButton.MouseLeft)
            || UiInput.IsHeld(input, SButton.MouseRight));
        bool hover = !outsidePress && Game1.game1.IsActiveNoOverlay && !Game1.IsChatting
            && (GetRevealBounds().Contains(cursor) || drawnBounds.Contains(cursor) || pendingTooltip.Contains(cursor));
        autoHide.Update(Game1.currentGameTime.ElapsedGameTime.TotalSeconds, config.PelicomAutoHide,
            hover || pressedOnStrip || contextMenuOpen);
    }

    private void CancelPress()
    {
        pressedOnStrip = false;
        pressedEntry = null;
        dragging = false;
        dropPosition = null;
    }

    private void UpdateDropPosition()
    {
        if (!pressedEntry.HasValue)
        {
            dropPosition = null;
            return;
        }
        Point cursor = UiInput.Cursor;
        List<int> order = GetDisplayOrder(out int endCount);
        int split = order.Count - endCount;
        if (order.IndexOf(pressedEntry.Value) < split)
            split--;
        order.Remove(pressedEntry.Value);
        bool horizontal;
        try { horizontal = GetPosition(config) is PelicomEdge.Top or PelicomEdge.Bottom; }
        catch { horizontal = false; }
        int cursorAxis = horizontal ? cursor.X : cursor.Y;
        dropInEndGroup = cursorAxis >= drawnEndStart;
        int groupStart = dropInEndGroup ? split : 0;
        int groupEnd = dropInEndGroup ? order.Count : split;
        for (int pos = groupStart; pos < groupEnd; pos++)
        {
            Rectangle slot = drawnSlots[order[pos]];
            if (slot.IsEmpty)
                continue;
            int center = horizontal ? slot.Center.X : slot.Center.Y;
            if (cursorAxis < center)
            {
                dropPosition = pos;
                return;
            }
        }
        dropPosition = groupEnd;
    }
}
