using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace PanelKit.Drawing;

/// <summary>
/// Turns rectangles, lines, circles and polygons into coloured triangles and hands them to a flush
/// callback in batches. It does no drawing itself, which is what lets the tessellation be tested
/// without a graphics device; <see cref="Canvas"/> supplies the callback that sends them to the GPU.
/// </summary>
public sealed class ShapeBuffer
{
    private readonly VertexPositionColor[] _vertices;
    private readonly Action<VertexPositionColor[], int> _flush;
    private int _count;

    /// <param name="capacity">Vertices held before an automatic flush; rounded down to whole triangles.</param>
    /// <param name="flush">Receives the vertex array and how many of its vertices are in use.</param>
    public ShapeBuffer(int capacity, Action<VertexPositionColor[], int> flush)
    {
        if (capacity < 3) throw new ArgumentOutOfRangeException(nameof(capacity), "Room for at least one triangle is needed.");
        _vertices = new VertexPositionColor[capacity - capacity % 3];
        _flush = flush;
    }

    /// <summary>Vertices waiting to be flushed.</summary>
    public int Count => _count;

    public ReadOnlySpan<VertexPositionColor> Pending => _vertices.AsSpan(0, _count);

    public void Flush()
    {
        if (_count == 0) return;
        _flush(_vertices, _count);
        _count = 0;
    }

    /// <summary>Drops pending vertices without flushing them.</summary>
    public void Clear() => _count = 0;

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color) => Triangle(a, b, c, color, color, color);

    public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color ca, Color cb, Color cc)
    {
        if (_count + 3 > _vertices.Length) Flush();
        _vertices[_count++] = new VertexPositionColor(new Vector3(a, 0), ca);
        _vertices[_count++] = new VertexPositionColor(new Vector3(b, 0), cb);
        _vertices[_count++] = new VertexPositionColor(new Vector3(c, 0), cc);
    }

    public void FillRect(RectF rect, Color color) => GradientRect(rect, color, color, color, color);

    /// <summary>Vertical gradient from <paramref name="top"/> to <paramref name="bottom"/>.</summary>
    public void VerticalGradient(RectF rect, Color top, Color bottom) => GradientRect(rect, top, top, bottom, bottom);

    /// <summary>A rectangle with one colour per corner, clockwise from the top left.</summary>
    public void GradientRect(RectF rect, Color topLeft, Color topRight, Color bottomRight, Color bottomLeft)
    {
        if (rect.IsEmpty) return;
        Vector2 a = new(rect.X, rect.Y), b = new(rect.Right, rect.Y), c = new(rect.Right, rect.Bottom), d = new(rect.X, rect.Bottom);
        Triangle(a, b, c, topLeft, topRight, bottomRight);
        Triangle(a, c, d, topLeft, bottomRight, bottomLeft);
    }

    /// <summary>An outline drawn inside the rectangle, so it never spills past its edge.</summary>
    public void StrokeRect(RectF rect, float thickness, Color color)
    {
        if (rect.IsEmpty || thickness <= 0) return;
        thickness = MathF.Min(thickness, MathF.Min(rect.Width, rect.Height) / 2f);
        FillRect(new RectF(rect.X, rect.Y, rect.Width, thickness), color);
        FillRect(new RectF(rect.X, rect.Bottom - thickness, rect.Width, thickness), color);
        FillRect(new RectF(rect.X, rect.Y + thickness, thickness, rect.Height - thickness * 2), color);
        FillRect(new RectF(rect.Right - thickness, rect.Y + thickness, thickness, rect.Height - thickness * 2), color);
    }

    public void Line(Vector2 from, Vector2 to, float thickness, Color color)
    {
        Vector2 direction = to - from;
        float length = direction.Length();
        if (length < 0.0001f || thickness <= 0) return;
        Vector2 normal = new Vector2(-direction.Y, direction.X) / length * (thickness / 2f);
        Triangle(from - normal, to - normal, to + normal, color);
        Triangle(from - normal, to + normal, from + normal, color);
    }

    public void FillCircle(Vector2 center, float radius, Color color, int segments = 28)
    {
        if (radius <= 0) return;
        segments = Math.Max(3, segments);
        float step = MathHelper.TwoPi / segments;
        Vector2 prev = center + new Vector2(radius, 0);
        for (int i = 1; i <= segments; i++)
        {
            Vector2 next = center + new Vector2(MathF.Cos(step * i), MathF.Sin(step * i)) * radius;
            Triangle(center, prev, next, color);
            prev = next;
        }
    }

    /// <summary>A ring centred on <paramref name="radius"/>, <paramref name="thickness"/> wide.</summary>
    public void StrokeCircle(Vector2 center, float radius, float thickness, Color color, int segments = 36)
    {
        if (radius <= 0 || thickness <= 0) return;
        segments = Math.Max(3, segments);
        float inner = MathF.Max(0, radius - thickness / 2f);
        float outer = radius + thickness / 2f;
        float step = MathHelper.TwoPi / segments;
        Vector2 prevIn = center + new Vector2(inner, 0);
        Vector2 prevOut = center + new Vector2(outer, 0);
        for (int i = 1; i <= segments; i++)
        {
            Vector2 dir = new(MathF.Cos(step * i), MathF.Sin(step * i));
            Vector2 nextIn = center + dir * inner;
            Vector2 nextOut = center + dir * outer;
            Triangle(prevIn, prevOut, nextOut, color);
            Triangle(prevIn, nextOut, nextIn, color);
            prevIn = nextIn;
            prevOut = nextOut;
        }
    }

    /// <summary>Fills any simple polygon, concave ones included (see <see cref="Polygons.Triangulate"/>).</summary>
    public void FillPolygon(IReadOnlyList<Vector2> points, Color color)
    {
        List<int> indices = Polygons.Triangulate(points);
        for (int i = 0; i + 2 < indices.Count; i += 3)
        {
            Triangle(points[indices[i]], points[indices[i + 1]], points[indices[i + 2]], color);
        }
    }

    public void StrokePolygon(IReadOnlyList<Vector2> points, float thickness, Color color)
    {
        for (int i = 0; i < points.Count; i++) Line(points[i], points[(i + 1) % points.Count], thickness, color);
    }

    /// <summary>A rectangle with rounded corners. The radius is capped at half the shorter side.</summary>
    public void FillRoundedRect(RectF rect, float radius, Color color, int cornerSegments = 6)
    {
        if (rect.IsEmpty) return;
        radius = MathF.Min(MathF.Max(0, radius), MathF.Min(rect.Width, rect.Height) / 2f);
        if (radius < 0.5f)
        {
            FillRect(rect, color);
            return;
        }
        FillPolygon(RoundedRectOutline(rect, radius, cornerSegments), color);
    }

    /// <summary>The outline points of a rounded rectangle, clockwise from the top-left corner's start.</summary>
    public static List<Vector2> RoundedRectOutline(RectF rect, float radius, int cornerSegments)
    {
        cornerSegments = Math.Max(1, cornerSegments);
        var points = new List<Vector2>((cornerSegments + 1) * 4);
        Vector2[] centers =
        [
            new(rect.X + radius, rect.Y + radius),
            new(rect.Right - radius, rect.Y + radius),
            new(rect.Right - radius, rect.Bottom - radius),
            new(rect.X + radius, rect.Bottom - radius),
        ];
        for (int corner = 0; corner < 4; corner++)
        {
            float start = MathHelper.Pi + corner * MathHelper.PiOver2;
            for (int s = 0; s <= cornerSegments; s++)
            {
                float angle = start + MathHelper.PiOver2 * s / cornerSegments;
                points.Add(centers[corner] + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius);
            }
        }
        return points;
    }
}
