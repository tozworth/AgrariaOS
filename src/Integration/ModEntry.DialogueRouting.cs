using AgrariaOS.Chat;
using StardewModdingAPI;

namespace AgrariaOS;

public sealed partial class ModEntry
{
    private void RouteDialogue()
    {
        // F8 and disabled HUD preserve vanilla dialogue. Events may hide the rail,
        // but their text still advances through the game's normal dialogue completion.
        if (!UsePelicom || Screen.DialogueRoutingFailed)
            return;
        try
        {
            if (DialogueRouter.Advance(Screen.Chat.Local.Record))
                Screen.Desktop.OpenChat(Screen.Chat, showLocal: true);
        }
        catch (Exception ex)
        {
            Screen.DialogueRoutingFailed = true;
            Screen.HudActive = false;
            Screen.Desktop.InvalidateLayout();
            Monitor.Log($"Dialogue routing failed; restored vanilla dialogue and HUD.\n{ex}", LogLevel.Error);
        }
    }
}
