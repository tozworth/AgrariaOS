using AgrariaOS.Configuration;
using AgrariaOS.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.Characters;
using StardewValley.TerrainFeatures;

namespace AgrariaOS.Desktop.Windows;

partial class OverviewWindow
{
    private static void DrawNameCell(SpriteBatch batch, OverviewRow row, Rectangle bounds, ModConfig config)
    {
        try
        {
            Rectangle icon = new(bounds.X + Padding, bounds.Y + (bounds.Height - IconSize) / 2, IconSize, IconSize);
            TryDrawIcon(batch, row, icon, config.Opacity);
        }
        catch { }
        bounds.X += IconSize + Padding;
        bounds.Width -= IconSize + Padding;
        UiText.DrawCell(batch, row.Name, bounds, UiStyle.Primary, config);
    }

    private static bool TryDrawIcon(SpriteBatch batch, OverviewRow row, Rectangle bounds, float opacity)
    {
        try
        {
            if (row.Entity is Item item)
            {
                ItemGridDrawing.DrawItemIcon(batch, item, bounds, opacity);
                return true;
            }
            if (row.Entity is FarmAnimal farmAnimal)
            {
                if (TryGetAnimalSprite(farmAnimal, out Texture2D? texture, out Rectangle source) && texture != null)
                {
                    DrawFitted(batch, texture, source, bounds, Color.White * opacity);
                    return true;
                }
                return false;
            }
            if (row.Entity is NPC npc)
            {
                var sprite = npc.Sprite;
                if (sprite?.Texture == null || sprite.SourceRect.Width <= 0 || sprite.SourceRect.Height <= 0)
                    return false;
                DrawFitted(batch, sprite.Texture, sprite.SourceRect, bounds, Color.White * opacity);
                return true;
            }
            if (row.Entity is Tree tree && tree.texture.Value is { } treeTexture)
            {
                Rectangle source = tree.growthStage.Value switch
                {
                    0 => new Rectangle(32, 128, 16, 16),
                    1 => new Rectangle(0, 128, 16, 16),
                    2 => new Rectangle(16, 128, 16, 16),
                    < 5 => new Rectangle(0, 96, 16, 32),
                    _ => tree.stump.Value ? Tree.stumpSourceRect : Tree.treeTopSourceRect
                };
                Color tint = tree.growthStage.Value < 5 && tree.fertilized.Value ? Color.HotPink : Color.White;
                DrawFitted(batch, treeTexture, source, bounds, tint * opacity,
                    tree.flipped.Value ? SpriteEffects.FlipHorizontally : SpriteEffects.None);
                return true;
            }
        }
        catch { }
        return false;
    }

    private static void DrawFitted(SpriteBatch batch, Texture2D texture, Rectangle source, Rectangle bounds,
        Color color, SpriteEffects effects = SpriteEffects.None)
    {
        if (source.Width <= 0 || source.Height <= 0)
            return;
        float scale = Math.Min((float)bounds.Width / source.Width, (float)bounds.Height / source.Height);
        if (scale >= 1)
            scale = MathF.Floor(scale);
        int width = Math.Max(1, (int)(source.Width * scale));
        int height = Math.Max(1, (int)(source.Height * scale));
        Rectangle destination = new(bounds.X + (bounds.Width - width) / 2,
            bounds.Y + (bounds.Height - height) / 2, width, height);
        batch.Draw(texture, destination, source, color, 0f, Vector2.Zero, effects, 0.91f);
    }

    private static bool TryGetAnimalSprite(Character animal, out Texture2D? texture, out Rectangle source)
    {
        texture = null;
        source = Rectangle.Empty;
        try
        {
            switch (animal)
            {
                case FarmAnimal farmAnimal:
                {
                    var sprite = farmAnimal.GetOrLoadTexture();
                    if (sprite?.Texture == null)
                        return false;
                    texture = sprite.Texture;
                    if (sprite.SourceRect.Height > 16)
                    {
                        source = string.Equals(farmAnimal.type.Value, "Ostrich", StringComparison.Ordinal)
                            ? new Rectangle(0, sprite.SourceRect.Height * 2 - 32, sprite.SourceRect.Width, 28)
                            : new Rectangle(0, sprite.SourceRect.Height * 2 - 28, sprite.SourceRect.Width, 28);
                    }
                    else
                        source = new Rectangle(0, 16, 16, 16);
                    return true;
                }
                case Pet pet:
                {
                    var sprite = pet.Sprite;
                    if (sprite?.Texture == null)
                        return false;
                    texture = sprite.Texture;
                    source = new Rectangle(0, sprite.SourceRect.Height * 2 - 24, sprite.SourceRect.Width, 24);
                    return true;
                }
                case Horse horse:
                {
                    var sprite = horse.Sprite;
                    if (sprite?.Texture == null)
                        return false;
                    texture = sprite.Texture;
                    source = new Rectangle(0, sprite.SourceRect.Height * 2 - 26, sprite.SourceRect.Width, 24);
                    return true;
                }
            }
        }
        catch
        {
            texture = null;
            source = Rectangle.Empty;
        }
        return false;
    }
}
