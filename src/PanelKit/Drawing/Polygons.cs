using Microsoft.Xna.Framework;

namespace PanelKit.Drawing;

/// <summary>Polygon helpers used by the canvas.</summary>
public static class Polygons
{
    /// <summary>Signed area; positive when the points run clockwise on screen (y down).</summary>
    public static float SignedArea(IReadOnlyList<Vector2> points)
    {
        float sum = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % points.Count];
            sum += a.X * b.Y - b.X * a.Y;
        }
        return sum / 2f;
    }

    /// <summary>
    /// Splits a simple polygon (no self-crossings, either winding, convex or not) into triangles by ear
    /// clipping. Returns indices into <paramref name="points"/>, three per triangle. A polygon with
    /// fewer than three points, or with no area, gives no triangles.
    /// </summary>
    public static List<int> Triangulate(IReadOnlyList<Vector2> points)
    {
        var triangles = new List<int>();
        int n = points.Count;
        if (n < 3) return triangles;
        float area = SignedArea(points);
        if (MathF.Abs(area) < 1e-6f) return triangles;
        float winding = MathF.Sign(area);

        var remaining = new List<int>(n);
        for (int i = 0; i < n; i++) remaining.Add(i);

        int guard = 0;
        int index = 0;
        while (remaining.Count > 3 && guard < remaining.Count)
        {
            int count = remaining.Count;
            int prev = remaining[(index + count - 1) % count];
            int cur = remaining[index % count];
            int next = remaining[(index + 1) % count];
            if (IsEar(points, remaining, prev, cur, next, winding))
            {
                triangles.Add(prev);
                triangles.Add(cur);
                triangles.Add(next);
                remaining.RemoveAt(index % count);
                guard = 0;
                index = Math.Max(0, (index % count) - 1);
            }
            else
            {
                index = (index + 1) % count;
                guard++;
            }
        }

        if (remaining.Count == 3)
        {
            triangles.AddRange(remaining);
        }
        else
        {
            // Self-crossing or degenerate input: no ear could be found. Fan the rest so something draws.
            for (int i = 1; i < remaining.Count - 1; i++)
            {
                triangles.Add(remaining[0]);
                triangles.Add(remaining[i]);
                triangles.Add(remaining[i + 1]);
            }
        }
        return triangles;
    }

    private static bool IsEar(IReadOnlyList<Vector2> p, List<int> remaining, int prev, int cur, int next, float winding)
    {
        Vector2 a = p[prev], b = p[cur], c = p[next];
        if (Cross(a, b, c) * winding <= 0) return false; // reflex or flat corner
        foreach (int i in remaining)
        {
            if (i == prev || i == cur || i == next) continue;
            if (p[i] == a || p[i] == b || p[i] == c) continue;
            if (InTriangle(p[i], a, b, c, winding)) return false;
        }
        return true;
    }

    private static float Cross(Vector2 a, Vector2 b, Vector2 c) =>
        (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);

    private static bool InTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c, float winding) =>
        Cross(a, b, point) * winding >= 0 && Cross(b, c, point) * winding >= 0 && Cross(c, a, point) * winding >= 0;
}
