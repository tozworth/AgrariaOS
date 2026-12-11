using HarmonyLib;
using AgrariaOS.Configuration;
using AgrariaOS.Desktop;
using AgrariaOS.UI;
using AgrariaOS.Integration;
using AgrariaOS.Mining;
using AgrariaOS.Wallet;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewModdingAPI.Utilities;
using StardewValley;
using StardewValley.Menus;

namespace AgrariaOS;

public sealed partial class ModEntry : Mod
{
    private static ModEntry Instance = null!;
    private readonly MiningLedger miningLedger = new();
    private readonly WalletLedger walletLedger = new();
    private LookupAnythingIntegration lookupAnything = null!;
    private readonly HardwareCursor hardwareCursor = new();
    private ModConfig config = null!;
    private bool patchInstalled;
    private bool toolbarPatchInstalled;
    private bool vitalsPatchInstalled;
    private bool notificationPatchInstalled;

    private PerScreen<ScreenSession> sessions = null!;
    private ScreenSession Screen => sessions.Value;

    private void SaveConfig() => Helper.WriteConfig(config);

    public override void Entry(IModHelper helper)
    {
        Instance = this;
        config = helper.ReadConfig<ModConfig>();
        config.Normalize();
        sessions = new PerScreen<ScreenSession>(() => new ScreenSession(this));
        helper.WriteConfig(config);
        lookupAnything = new LookupAnythingIntegration(helper, Monitor, ModManifest.UniqueID);
        try { lookupAnything.Prepare(); }
        catch (Exception ex) { lookupAnything.Disable(ex); }
        helper.Events.GameLoop.GameLaunched += (_, _) => InitializeLookupAnything();

        var harmony = new Harmony(ModManifest.UniqueID);
        InstallHudPatches(harmony);
        InstallDesktopPausePatches(harmony);
        InstallWorldInteractionPatches(harmony);
        InstallFurnitureInputPatches(harmony);
        InstallMiningPatches(harmony);
        InstallWalletPatches(harmony);
        InstallMailPatches(harmony);
        WalletLedger.Active = walletLedger;

        helper.Events.GameLoop.DayStarted += OnDayStarted;
        helper.Events.Input.ButtonPressed += OnButtonPressed;
        helper.Events.GameLoop.UpdateTicking += OnUpdateTicking;
        helper.Events.Input.MouseWheelScrolled += OnMouseWheelScrolled;
        helper.Events.Display.RenderedHud += (_, e) => Screen.Desktop.Draw(e.SpriteBatch, Screen.Pelicom.DrawOverlay);
        helper.Events.Display.RenderedWorld += OnRenderedWorld;
        helper.Events.Display.RenderingActiveMenu += OnRenderingActiveMenu;
        helper.Events.Display.WindowResized += OnWindowResized;
        helper.Events.Display.MenuChanged += OnMenuChanged;
        helper.Events.GameLoop.UpdateTicked += OnUpdateTicked;
        helper.Events.GameLoop.ReturnedToTitle += OnReturnedToTitle;
    }

    private void OnDayStarted(object? sender, DayStartedEventArgs _)
    {
        // SMAPI also raises DayStarted after loading a save; use the game's normal toast path.
        if (config.Enabled && Context.IsWorldReady)
            Game1.showGlobalMessage("Welcome to Agraria OS test-0184. Enjoy your stay.");
    }

    private void OnUpdateTicking(object? sender, UpdateTickingEventArgs _)
    {
        Screen.Desktop.SuppressKeyboardInput(Helper.Input);
        UpdateDesktopPause();
        UpdateTargetStroke();
        UpdateBoxSelectDrag();
        UpdateClickToMove(beforeUpdate: true);
    }

    private void OnMouseWheelScrolled(object? sender, MouseWheelScrolledEventArgs e)
    {
        Point cursor = UiInput.Cursor;
        if (UsePelicom && (Screen.Pelicom.isWithinBounds(cursor.X, cursor.Y) && !Screen.Desktop.IsContextMenuOpen
            || Screen.Desktop.ReceiveScroll(cursor, e.Delta)))
            Helper.Input.SuppressScrollWheel();
    }

    private void OnRenderedWorld(object? sender, RenderedWorldEventArgs e)
    {
        DrawHoverHighlight(e.SpriteBatch);
        DrawMoveDestination(e.SpriteBatch);
        DrawBoxSelectDrag(e.SpriteBatch);
    }

    private void OnRenderingActiveMenu(object? sender, RenderingActiveMenuEventArgs e)
    {
        // The opaque menu background skips the HUD render pass entirely.
        if (Game1.activeClickableMenu is GameMenu && Game1.options.showMenuBackground)
            Screen.Pelicom.draw(e.SpriteBatch);
    }

    private void OnWindowResized(object? sender, WindowResizedEventArgs _)
    {
        Screen.Desktop.InvalidateLayout();
        hardwareCursor.Reset();
    }

    private void OnMenuChanged(object? sender, MenuChangedEventArgs e)
    {
        // Preserve the queue across dialogues/menus: Before/AfterUpdate pause on
        // !canMove and StartNextQueued skips stale legs, so no cancel is needed here.
        hardwareCursor.Reset();
        // Also release the text field if another mod or a title transition replaces it.
        if (e.OldMenu is NumberEntryMenu numberEntry)
            numberEntry.emergencyShutDown();
        HandleShopMenuChanged(e.OldMenu, e.NewMenu);
    }

    private void OnUpdateTicked(object? sender, UpdateTickedEventArgs _)
    {
        UpdateClickToMove(beforeUpdate: false);
        walletLedger.Sync();
        SyncMail();
        // Vanilla recreates its HUD menus on load. Keep one Pelicom per local screen.
        if (patchInstalled && config.Enabled && Context.IsWorldReady && !Game1.onScreenMenus.Contains(Screen.Pelicom))
            Game1.onScreenMenus.Add(Screen.Pelicom);
        // Restore the farmer's last open windows once per screen session, in the
        // background so the game doesn't start paused. Nothing is forced open.
        if (!Screen.WindowsRestored && UsePelicom)
        {
            Screen.WindowsRestored = true;
            Screen.Desktop.RestoreSavedWindows();
        }
        RouteDialogue();
        Screen.Desktop.Update(Helper.Input);
        try { Screen.Pelicom.Update(Helper.Input, Screen.Desktop.IsContextMenuOpen); }
        catch { }
        UpdateHardwareCursor();
    }

    private void OnReturnedToTitle(object? sender, ReturnedToTitleEventArgs _)
    {
        foreach (var screen in sessions.GetActiveValues())
            screen.Value.Dispose();
        sessions.ResetAllScreens();
        animalQueueOutline.Clear();
        hardwareCursor.Reset();
        miningLedger.ClearAll();
        walletLedger.ClearAll();
        mailArchive.Clear();
    }
}
