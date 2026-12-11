using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace AgrariaOS.UI;

internal static class ScrollBar
{
    internal static Rectangle GetThumb(Rectangle track, int firstRow, int visibleRows, int totalRows)
    {
        int maxFirstRow = Math.Max(0, totalRows - visibleRows);
        long proportionalHeight = (long)track.Height * visibleRows / Math.Max(1, totalRows);
        int height = (int)Math.Min(track.Height, Math.Max(16, proportionalHeight));
        int offset = maxFirstRow == 0 ? 0 : (int)Math.Round((track.Height - height) * (double)firstRow / maxFirstRow);
        return new Rectangle(track.X, track.Y + offset, track.Width, height);
    }

    internal static int GrabOffset(Rectangle thumb, Point cursor)
        => thumb.Contains(cursor) ? cursor.Y - thumb.Y : thumb.Height / 2;

    internal static int RowAt(Rectangle track, Rectangle thumb, int thumbTop, int maxFirstRow)
    {
        int travel = track.Height - thumb.Height;
        if (travel <= 0)
            return 0;
        double fraction = (thumbTop - track.Y) / (double)travel;
        return (int)Math.Round(Math.Clamp(fraction, 0, 1) * maxFirstRow);
    }

    internal static void Draw(SpriteBatch batch, Rectangle track, Rectangle thumb, float opacity)
    {
        batch.Draw(Game1.staminaRect, track, UiStyle.Border * (opacity * 0.45f));
        batch.Draw(Game1.staminaRect, thumb, UiStyle.Muted * opacity);
    }
}
