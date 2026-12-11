using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Quests;

namespace AgrariaOS.Desktop.Windows;

// Desktop journal: same quests as the vanilla QuestLog, shown as a flat
// sortable grid with the selected quest reading in the pane to the right.
// Reward claims, cancellations and read tracking run through the same
// IQuest methods as vanilla so behaviour stays identical.
internal sealed partial class JournalWindow : OsWindow
{
    internal const string WindowId = "Journal";
    internal const int JournalIcon = 47;
    private const int Padding = GridView<JournalRow>.Padding;
    private const int ScrollbarWidth = 10;
    private const int Divider = 4;
    private static readonly Color NewColor = new(238, 210, 126);

    private readonly GridView<JournalRow> grid = new(
        GridColumn<JournalRow>.Create("Quest", 250, 60, row => row.Title, row => row.Title,
            comparer: StringComparer.CurrentCultureIgnoreCase, id: "quest"),
        GridColumn<JournalRow>.Create("Status", 90, 44, row => row.StatusText, row => row.StatusSort,
            drawCell: DrawStatusCell, id: "status"),
        GridColumn<JournalRow>.Create("Time", 80, 40, row => row.TimeText, row => row.TimeSort,
            textColor: UiStyle.Muted, id: "time"),
        GridColumn<JournalRow>.Create("Reward", 96, 44, row => row.RewardText, row => row.RewardSort,
            rightAligned: true, drawCell: DrawRewardCell, id: "reward"));

    private IQuest? selectedQuest;
    private Rectangle listBounds = Rectangle.Empty;
    private Rectangle previewBounds = Rectangle.Empty;
    private Rectangle previewRowsBounds = Rectangle.Empty;
    private Rectangle previewScrollTrack = Rectangle.Empty;
    private Rectangle previewScrollThumb = Rectangle.Empty;
    private Rectangle actionButtonBounds;
    private Action? selectedAction;
    private readonly List<string> previewLines = new();
    private string previewTitle = "";
    private int previewFirstLine;
    private int previewVisibleLines;
    private int? previewScrollDragOffset;

    internal override string Id => WindowId;
    internal override string Title => "Journal";
    internal override string TitleSubtext
    {
        get
        {
            try
            {
                JournalRow[] rows = JournalRow.ReadAll();
                if (rows.Length == 0)
                    return "";
                int fresh = rows.Count(row => row.IsNew);
                int done = rows.Count(row => row.IsComplete);
                string total = rows.Length == 1 ? "1 quest" : $"{rows.Length} quests";
                if (fresh > 0 && done > 0)
                    return $"{total} · {fresh} new · {done} complete";
                if (fresh > 0)
                    return $"{total} · {fresh} new";
                if (done > 0)
                    return $"{total} · {done} complete";
                return total;
            }
            catch { return ""; }
        }
    }
    internal override int Icon => JournalIcon;
    internal override Point DefaultSize => new(760, 480);

    protected override Point GetMinimumSize(ModConfig config)
    {
        int rowHeight = grid.GetRowHeight(Game1.smallFont, config.FontScale);
        int lineHeight = UiText.LineHeight(config.FontScale);
        int listMinHeight = Padding * 2 + rowHeight * 3 + 1;
        int previewMinHeight = Padding * 2 + lineHeight + 4 + lineHeight * 3;
        const int listMinWidth = 240;
        const int previewMinWidth = 200;
        return new(listMinWidth + Divider + previewMinWidth,
            TitleHeight + 2 + Math.Max(listMinHeight, previewMinHeight));
    }

    protected override void DrawContent(SpriteBatch batch, Rectangle contentBounds, ModConfig config)
    {
        JournalRow[] rows;
        try { rows = JournalRow.ReadAll(); }
        catch { rows = Array.Empty<JournalRow>(); }
        grid.SetRows(rows);
        if (rows.Length == 0)
        {
            selectedQuest = null;
            previewLines.Clear();
            previewTitle = "";
            previewFirstLine = 0;
        }
        else if (selectedQuest == null || !rows.Any(row => ReferenceEquals(row.Quest, selectedQuest)))
        {
            selectedQuest = rows[0].Quest;
            previewFirstLine = 0;
            previewScrollDragOffset = null;
        }

        int rowHeight = grid.GetRowHeight(Game1.smallFont, config.FontScale);
        const int listMinWidth = 240;
        const int previewMinWidth = 200;
        listBounds = previewBounds = previewRowsBounds = previewScrollTrack = previewScrollThumb
            = actionButtonBounds = Rectangle.Empty;
        if (contentBounds.Width <= 0 || contentBounds.Height <= 0)
            return;
        Point cursor;
        try { cursor = UiInput.Cursor; }
        catch { cursor = Point.Zero; }

        if (contentBounds.Width < listMinWidth + Divider + previewMinWidth)
        {
            listBounds = contentBounds;
        }
        else
        {
            int listWidth = (contentBounds.Width - Divider) * 55 / 100;
            listWidth = Math.Clamp(listWidth, listMinWidth, contentBounds.Width - Divider - previewMinWidth);
            listBounds = new Rectangle(contentBounds.X, contentBounds.Y, listWidth, contentBounds.Height);
            previewBounds = new Rectangle(contentBounds.X + listWidth + Divider, contentBounds.Y,
                contentBounds.Width - listWidth - Divider, contentBounds.Height);
        }

        grid.Draw(batch, listBounds, rowHeight, config, cursor, "No quests.",
            isSelected: row => ReferenceEquals(row.Quest, selectedQuest));
        if (previewBounds.IsEmpty)
            return;
        batch.Draw(Game1.staminaRect, new Rectangle(listBounds.Right + 1, contentBounds.Y,
            1, contentBounds.Height), UiStyle.Border * config.Opacity);
        DrawPreview(batch, rows, cursor, config);
    }

    internal override void ReceiveContentClick(Point cursor, bool leftClick)
    {
        if (!leftClick)
        {
            grid.ReceiveClick(cursor, leftClick);
            return;
        }
        if (actionButtonBounds.Contains(cursor))
        {
            selectedAction?.Invoke();
            return;
        }
        if (grid.ReceiveClick(cursor, leftClick))
            return;
        if (!listBounds.IsEmpty && listBounds.Contains(cursor))
        {
            JournalRow? row = grid.GetRow(cursor);
            if (row != null)
            {
                IQuest? previous = selectedQuest;
                if (!ReferenceEquals(previous, row.Quest))
                {
                    // Leaving the previous detail dismisses reward-less completions,
                    // exactly as exiting the vanilla quest page does.
                    if (previous != null)
                    {
                        try { previous.OnLeaveQuestPage(); }
                        catch { }
                    }
                    selectedQuest = row.Quest;
                    previewFirstLine = 0;
                    previewScrollDragOffset = null;
                }
                // Mark viewed even when re-clicking the auto-selected row, so the
                // first explicit click clears the New flag like vanilla does.
                try { row.Quest.MarkAsViewed(); }
                catch { }
                try { Game1.dayTimeMoneyBox.DismissQuestPing(); }
                catch { }
            }
            return;
        }
        if (!previewScrollThumb.IsEmpty && previewScrollTrack.Contains(cursor))
        {
            previewScrollDragOffset = ScrollBar.GrabOffset(previewScrollThumb, cursor);
            DragContent(cursor);
        }
    }

    internal override ContextMenuItem[]? GetContextMenuItems(Point cursor) => grid.GetHeaderContextMenuItems(cursor);
    internal override IGridColumns Columns => grid;

    internal override void DragContent(Point cursor)
    {
        grid.Drag(cursor);
        if (previewScrollDragOffset.HasValue && previewScrollTrack.Height > previewScrollThumb.Height)
        {
            previewFirstLine = ScrollBar.RowAt(previewScrollTrack, previewScrollThumb, cursor.Y - previewScrollDragOffset.Value, MaxPreviewFirstLine);
        }
    }

    internal override void EndContentDrag()
    {
        grid.EndDrag();
        previewScrollDragOffset = null;
    }

    internal override void ReceiveScroll(int delta)
    {
        if (delta == 0)
            return;
        Point cursor;
        try { cursor = UiInput.Cursor; }
        catch { return; }
        if (!listBounds.IsEmpty && listBounds.Contains(cursor))
        {
            grid.ReceiveScroll(delta);
            return;
        }
        if (!previewBounds.IsEmpty && previewBounds.Contains(cursor))
        {
            int steps = Math.Max(1, Math.Abs(delta) / 120);
            previewFirstLine = (int)Math.Clamp((long)previewFirstLine - Math.Sign(delta) * steps * 3, 0, MaxPreviewFirstLine);
        }
    }

    private void ClaimSelected()
    {
        if (selectedQuest == null)
            return;
        try
        {
            IQuest quest = selectedQuest;
            if (!quest.ShouldDisplayAsComplete() || !quest.HasMoneyReward())
                return;
            int reward = quest.GetMoneyReward();
            if (reward > 0)
                Game1.player.Money += reward;
            Game1.playSound("purchaseRepeat");
            quest.OnMoneyRewardClaimed();
            try { quest.OnLeaveQuestPage(); }
            catch { }
            previewFirstLine = 0;
            previewScrollDragOffset = null;
        }
        catch { }
    }

    private void CancelSelected()
    {
        if (selectedQuest == null)
            return;
        try
        {
            IQuest quest = selectedQuest;
            if (quest.ShouldDisplayAsComplete() || !quest.CanBeCancelled())
                return;
            if (quest is Quest vanilla)
            {
                vanilla.accepted.Value = false;
                if (vanilla.dailyQuest.Value && vanilla.dayQuestAccepted.Value == Game1.Date.TotalDays)
                    Game1.player.acceptedDailyQuest.Set(newValue: false);
                Game1.player.questLog.Remove(vanilla);
                Game1.playSound("trashcan");
                previewFirstLine = 0;
                previewScrollDragOffset = null;
            }
        }
        catch { }
    }

    private void DismissSelected()
    {
        if (selectedQuest == null)
            return;
        try
        {
            selectedQuest.OnLeaveQuestPage();
            previewFirstLine = 0;
            previewScrollDragOffset = null;
        }
        catch { }
    }

    private static void DrawStatusCell(SpriteBatch batch, JournalRow row, Rectangle bounds, ModConfig config)
    {
        Color color = row.StatusSort switch
        {
            0 => NewColor,
            2 => UiStyle.Positive,
            3 => UiStyle.Negative,
            _ => UiStyle.Muted
        };
        UiText.DrawCell(batch, row.StatusText, bounds, color, config);
    }

    private static void DrawRewardCell(SpriteBatch batch, JournalRow row, Rectangle bounds, ModConfig config)
    {
        Color color = UiStyle.Muted;
        try
        {
            if (row.Quest.ShouldDisplayAsComplete() && row.Quest.HasMoneyReward())
                color = UiStyle.Positive;
            else if (row.RewardSort.HasValue && row.RewardSort.Value > 0)
                color = UiStyle.Primary;
        }
        catch { }
        UiText.DrawCell(batch, row.RewardText, bounds, color, config, rightAligned: true);
    }
}
