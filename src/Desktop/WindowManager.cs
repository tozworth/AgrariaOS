using AgrariaOS.Configuration;
using AgrariaOS.Chat;
using AgrariaOS.Desktop.Windows;
using AgrariaOS.Notifications;
using AgrariaOS.Integration;
using AgrariaOS.Mining;
using AgrariaOS.Wallet;
using AgrariaOS.Movement;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Objects;

namespace AgrariaOS.Desktop;

internal sealed partial class WindowManager
{
    private readonly ModConfig config;
    private readonly Action saveConfig;
    private readonly LookupAnythingIntegration lookupAnything;
    private readonly ClickToMove movement;
    private readonly Action<string, Exception> onFailure;
    internal Pelicom Pelicom { get; }
    private Dictionary<string, WindowPlacement>? layouts;
    // Last entry is the front window, in both drawing and hit testing.
    // Grouped windows share one frame; a group's z-order is its frontmost member.
    private readonly List<OsWindow> windows = new();
    private readonly List<WindowTabGroup> tabGroups = new();
    private bool suppressOpenSave;
    internal DesktopApp[] Apps { get; }
    private readonly Dictionary<string, DesktopApp> persistentApps;
    private readonly List<OsWindow> drawnWindows = new();
    private readonly ContextMenu contextMenu = new();
    private Point drawnViewport;
    private OsWindow? draggedWindow;
    private WindowTabGroup? draggedGroup;
    private OsWindow? resizedWindow;
    private WindowTabGroup? resizedGroup;
    private OsWindow? contentDragWindow;
    private Point dragOffset;
    private Point resizeStartCursor;
    private Rectangle resizeStartBounds;
    private OsWindow? keyboardWindow;
    private OsWindow? focusedWindow;
    private OsWindow? itemDragSource;
    private ISalable[] draggedItems = Array.Empty<ISalable>();
    private ISalable? pressedItem;
    private Point itemDragStart;
    private bool itemDragActive;
    private bool collapseSelectionOnRelease;
    private readonly Queue<ISalable> pendingBuys = new();
    private (int Version, InventoryWindow Source, InventoryWindow Target)? pendingTransfer;
    private bool HasPendingTransfer => pendingTransfer.HasValue;
    private int transferVersion;
    private readonly HashSet<Item> cutItems = new(ReferenceEqualityComparer.Instance);
    private InventoryWindow? cutSource;
    private Chest? cutSourceChest;
    private bool HasCut => cutSource != null && cutItems.Count > 0;
    private KeyboardDispatcher? keyboardDispatcher;
    private static readonly SButton[] KeyboardButtons = Enum.GetValues<SButton>()
        .Where(button => button.TryGetKeyboard(out _)).ToArray();

    internal WindowManager(ModConfig config, Func<bool> hudEnabled, Action<string, Exception> onFailure,
        Action saveConfig, LookupAnythingIntegration lookupAnything, ClickToMove movement,
        NotificationHistory notifications, ChatSession chat, MiningLedger mining, WalletLedger wallet)
    {
        this.config = config;
        this.onFailure = onFailure;
        this.saveConfig = saveConfig;
        this.lookupAnything = lookupAnything;
        this.movement = movement;
        Apps = CreateApps(notifications, chat, mining, wallet);
        persistentApps = Apps.Where(app => app.WindowId != null).ToDictionary(app => app.WindowId!, StringComparer.Ordinal);
        Pelicom = new Pelicom(config, this, notifications, hudEnabled, ex => onFailure("Pelicom", ex), saveConfig);
    }

    private T Open<T>(string id, Func<T> create) where T : OsWindow
    {
        CancelPendingTransfer();
        EndDrag();
        contextMenu.Close();
        ClearKeyboardFocus();
        T? window = (T?)windows.FirstOrDefault(window => window.Id == id);
        if (window == null)
        {
            window = create();
            RestoreWindowSettings(window);
        }
        WindowTabGroup? group = FindGroup(window);
        if (group != null)
        {
            // Reopening a tabbed window restores the whole frame and selects the tab.
            foreach (OsWindow member in group.Tabs)
                member.IsMinimized = false;
            group.SetActive(window);
            BringGroupToFront(group);
        }
        else
        {
            window.IsMinimized = false;
            windows.Remove(window);
            windows.Add(window);
        }
        focusedWindow = window;
        RememberOpenWindows();
        RememberTabGroups();
        return window;
    }

    internal bool IsMinimized(string id) => windows.Any(window => window.Id == id && window.IsMinimized);

    internal bool TryMinimize(string id)
    {
        OsWindow? window = windows.FirstOrDefault(window => window.Id == id && window.IsValid && !window.IsMinimized);
        if (window == null)
            return false;
        MinimizeWindow(window);
        return true;
    }

    private void MinimizeWindow(OsWindow window)
    {
        CancelPendingTransfer();
        EndDrag();
        contextMenu.Close();
        ClearKeyboardFocus();
        if (FindGroup(window) is { } group)
        {
            RememberGroupPlacement(group);
            foreach (OsWindow member in group.Tabs)
                member.IsMinimized = true;
        }
        else
        {
            RememberPlacement(window);
            window.IsMinimized = true;
        }
        focusedWindow = GetFrontmostActive();
        RememberOpenWindows();
        RememberTabGroups();
    }

    internal void CloseAll()
    {
        InvalidateLayout();
        foreach (OsWindow window in windows)
            window.Close();
        windows.Clear();
        tabGroups.Clear();
        ClearCut();
    }

    internal bool IsContextMenuOpen => contextMenu.IsOpen;

    internal bool IsOverWindow(Point cursor) => GetWindowAt(cursor) != null;

    internal bool IsTextFieldHovered(Point cursor)
    {
        try { return GetWindowAt(cursor) is { } window && window.IsTextFieldAt(cursor); }
        catch { return false; }
    }

    // Focus, not visibility, owns the pause. Background windows can stay open while playing.
    internal bool HasDesktopFocus => Pelicom.IsInteractive && !Game1.IsChatting
        && (contextMenu.IsOpen || HasPendingTransfer || draggedWindow != null || draggedGroup != null
            || resizedWindow != null || resizedGroup != null
            || contentDragWindow != null || itemDragSource != null
            || (focusedWindow is { IsValid: true, IsMinimized: false } focused && windows.Contains(focused)));

    internal void FocusWorld()
    {
        if (HasPendingTransfer || itemDragSource != null || draggedWindow != null || draggedGroup != null
            || resizedWindow != null || resizedGroup != null || contentDragWindow != null)
            return;
        focusedWindow = null;
        ClearKeyboardFocus();
    }
}
