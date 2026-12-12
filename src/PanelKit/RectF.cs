using Microsoft.Xna.Framework;

namespace PanelKit;

/// <summary>A float rectangle in virtual-canvas units. XNA's <see cref="Rectangle"/> is int-only.</summary>
/// <remarks><see cref="Contains"/> is half-open: the right and bottom edges belong to the next rectangle,
/// so two panels that share an edge never both claim the pixel on it.</remarks>
public readonly record struct RectF(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;
    public Vector2 Position => new(X, Y);
    public Vector2 Size => new(Width, Height);
    public Vector2 Center => new(X + Width / 2f, Y + Height / 2f);
    public bool IsEmpty => Width <= 0 || Height <= 0;

    public static RectF FromEdges(float left, float top, float right, float bottom) =>
        new(left, top, right - left, bottom - top);

    public bool Contains(Vector2 point) =>
        point.X >= X && point.X < Right && point.Y >= Y && point.Y < Bottom;

    public RectF Inset(float amount) => Inset(amount, amount);

    public RectF Inset(float horizontal, float vertical) =>
        new(X + horizontal, Y + vertical, Width - horizontal * 2, Height - vertical * 2);

    public RectF Offset(float dx, float dy) => new(X + dx, Y + dy, Width, Height);

    /// <summary>The overlap of two rectangles, or an empty rectangle at this one's corner when they don't touch.</summary>
    public RectF Intersect(RectF other)
    {
        float left = MathF.Max(X, other.X), top = MathF.Max(Y, other.Y);
        float right = MathF.Min(Right, other.Right), bottom = MathF.Min(Bottom, other.Bottom);
        return right > left && bottom > top ? FromEdges(left, top, right, bottom) : new RectF(X, Y, 0, 0);
    }

    /// <summary>Cuts a strip off the top and returns it; <paramref name="rest"/> is what remains below.</summary>
    public RectF TakeTop(float height, out RectF rest)
    {
        height = Math.Clamp(height, 0, MathF.Max(0, Height));
        rest = new RectF(X, Y + height, Width, Height - height);
        return new RectF(X, Y, Width, height);
    }

    /// <summary>Cuts a strip off the left and returns it; <paramref name="rest"/> is what remains to the right.</summary>
    public RectF TakeLeft(float width, out RectF rest)
    {
        width = Math.Clamp(width, 0, MathF.Max(0, Width));
        rest = new RectF(X + width, Y, Width - width, Height);
        return new RectF(X, Y, width, Height);
    }

    public Rectangle ToRectangle() =>
        new((int)MathF.Round(X), (int)MathF.Round(Y), (int)MathF.Round(Width), (int)MathF.Round(Height));
}
