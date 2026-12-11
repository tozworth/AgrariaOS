using StardewModdingAPI;
using StardewValley;
using StardewValley.Quests;
using StardewValley.SpecialOrders;
using System.Globalization;

namespace AgrariaOS.Desktop.Windows;

internal sealed class JournalRow
{
    internal IQuest Quest { get; }
    internal string Title { get; }
    internal string StatusText { get; }
    internal int StatusSort { get; }
    internal bool IsNew { get; }
    internal bool IsComplete { get; }
    internal string TimeText { get; }
    internal int? TimeSort { get; }
    internal string RewardText { get; }
    internal int? RewardSort { get; }

    internal JournalRow(IQuest quest)
    {
        Quest = quest;
        string title = "";
        string status = "";
        int statusSort = 1;
        bool isNew = false;
        bool isComplete = false;
        string timeText = "";
        int? timeSort = null;
        string rewardText = "";
        int? rewardSort = null;
        try { title = quest.GetName() ?? ""; }
        catch { }
        try
        {
            bool complete = quest.ShouldDisplayAsComplete();
            bool fresh = quest.ShouldDisplayAsNew();
            isNew = fresh && !complete;
            isComplete = complete;
            if (complete)
            {
                if (quest is SpecialOrder order && order.questState.Value == SpecialOrderStatus.Failed)
                {
                    status = "Failed";
                    statusSort = 3;
                }
                else
                {
                    status = "Complete";
                    statusSort = 2;
                }
            }
            else if (fresh)
            {
                status = "New";
                statusSort = 0;
            }
            else
            {
                status = "Active";
                statusSort = 1;
            }
        }
        catch { }
        try
        {
            if (quest.IsTimedQuest())
            {
                int days = quest.GetDaysLeft();
                if (days > 0)
                {
                    timeSort = days;
                    if (days > 1)
                    {
                        try { timeText = Game1.content.LoadString("Strings\\StringsFromCSFiles:QuestLog.cs.11374", days); }
                        catch { timeText = $"{days} days"; }
                    }
                    else
                    {
                        try { timeText = Game1.content.LoadString("Strings\\StringsFromCSFiles:Quest_FinalDay"); }
                        catch { timeText = "Final day"; }
                    }
                }
            }
        }
        catch { }
        try
        {
            int money = quest.GetMoneyReward();
            if (money > 0)
            {
                rewardText = $"{money.ToString("N0", CultureInfo.InvariantCulture)} g";
                rewardSort = money;
            }
            else if (quest.HasReward())
            {
                if (quest is Quest vanilla && !string.IsNullOrEmpty(vanilla.rewardDescription.Value)
                    && vanilla.rewardDescription.Value.Length > 2)
                {
                    rewardText = vanilla.rewardDescription.Value;
                    rewardSort = 0;
                }
            }
        }
        catch { }
        Title = title;
        StatusText = status;
        StatusSort = statusSort;
        IsNew = isNew;
        IsComplete = isComplete;
        TimeText = timeText;
        TimeSort = timeSort;
        RewardText = rewardText;
        RewardSort = rewardSort;
    }

    // Mirrors QuestLog.GetAllQuests: special orders then the quest log, newest
    // first, skipping hidden entries and pruning destroyed quests.
    internal static JournalRow[] ReadAll()
    {
        if (!Context.IsWorldReady)
            return Array.Empty<JournalRow>();
        var all = new List<IQuest>();
        try
        {
            var orders = Game1.player.team.specialOrders;
            for (int i = orders.Count - 1; i >= 0; i--)
            {
                SpecialOrder order = orders[i];
                if (order == null || order.IsHidden())
                    continue;
                all.Add(order);
            }
        }
        catch { }
        try
        {
            var log = Game1.player.questLog;
            for (int i = log.Count - 1; i >= 0; i--)
            {
                Quest quest;
                try { quest = log[i]; }
                catch { continue; }
                if (quest == null)
                {
                    try { log.RemoveAt(i); }
                    catch { }
                    continue;
                }
                bool destroyed;
                try { destroyed = quest.destroy.Value; }
                catch { continue; }
                if (destroyed)
                {
                    try { log.RemoveAt(i); }
                    catch { }
                    continue;
                }
                bool hidden;
                try { hidden = quest.IsHidden(); }
                catch { continue; }
                if (!hidden)
                    all.Add(quest);
            }
        }
        catch { }
        return all.Select(quest => new JournalRow(quest)).ToArray();
    }
}
