using Microsoft.Xna.Framework;
using PanelKit.Ui;

namespace PanelKit.Tests;

public class LayoutTests
{
    private static readonly RectF Screen = new(0, 0, 1600, 900);

    [Fact]
    public void Contains_is_half_open_so_neighbours_never_share_a_point()
    {
        var left = new RectF(0, 0, 100, 100);
        var right = new RectF(100, 0, 100, 100);
        var edge = new Vector2(100, 50);
        Assert.False(left.Contains(edge));
        Assert.True(right.Contains(edge));
        Assert.True(left.Contains(Vector2.Zero));
    }

    [Fact]
    public void Rect_helpers()
    {
        var r = new RectF(10, 20, 100, 50);
        Assert.Equal(new RectF(15, 25, 90, 40), r.Inset(5));
        Assert.Equal(new RectF(20, 25, 80, 40), r.Inset(10, 5));
        Assert.Equal(new RectF(13, 24, 100, 50), r.Offset(3, 4));
        Assert.Equal(new Vector2(60, 45), r.Center);
        Assert.Equal(new RectF(50, 40, 60, 30), r.Intersect(new RectF(50, 40, 500, 500)));
        Assert.True(r.Intersect(new RectF(500, 500, 10, 10)).IsEmpty);
        Assert.Equal(RectF.FromEdges(10, 20, 110, 70), r);
    }

    [Fact]
    public void Take_cuts_strips_off_a_rect()
    {
        var r = new RectF(0, 0, 100, 100);
        RectF header = r.TakeTop(30, out RectF body);
        Assert.Equal(new RectF(0, 0, 100, 30), header);
        Assert.Equal(new RectF(0, 30, 100, 70), body);
        RectF side = body.TakeLeft(200, out RectF rest);
        Assert.Equal(new RectF(0, 30, 100, 70), side);
        Assert.Equal(0, rest.Width);
    }

    [Fact]
    public void Viewport_letterboxes_a_wide_window()
    {
        var view = new VirtualViewport(1600, 900);
        view.Resize(2000, 900);
        Assert.Equal(1f, view.Scale);
        Assert.Equal(new RectF(200, 0, 1600, 900), view.ScreenArea);
        Assert.Equal(new Vector2(0, 0), view.ToVirtual(new Vector2(200, 0)));
    }

    [Fact]
    public void Viewport_pillarboxes_a_tall_window_and_round_trips()
    {
        var view = new VirtualViewport(1600, 900);
        view.Resize(800, 900);
        Assert.Equal(0.5f, view.Scale);
        Assert.Equal(225, view.ScreenArea.Y, 3);
        var p = new Vector2(1234, 567);
        Vector2 back = view.ToVirtual(view.ToScreen(p));
        Assert.Equal(p.X, back.X, 3);
        Assert.Equal(p.Y, back.Y, 3);
    }

    [Fact]
    public void Viewport_survives_a_minimised_window()
    {
        var view = new VirtualViewport(1600, 900);
        view.Resize(0, 0);
        Assert.True(view.Scale > 0);
    }

    [Fact]
    public void Tooltip_sits_below_right_of_the_pointer()
    {
        RectF tip = TooltipLayout.Place(new Vector2(100, 100), 200, 60, Screen);
        Assert.Equal(new RectF(120, 124, 200, 60), tip);
    }

    [Fact]
    public void Tooltip_flips_above_near_the_bottom()
    {
        RectF tip = TooltipLayout.Place(new Vector2(100, 880), 200, 60, Screen);
        Assert.Equal(880 - 60 - 18, tip.Y);
    }

    [Fact]
    public void Tooltip_slides_left_at_the_right_edge()
    {
        RectF tip = TooltipLayout.Place(new Vector2(1590, 100), 200, 60, Screen);
        Assert.Equal(1600 - 200 - 12, tip.X);
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1600, 900)]
    [InlineData(-50, 2000)]
    [InlineData(800, 30)]
    public void Tooltip_always_stays_inside_the_bounds(float x, float y)
    {
        RectF tip = TooltipLayout.Place(new Vector2(x, y), 300, 120, Screen);
        Assert.True(tip.X >= Screen.X + 12 && tip.Right <= Screen.Right - 12);
        Assert.True(tip.Y >= Screen.Y + 12 && tip.Bottom <= Screen.Bottom - 12);
    }

    [Fact]
    public void Tooltip_bigger_than_the_bounds_pins_to_the_top_left()
    {
        var small = new RectF(0, 0, 100, 100);
        RectF tip = TooltipLayout.Place(new Vector2(50, 50), 300, 300, small);
        Assert.Equal(12, tip.X);
        Assert.Equal(12, tip.Y);
    }

    [Fact]
    public void Tooltip_text_is_wrapped_and_limited_to_the_bounds()
    {
        static float Mono(string s) => s.Length * 10;
        string text = string.Join(' ', Enumerable.Repeat("word", 400));
        var (lines, width, height) = TooltipLayout.Measure(text, new RectF(0, 0, 400, 200), 20, Mono);
        Assert.True(width <= 400 - 24);
        Assert.True(height <= 200 - 24);
        Assert.EndsWith("..", lines[^1]);
    }

    [Fact]
    public void A_short_tooltip_keeps_its_minimum_width()
    {
        var (lines, width, height) = TooltipLayout.Measure("hi", Screen, 20, s => s.Length * 10);
        Assert.Single(lines);
        Assert.Equal(TooltipLayout.MinWidth + 2 * TooltipLayout.PaddingX, width);
        Assert.Equal(20 + 2 * TooltipLayout.PaddingY, height);
    }
}
