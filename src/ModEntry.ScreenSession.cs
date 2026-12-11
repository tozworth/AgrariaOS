using AgrariaOS.Chat;
using AgrariaOS.Desktop;
using AgrariaOS.Hud;
using AgrariaOS.Movement;
using AgrariaOS.Notifications;
using StardewValley.Objects;

namespace AgrariaOS;

partial class ModEntry
{
    // One lifetime per local SMAPI screen. Ledgers and the OS cursor belong to the mod.
    private sealed class ScreenSession : IDisposable
    {
        internal bool HudActive { get; set; } = true;
        internal ClickToMove Movement { get; }
        internal bool ClickToMoveFailed { get; set; }
        internal TargetStroke TargetStroke { get; } = new();
        internal BoxSelectDrag BoxSelectDrag { get; } = new();
        internal StatusReadoutRenderer StatusReadout { get; } = new();
        internal ToolbarRenderer Toolbar { get; } = new();
        internal NotificationHistory Notifications { get; } = new();
        internal ChatSession Chat { get; } = new();
        internal bool DialogueRoutingFailed { get; set; }
        internal NotificationBubbleRenderer NotificationBubbles { get; } = new();
        internal Pelicom Pelicom => Desktop.Pelicom;
        internal WindowManager Desktop { get; }
        internal bool WindowsRestored { get; set; }
        internal bool RightClickAction { get; set; }
        internal bool InteractArrival { get; set; }
        internal Phone? TelephoneTarget { get; set; }
        internal bool WorldInteractionsFailed { get; set; }

        internal ScreenSession(ModEntry mod)
        {
            Movement = new ClickToMove(() => mod.config.ExtendedQueue);
            Desktop = new WindowManager(mod.config, () => mod.UsePelicom, mod.RestoreVanillaHud, mod.SaveConfig,
                mod.lookupAnything, Movement, Notifications, Chat, mod.miningLedger, mod.walletLedger);
        }

        public void Dispose()
        {
            Movement.Cancel();
            Desktop.CloseAll();
            StatusReadout.Dispose();
        }
    }
}
