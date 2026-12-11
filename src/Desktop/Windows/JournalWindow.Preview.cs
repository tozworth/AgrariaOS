using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using System.Globalization;

namespace AgrariaOS.Desktop.Windows;

partial class JournalWindow
{
    private void DrawPreview(SpriteBatch batch, JournalRow[] rows, Point cursor, ModConfig config)
    {
        previewRowsBounds = previewScrollTrack = previewScrollThumb = Rectangle.Empty;
        actionButtonBounds = Rectangle.Empty;
        if (rows.Length == 0)
        {
            DrawCenteredText(batch, "No quests.", previewBounds, UiStyle.Muted, config);
            return;
        }
        JournalRow? selected = rows.FirstOrDefault(row => ReferenceEquals(row.Quest, selectedQuest));
        if (selected == null)
        {
            DrawCenteredText(batch, "Select a quest.", previewBounds, UiStyle.Muted, config);
            return;
        }
        IQuest quest = selected.Quest;

        int lineHeight = UiText.LineHeight(config.FontScale);
        int rowWidth = Math.Max(0, previewBounds.Width - Padding * 2 - ScrollbarWidth);
        RefreshPreview(selected, Math.Max(0, rowWidth - 1), config);
        int headerHeight = lineHeight + 4;

        (string label, selectedAction) = GetQuestAction(quest);
        int actionHeight = selectedAction == null ? 0 : Math.Max(26, lineHeight + Padding * 2);
        if (actionHeight > 0)
        {
            var footer = new Rectangle(previewBounds.X, previewBounds.Bottom - actionHeight, previewBounds.Width, actionHeight);
            DrawAction(batch, footer, label, config, cursor);
        }
        int availableHeight = Math.Max(0, previewBounds.Height - Padding * 2 - headerHeight - 4 - actionHeight);
        previewVisibleLines = availableHeight / Math.Max(1, lineHeight);
        previewFirstLine = Math.Clamp(previewFirstLine, 0, MaxPreviewFirstLine);
        previewRowsBounds = new Rectangle(previewBounds.X + Padding,
            previewBounds.Y + Padding + headerHeight + 4, rowWidth, previewVisibleLines * lineHeight);
        previewScrollTrack = new Rectangle(previewRowsBounds.Right + 3, previewRowsBounds.Y,
            ScrollbarWidth - 4, previewRowsBounds.Height);
        if (MaxPreviewFirstLine > 0 && previewScrollTrack.Height > 0)
        {
            previewScrollThumb = ScrollBar.GetThumb(previewScrollTrack, previewFirstLine, previewVisibleLines, previewLines.Count);
            ScrollBar.Draw(batch, previewScrollTrack, previewScrollThumb, config.Opacity);
        }

        string title = UiText.Fit(previewTitle, Math.Max(0, previewBounds.Width - Padding * 2 - 1), config.FontScale);
        if (!string.IsNullOrEmpty(title) && lineHeight + 1 <= headerHeight)
            UiText.DrawBold(batch, title, new Vector2(previewBounds.X + Padding, previewBounds.Y + Padding),
                UiStyle.Primary, config);
        for (int i = previewFirstLine; i < Math.Min(previewLines.Count, previewFirstLine + previewVisibleLines); i++)
        {
            string line = previewLines[i];
            if (string.IsNullOrEmpty(line))
                continue;
            int y = previewRowsBounds.Y + (i - previewFirstLine) * lineHeight;
            UiText.Draw(batch, line, new Vector2(previewRowsBounds.X, y), UiStyle.Primary, config);
        }
    }

    private int MaxPreviewFirstLine => Math.Max(0, previewLines.Count - previewVisibleLines);

    private void RefreshPreview(JournalRow selected, int textWidth, ModConfig config)
    {
        // Rebuild every frame so objective progress, timers and rewards stay
        // live. Preserve the scroll offset unless the selection changed.
        IQuest quest = selected.Quest;
        bool selectionChanged = !ReferenceEquals(quest, refreshQuest);
        int previousFirstLine = previewFirstLine;
        refreshQuest = quest;
        previewLines.Clear();
        try { previewTitle = quest.GetName() ?? ""; }
        catch { previewTitle = ""; }
        if (textWidth <= 0)
        {
            previewFirstLine = selectionChanged ? 0 : previousFirstLine;
            return;
        }

        var paragraphs = new List<string>();
        try
        {
            if (quest.IsTimedQuest() && quest.GetDaysLeft() > 0)
                paragraphs.Add(GetDaysLeftText(quest));
        }
        catch { }
        try
        {
            string description = quest.GetDescription() ?? "";
            foreach (string part in description.Replace('^', '\n').Split('\n'))
            {
                string cleaned = string.Join(" ", part.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
                if (!string.IsNullOrEmpty(cleaned))
                    paragraphs.Add(cleaned);
            }
        }
        catch { }
        try
        {
            List<string> objectives = quest.GetObjectiveDescriptions() ?? new();
            SpecialOrder? order = quest as SpecialOrder;
            for (int i = 0; i < objectives.Count; i++)
            {
                string objective = objectives[i]?.Trim() ?? "";
                if (string.IsNullOrEmpty(objective))
                    continue;
                if (order != null && i < order.objectives.Count)
                {
                    var detail = order.objectives[i];
                    try
                    {
                        if (detail.GetMaxCount() > 1 && detail.ShouldShowProgress())
                            objective += $" ({detail.GetCount()}/{detail.GetMaxCount()})";
                        else if (detail.IsComplete())
                            objective += " (Done)";
                    }
                    catch { }
                }
                paragraphs.Add("- " + objective);
            }
        }
        catch { }
        try
        {
            if (quest.ShouldDisplayAsComplete())
            {
                string complete = GetCompleteText();
                if (!string.IsNullOrEmpty(complete))
                    paragraphs.Add(complete);
                if (quest.HasMoneyReward())
                {
                    int amount = quest.GetMoneyReward();
                    paragraphs.Add($"Reward: {amount.ToString("N0", CultureInfo.InvariantCulture)} g");
                }
                else if (quest is Quest vanilla && !string.IsNullOrEmpty(vanilla.rewardDescription.Value)
                    && vanilla.rewardDescription.Value.Length > 2)
                {
                    paragraphs.Add($"Reward: {vanilla.rewardDescription.Value}");
                }
            }
            else if (quest.GetMoneyReward() > 0)
            {
                // Show the pending payout like the vanilla detail does on completion.
                int amount = quest.GetMoneyReward();
                paragraphs.Add($"Reward: {amount.ToString("N0", CultureInfo.InvariantCulture)} g");
            }
            else if (quest is Quest pending && !string.IsNullOrEmpty(pending.rewardDescription.Value)
                && pending.rewardDescription.Value.Length > 2)
            {
                paragraphs.Add($"Reward: {pending.rewardDescription.Value}");
            }
        }
        catch { }

        foreach (string paragraph in paragraphs)
        {
            foreach (string line in UiText.Wrap(paragraph, Math.Max(0, textWidth - 1), config.FontScale))
                previewLines.Add(line);
            previewLines.Add("");
        }
        while (previewLines.Count > 0 && previewLines[^1] == "")
            previewLines.RemoveAt(previewLines.Count - 1);
        previewFirstLine = selectionChanged ? 0 : Math.Clamp(previousFirstLine, 0, MaxPreviewFirstLine);
    }
    private IQuest? refreshQuest;

    private (string Label, Action? Run) GetQuestAction(IQuest quest)
    {
        try
        {
            if (quest.ShouldDisplayAsComplete())
            {
                if (quest.HasMoneyReward())
                    return ($"Claim · {quest.GetMoneyReward().ToString("N0", CultureInfo.InvariantCulture)} g", ClaimSelected);
                if (quest is Quest)
                    return ("Done", DismissSelected);
            }
            else if (quest.CanBeCancelled())
                return ("Cancel quest", CancelSelected);
        }
        catch { }
        return ("", null);
    }

    private void DrawAction(SpriteBatch batch, Rectangle footer, string text, ModConfig config, Point cursor)
    {
        batch.Draw(Game1.staminaRect, new Rectangle(footer.X, footer.Y, footer.Width, 1), UiStyle.Border * config.Opacity);
        int width = (int)MathF.Ceiling(UiText.Measure(text).X * config.FontScale) + Padding * 2;
        Rectangle bounds = new(footer.X + Padding, footer.Y + 2, Math.Min(width, Math.Max(0, footer.Width - Padding)),
            Math.Max(0, footer.Height - 4));
        actionButtonBounds = bounds;
        if (bounds.IsEmpty)
            return;
        if (bounds.Contains(cursor))
            batch.Draw(Game1.staminaRect, bounds, UiStyle.Border * config.Opacity);
        UiStyle.DrawBorder(batch, bounds, config.Opacity);
        DrawCenteredText(batch, text, bounds, UiStyle.Primary, config);
    }

    private static string GetDaysLeftText(IQuest quest)
    {
        int days = quest.GetDaysLeft();
        try
        {
            if (days > 1)
                return Game1.content.LoadString("Strings\\StringsFromCSFiles:QuestLog.cs.11374", days);
            return Game1.content.LoadString("Strings\\StringsFromCSFiles:Quest_FinalDay");
        }
        catch
        {
            return days > 1 ? $"{days} days left" : "Final day";
        }
    }

    private static string GetCompleteText()
    {
        try { return Game1.content.LoadString("Strings\\StringsFromCSFiles:QuestLog.cs.11376"); }
        catch { return "Quest complete!"; }
    }
}
