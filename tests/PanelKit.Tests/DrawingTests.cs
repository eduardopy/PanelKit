using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PanelKit.Drawing;

namespace PanelKit.Tests;

public class DrawingTests
{
    private static (ShapeBuffer Buffer, List<VertexPositionColor> Flushed) Collecting(int capacity = 3000)
    {
        var flushed = new List<VertexPositionColor>();
        var buffer = new ShapeBuffer(capacity, (v, n) => flushed.AddRange(v.Take(n)));
        return (buffer, flushed);
    }

    private static float Area(IEnumerable<VertexPositionColor> vertices)
    {
        var v = vertices.ToArray();
        float total = 0;
        for (int i = 0; i + 2 < v.Length; i += 3)
        {
            Vector3 a = v[i].Position, b = v[i + 1].Position, c = v[i + 2].Position;
            total += MathF.Abs((b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X)) / 2f;
        }
        return total;
    }

    [Fact]
    public void A_rect_is_two_triangles_covering_its_area()
    {
        var (buffer, _) = Collecting();
        buffer.FillRect(new RectF(10, 10, 30, 20), Color.Red);
        Assert.Equal(6, buffer.Count);
        Assert.Equal(600, Area(buffer.Pending.ToArray()), 2);
        Assert.All(buffer.Pending.ToArray(), v => Assert.Equal(Color.Red, v.Color));
    }

    [Fact]
    public void A_stroke_stays_inside_the_rect()
    {
        var (buffer, _) = Collecting();
        var rect = new RectF(0, 0, 100, 50);
        buffer.StrokeRect(rect, 4, Color.White);
        foreach (var v in buffer.Pending.ToArray())
        {
            Assert.InRange(v.Position.X, 0, 100);
            Assert.InRange(v.Position.Y, 0, 50);
        }
        Assert.Equal(100 * 50 - 92 * 42, Area(buffer.Pending.ToArray()), 2);
    }

    [Fact]
    public void Empty_shapes_add_nothing()
    {
        var (buffer, _) = Collecting();
        buffer.FillRect(new RectF(0, 0, 0, 10), Color.Red);
        buffer.Line(Vector2.One, Vector2.One, 3, Color.Red);
        buffer.FillCircle(Vector2.Zero, 0, Color.Red);
        buffer.FillPolygon([Vector2.Zero, Vector2.One], Color.Red);
        Assert.Equal(0, buffer.Count);
    }

    [Fact]
    public void A_line_is_a_quad_of_its_length_times_thickness()
    {
        var (buffer, _) = Collecting();
        buffer.Line(new Vector2(0, 0), new Vector2(30, 40), 2, Color.White);
        Assert.Equal(100, Area(buffer.Pending.ToArray()), 2);
    }

    [Fact]
    public void A_circle_is_close_to_pi_r_squared()
    {
        var (buffer, _) = Collecting();
        buffer.FillCircle(Vector2.Zero, 10, Color.White, segments: 64);
        Assert.Equal(MathF.PI * 100, Area(buffer.Pending.ToArray()), 0);
    }

    [Fact]
    public void A_full_buffer_flushes_whole_triangles_and_keeps_order()
    {
        var (buffer, flushed) = Collecting(capacity: 10); // rounds down to 9
        for (int i = 0; i < 5; i++) buffer.Triangle(new Vector2(i, 0), new Vector2(i, 1), new Vector2(i + 1, 0), Color.White);
        Assert.Equal(9, flushed.Count);
        buffer.Flush();
        Assert.Equal(15, flushed.Count);
        Assert.Equal(new float[] { 0, 1, 2, 3, 4 }, flushed.Where((_, i) => i % 3 == 0).Select(v => v.Position.X));
        buffer.Flush();
        Assert.Equal(15, flushed.Count);
    }

    [Fact]
    public void Gradient_corners_get_their_colours()
    {
        var (buffer, _) = Collecting();
        buffer.VerticalGradient(new RectF(0, 0, 10, 10), Color.Black, Color.White);
        foreach (var v in buffer.Pending.ToArray())
            Assert.Equal(v.Position.Y == 0 ? Color.Black : Color.White, v.Color);
    }

    [Fact]
    public void A_concave_polygon_is_filled_without_spilling()
    {
        // An L shape: a fan from its centroid would cover the notch.
        Vector2[] l = [new(0, 0), new(30, 0), new(30, 10), new(10, 10), new(10, 30), new(0, 30)];
        var (buffer, _) = Collecting();
        buffer.FillPolygon(l, Color.White);
        Assert.Equal(12, buffer.Count);
        Assert.Equal(500, Area(buffer.Pending.ToArray()), 2);
    }

    [Fact]
    public void Triangulation_works_in_either_winding()
    {
        Vector2[] star = Enumerable.Range(0, 10).Select(i =>
        {
            float r = i % 2 == 0 ? 50 : 20;
            float a = i * MathF.PI / 5;
            return new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
        }).ToArray();
        float expected = MathF.Abs(Polygons.SignedArea(star));
        foreach (var points in new[] { star, star.Reverse().ToArray() })
        {
            List<int> tris = Polygons.Triangulate(points);
            Assert.Equal((points.Length - 2) * 3, tris.Count);
            float area = 0;
            for (int i = 0; i < tris.Count; i += 3)
                area += MathF.Abs(Polygons.SignedArea([points[tris[i]], points[tris[i + 1]], points[tris[i + 2]]]));
            Assert.Equal(expected, area, 1);
        }
    }

    [Fact]
    public void Collinear_points_and_flat_polygons_are_handled()
    {
        Vector2[] withMidpoints = [new(0, 0), new(5, 0), new(10, 0), new(10, 10), new(0, 10)];
        var (buffer, _) = Collecting();
        buffer.FillPolygon(withMidpoints, Color.White);
        Assert.Equal(100, Area(buffer.Pending.ToArray()), 2);
        Assert.Empty(Polygons.Triangulate([new(0, 0), new(5, 0), new(10, 0)]));
    }

    [Fact]
    public void Rounded_rect_area_matches_the_formula()
    {
        var (buffer, _) = Collecting();
        buffer.FillRoundedRect(new RectF(0, 0, 100, 60), 10, Color.White, cornerSegments: 32);
        float expected = 100 * 60 - (4 - MathF.PI) * 100;
        Assert.Equal(expected, Area(buffer.Pending.ToArray()), 0);
    }

    [Fact]
    public void Rounded_rect_radius_is_capped()
    {
        var (buffer, _) = Collecting();
        buffer.FillRoundedRect(new RectF(0, 0, 40, 20), 500, Color.White);
        foreach (var v in buffer.Pending.ToArray())
        {
            Assert.InRange(v.Position.X, -0.01f, 40.01f);
            Assert.InRange(v.Position.Y, -0.01f, 20.01f);
        }
    }

    [Fact]
    public void Radial_textures_are_premultiplied_and_fade_out()
    {
        Color[] glow = RadialTexture.Pixels(32, RadialTexture.Glow);
        Color centre = glow[16 * 32 + 16];
        Color corner = glow[0];
        Assert.True(centre.A > 200);
        Assert.Equal(0, corner.A);
        Assert.All(glow, c => Assert.True(c.R == c.A && c.G == c.A && c.B == c.A));
        Assert.Equal(255, RadialTexture.Pixels(16, RadialTexture.SoftDisc)[8 * 16 + 8].A);
    }
}
