using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PanelKit.Drawing;

/// <summary>Makes round sprites in code, so a game can have soft lights and dots without shipping images.</summary>
public static class RadialTexture
{
    /// <summary>Additive glow: bright in the middle, fading to nothing at the edge.</summary>
    public static float Glow(float distance) => MathF.Pow(MathF.Max(0f, 1f - distance), 2.2f);

    /// <summary>A solid disc with a soft rim.</summary>
    public static float SoftDisc(float distance) => distance < 0.72f ? 1f : Math.Clamp((1f - distance) / 0.28f, 0f, 1f);

    /// <summary>
    /// Pixels for a square sprite: premultiplied white whose alpha is <paramref name="falloff"/> of the
    /// distance from the centre (0 at the centre, 1 at the edge). Tint it when you draw it.
    /// </summary>
    public static Color[] Pixels(int size, Func<float, float> falloff)
    {
        var data = new Color[size * size];
        float half = size / 2f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float distance = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(half, half)) / half;
                float alpha = Math.Clamp(falloff(distance), 0f, 1f);
                data[y * size + x] = new Color(alpha, alpha, alpha, alpha);
            }
        }
        return data;
    }

    public static Texture2D Create(GraphicsDevice device, int size, Func<float, float> falloff)
    {
        var texture = new Texture2D(device, size, size);
        texture.SetData(Pixels(size, falloff));
        return texture;
    }
}
