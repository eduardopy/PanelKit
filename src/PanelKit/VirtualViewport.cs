using Microsoft.Xna.Framework;

namespace PanelKit;

/// <summary>
/// A fixed-size virtual canvas (say 1600x900) scaled to fit the window with letterbox bars.
/// Draw everything in virtual units with <see cref="VirtualToScreen"/>, and read the pointer
/// through <see cref="ScreenToVirtual"/>, and the layout is the same at every window size.
/// </summary>
public sealed class VirtualViewport
{
    public VirtualViewport(int width, int height)
    {
        if (width <= 0 || height <= 0) throw new ArgumentOutOfRangeException(nameof(width), "Virtual size must be positive.");
        Width = width;
        Height = height;
        Resize(width, height);
    }

    public int Width { get; }
    public int Height { get; }
    public RectF Bounds => new(0, 0, Width, Height);

    /// <summary>Uniform scale from virtual units to screen pixels.</summary>
    public float Scale { get; private set; } = 1f;

    /// <summary>Where the virtual canvas lands on screen, in pixels (inside the letterbox bars).</summary>
    public RectF ScreenArea { get; private set; }

    public Matrix VirtualToScreen { get; private set; } = Matrix.Identity;
    public Matrix ScreenToVirtual { get; private set; } = Matrix.Identity;

    /// <summary>Call when the back buffer changes size (and once at start).</summary>
    public void Resize(int screenWidth, int screenHeight)
    {
        screenWidth = Math.Max(1, screenWidth);
        screenHeight = Math.Max(1, screenHeight);
        Scale = MathF.Min(screenWidth / (float)Width, screenHeight / (float)Height);
        float offsetX = (screenWidth - Width * Scale) / 2f;
        float offsetY = (screenHeight - Height * Scale) / 2f;
        ScreenArea = new RectF(offsetX, offsetY, Width * Scale, Height * Scale);
        VirtualToScreen = Matrix.CreateScale(Scale, Scale, 1f) * Matrix.CreateTranslation(offsetX, offsetY, 0f);
        ScreenToVirtual = Matrix.Invert(VirtualToScreen);
    }

    public Vector2 ToVirtual(Vector2 screen) => Vector2.Transform(screen, ScreenToVirtual);
    public Vector2 ToScreen(Vector2 virtualPoint) => Vector2.Transform(virtualPoint, VirtualToScreen);
}
