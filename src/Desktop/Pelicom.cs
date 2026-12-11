using AgrariaOS.Notifications;
using AgrariaOS.Configuration;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Menus;

namespace AgrariaOS.Desktop;

internal sealed partial class Pelicom : IClickableMenu
{
    internal const int StripWidth = 35;
    private const int SlotHeight = 35;
    private const int TopPadding = 8;
    private const int DefaultEndEntryCount = 2;
    private const int IconSize = 9;
    private const int IconScale = 3;
    private readonly WindowManager desktop;
    private readonly NotificationHistory notifications;
    private DesktopApp[] Entries => desktop.Apps;
    private readonly Dictionary<string, int> entryIndexById;

    private readonly ModConfig config;
    private readonly Func<bool> isEnabled;
    private readonly Action<Exception> onDrawFailed;
    private readonly Action saveConfig;
    private readonly PelicomAutoHide autoHide = new();
    private readonly Rectangle[] drawnSlots;
    private Rectangle drawnBounds;
    // Press-to-reorder state. The press suppresses the world click; release without
    // movement activates the icon, while movement past the threshold starts a drag.
    private int? pressedEntry;
    private bool pressedOnStrip;
    private Point pressCursor;
    private bool dragging;
    // Insertion index within the visible order excluding the dragged entry.
    private int? dropPosition;
    private bool dropInEndGroup;
    private int drawnEndStart;
    // The rail and its tooltip draw above desktop frames, below context menus.
    private Rectangle pendingTooltip;

    internal Pelicom(ModConfig config, WindowManager desktop, NotificationHistory notifications, Func<bool> isEnabled,
        Action<Exception> onDrawFailed, Action saveConfig)
    {
        this.config = config;
        this.desktop = desktop;
        this.notifications = notifications;
        this.isEnabled = isEnabled;
        this.onDrawFailed = onDrawFailed;
        this.saveConfig = saveConfig;
        drawnSlots = new Rectangle[Entries.Length];
        entryIndexById = Entries.Select((app, index) => (app.Id, index)).ToDictionary(pair => pair.Id, pair => pair.index);
    }

    internal bool IsVisible => isEnabled() && Game1.IsHudDrawn && !Game1.eventUp && Game1.farmEvent == null
        && (Game1.activeClickableMenu == null || Game1.activeClickableMenu is GameMenu) && Game1.currentMinigame == null;

    // Keep the rail behind the tabbed menu without intercepting its input.
    internal bool IsInteractive => IsVisible && Game1.activeClickableMenu == null;
}
