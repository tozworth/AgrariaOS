using AgrariaOS.Chat;
using AgrariaOS.Desktop.Windows;
using AgrariaOS.Notifications;
using AgrariaOS.Mining;
using AgrariaOS.Wallet;
using AgrariaOS.UI;
using StardewValley;
using StardewValley.Menus;
using StardewValley.Objects;

namespace AgrariaOS.Desktop;

internal sealed record DesktopApp(string Id, string? WindowId, int Emoji, string Label, Action Open);

partial class WindowManager
{
    // Rail IDs and window IDs are separate keys in existing farmer configurations.
    private DesktopApp[] CreateApps(NotificationHistory notifications, ChatSession chat, MiningLedger mining, WalletLedger wallet)
        => new DesktopApp[]
        {
            new("overview", OverviewWindow.WindowId, 107, "Overview", OpenOverview),
            new("inventory", InventoryWindow.WindowId, UiStyle.InventoryIcon, "Inventory", OpenInventory),
            new("livestock", LivestockWindow.WindowId, 74, "Livestock", OpenLivestock),
            new("social", SocialWindow.WindowId, UiStyle.SocialIcon, "Social", OpenSocial),
            new("mining", MiningLedgerWindow.WindowId, 121, "Mining Ledger", () => OpenMiningLedger(mining)),
            new("bundles", BundlesWindow.WindowId, 84, "Bundles", OpenBundles),
            new("wallet", WalletWindow.WindowId, 41, "Wallet", () => OpenWallet(wallet)),
            new("mail", MailWindow.WindowId, UiStyle.MailIcon, "Mail", OpenMail),
            new("journal", JournalWindow.WindowId, JournalWindow.JournalIcon, "Journal", OpenJournal),
            new("chat", ChatWindow.WindowId, UiStyle.ChatIcon, "Chat", () => OpenChat(chat)),
            new("notes", NotesWindow.WindowId, 139, "Notes", OpenNotes),
            new("notifications", NotificationsWindow.WindowId, UiStyle.NotificationIcon, "Notifications", () => OpenNotifications(notifications)),
            new("options", OptionsWindow.WindowId, UiStyle.OptionsIcon, "Options", OpenOptions),
            new("exit", null, 131, "Exit", () => Environment.Exit(0))
        };

    internal void OpenOverview() => Open(OverviewWindow.WindowId, () => new OverviewWindow(config, saveConfig, lookupAnything, movement, FocusWorld));
    internal void OpenMail() => Open(MailWindow.WindowId, () => new MailWindow());
    internal void OpenOptions() => Open(OptionsWindow.WindowId, () => new OptionsWindow(config, saveConfig, Pelicom.SetPosition));
    internal void OpenJournal()
    {
        Open(JournalWindow.WindowId, () => new JournalWindow());
        // Match the vanilla QuestLog constructor: opening the journal clears the HUD ping.
        try { Game1.dayTimeMoneyBox.DismissQuestPing(); }
        catch { }
    }
    internal void OpenInventory()
    {
        InventoryWindow inventory = Open(InventoryWindow.WindowId, () => new InventoryWindow(config, lookupAnything: lookupAnything, getTradeShop: GetTradeShop));
        AssignCutPredicate(inventory);
    }
    internal void OpenLivestock() => Open(LivestockWindow.WindowId, () => new LivestockWindow());
    internal void OpenSocial() => Open(SocialWindow.WindowId, () => new SocialWindow(lookupAnything, OpenLookup));
    internal void OpenMiningLedger(MiningLedger ledger) => Open(MiningLedgerWindow.WindowId, () => new MiningLedgerWindow(ledger));
    internal void OpenBundles() => Open(BundlesWindow.WindowId, () => new BundlesWindow(lookupAnything));
    internal void OpenWallet(WalletLedger ledger) => Open(WalletWindow.WindowId, () => new WalletWindow(ledger));
    internal void OpenChestInventory(Chest chest)
    {
        InventoryWindow chestWindow = Open(InventoryWindow.ChestWindowId, () => new InventoryWindow(config, chest, lookupAnything, GetTradeShop));
        AssignCutPredicate(chestWindow);
        chestWindow.ShowChest(chest);
        if (ReferenceEquals(cutSource, chestWindow) && !ReferenceEquals(cutSourceChest, chestWindow.Chest))
            ClearCut();
    }
    internal void OpenTrade(ShopMenu shop)
    {
        TradeWindow trade = Open(TradeWindow.WindowId, () => new TradeWindow(shop, lookupAnything, EnqueueBuys));
        trade.ShowShop(shop);
    }
    internal TradeWindow? GetTradeWindow()
        => windows.FirstOrDefault(window => window.Id == TradeWindow.WindowId) as TradeWindow;
    internal ShopMenu? GetTradeShop()
    {
        TradeWindow? trade = GetTradeWindow();
        return trade is { IsValid: true } ? trade.Shop : null;
    }
    internal void CloseTrade()
    {
        if (GetTradeWindow() is { } trade)
            CloseWindow(trade);
        pendingBuys.Clear();
    }
    internal void OpenNotifications(NotificationHistory history) => Open(NotificationsWindow.WindowId, () => new NotificationsWindow(history));
    internal void OpenNotes() => Open(NotesWindow.WindowId,
        () => new NotesWindow(config, saveConfig, (cursor, items) => ShowContextMenu(cursor, items)));
    internal void OpenChat(ChatSession session, bool showLocal = false)
    {
        ChatWindow chat = Open(ChatWindow.WindowId, () => new ChatWindow(session, config, saveConfig));
        if (showLocal)
            chat.SelectTab("Local");
    }

    internal void OpenLookup(object subject)
    {
        if (windows.FirstOrDefault(window => window.Id == LookupWindow.WindowId && !window.IsValid) is { } stale)
            CloseWindow(stale);
        Open(LookupWindow.WindowId, () => new LookupWindow(lookupAnything)).ShowPage(subject);
    }
}
