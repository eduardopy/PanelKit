using Microsoft.Xna.Framework;
using PanelKit.Text;

namespace PanelKit.Ui;

/// <summary>Sizes a tooltip and places it next to the pointer without letting it leave the screen.</summary>
public static class TooltipLayout
{
    /// <summary>Gap kept between the tooltip and the edge of the bounds.</summary>
    public const float EdgeMargin = 12f;
    public const float OffsetRight = 20f;
    public const float OffsetBelow = 24f;
    public const float OffsetAbove = 18f;
    public const float PaddingX = 16f;
    public const float PaddingY = 12f;
    public const float MinWidth = 120f;
    public const float MaxWidth = 540f;

    /// <summary>
    /// Puts a box of the given size below and to the right of the pointer. When it would run off the
    /// bottom it flips above the pointer, and it is always clamped inside <paramref name="bounds"/>.
    /// </summary>
    public static RectF Place(Vector2 pointer, float width, float height, RectF bounds)
    {
        float x = Math.Clamp(pointer.X + OffsetRight, bounds.X + EdgeMargin, MathF.Max(bounds.X + EdgeMargin, bounds.Right - width - EdgeMargin));
        bool fitsBelow = pointer.Y + OffsetBelow + height <= bounds.Bottom - EdgeMargin;
        float y = fitsBelow ? pointer.Y + OffsetBelow : pointer.Y - height - OffsetAbove;
        y = Math.Clamp(y, bounds.Y + EdgeMargin, MathF.Max(bounds.Y + EdgeMargin, bounds.Bottom - height - EdgeMargin));
        return new RectF(x, y, width, height);
    }

    /// <summary>Wraps the text to fit the bounds and returns the lines and the box they need.</summary>
    public static (List<string> Lines, float Width, float Height) Measure(
        string text, RectF bounds, float lineHeight, Func<string, float> measure)
    {
        float maxWidth = MathF.Max(1, MathF.Min(MaxWidth, bounds.Width - 2 * (EdgeMargin + PaddingX)));
        int maxLines = Math.Max(1, (int)((bounds.Height - 2 * (EdgeMargin + PaddingY)) / lineHeight));
        List<string> lines = TextFlow.WrapLimited(text, maxWidth, maxLines, measure);
        float widest = lines.Count == 0 ? 0 : lines.Max(measure);
        return (lines, MathF.Max(MinWidth, widest) + 2 * PaddingX, lines.Count * lineHeight + 2 * PaddingY);
    }
}
