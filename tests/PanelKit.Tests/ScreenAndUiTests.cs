using Microsoft.Xna.Framework;
using PanelKit.Input;
using PanelKit.Screens;
using PanelKit.Ui;

namespace PanelKit.Tests;

public class ScreenAndUiTests
{
    private sealed class Probe(string name, List<string> log, bool covers = false) : Screen
    {
        public RectF Area = new(0, 0, 100, 100);
        public bool GotClick;
        public bool SawInput;
        public Action<Probe>? OnDraw;
        public override bool CoversBelow => covers;
        public override void OnPush() => log.Add($"push {name}");
        public override void OnPop() => log.Add($"pop {name}");
        public override void Update(float dt, bool isTop) => log.Add($"update {name} {(isTop ? "top" : "below")}");

        public override void Draw(UiContext ui)
        {
            log.Add($"draw {name}");
            SawInput = ui.InputEnabled;
            GotClick |= ui.Clicked(Area);
            OnDraw?.Invoke(this);
        }
    }

    private static UiContext ClickedUi(Vector2 at)
    {
        var input = InputTests.Focused();
        input.Update(InputTests.Mouse((int)at.X, (int)at.Y, left: true), default, true, Matrix.Identity);
        return new UiContext(input, null, new RectF(0, 0, 1600, 900));
    }

    [Fact]
    public void Every_screen_updates_and_draws_but_only_the_top_gets_input()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        var game = new Probe("game", log);
        var pause = new Probe("pause", log);
        stack.Push(game);
        stack.Push(pause);
        var ui = ClickedUi(new Vector2(50, 50));

        stack.Update(0.016f);
        stack.Draw(ui);

        Assert.Contains("update game below", log);
        Assert.Contains("update pause top", log);
        Assert.False(game.SawInput);
        Assert.True(pause.SawInput);
        Assert.False(game.GotClick);
        Assert.True(pause.GotClick);
        Assert.True(ui.InputEnabled);
    }

    [Fact]
    public void Screens_draw_bottom_to_top()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        stack.Push(new Probe("a", log));
        stack.Push(new Probe("b", log));
        stack.Draw(ClickedUi(Vector2.Zero));
        Assert.Equal(["draw a", "draw b"], log.Where(l => l.StartsWith("draw")));
    }

    [Fact]
    public void A_covering_screen_hides_the_ones_below()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        stack.Push(new Probe("world", log));
        stack.Push(new Probe("menu", log, covers: true));
        stack.Push(new Probe("dialog", log));
        stack.Draw(ClickedUi(Vector2.Zero));
        Assert.Equal(["draw menu", "draw dialog"], log.Where(l => l.StartsWith("draw")));
    }

    [Fact]
    public void A_screen_can_close_itself_while_drawing()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        var below = new Probe("below", log);
        var dialog = new Probe("dialog", log) { OnDraw = p => p.Close() };
        stack.Push(below);
        stack.Push(dialog);
        stack.Draw(ClickedUi(Vector2.Zero));
        Assert.Same(below, stack.Top);
        Assert.Null(dialog.Stack);
        Assert.Contains("pop dialog", log);
    }

    [Fact]
    public void A_screen_removed_partway_through_a_frame_is_skipped()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        var top = new Probe("top", log);
        var bottom = new Probe("bottom", log) { OnDraw = _ => top.Close() };
        stack.Push(bottom);
        stack.Push(top);
        stack.Draw(ClickedUi(Vector2.Zero));
        Assert.DoesNotContain("draw top", log);
    }

    [Fact]
    public void Push_pop_and_clear()
    {
        var log = new List<string>();
        var stack = new ScreenStack();
        var a = new Probe("a", log);
        var b = new Probe("b", log);
        stack.Push(a);
        stack.Push(b);
        Assert.Throws<InvalidOperationException>(() => stack.Push(a));
        Assert.Same(b, stack.Pop());
        stack.Push(b);
        stack.Clear();
        Assert.Equal(0, stack.Count);
        Assert.Null(stack.Pop());
        Assert.Equal(["push a", "push b", "pop b", "push b", "pop b", "pop a"], log);
    }

    [Fact]
    public void Disabled_input_hides_hover_clicks_wheel_and_tooltips()
    {
        var ui = ClickedUi(new Vector2(10, 10));
        var rect = new RectF(0, 0, 50, 50);
        ui.InputEnabled = false;
        Assert.False(ui.Hover(rect));
        Assert.False(ui.Clicked(rect));
        Assert.Equal(0, ui.WheelOver(rect));
        ui.SetTooltip("nope");
        Assert.Null(ui.Tooltip);
        ui.InputEnabled = true;
        Assert.True(ui.Hover(rect));
        Assert.True(ui.Clicked(rect));
    }

    [Fact]
    public void Fallback_tooltip_never_replaces_a_specific_one()
    {
        var ui = ClickedUi(Vector2.Zero);
        ui.SetTooltip("specific");
        ui.SetFallbackTooltip("general");
        Assert.Equal("specific", ui.Tooltip);
        ui.BeginFrame(0.1f);
        Assert.Null(ui.Tooltip);
        ui.SetFallbackTooltip("general");
        ui.SetTooltip("   ");
        Assert.Equal("general", ui.Tooltip);
        Assert.Equal(0.1f, ui.Time, 5);
    }

    [Fact]
    public void Swallow_stops_a_panel_background_click_reaching_what_is_drawn_later()
    {
        var ui = ClickedUi(new Vector2(10, 10));
        ui.Swallow(new RectF(0, 0, 100, 100));
        Assert.False(ui.Clicked(new RectF(0, 0, 20, 20)));
    }

    [Fact]
    public void A_ui_without_a_canvas_says_so()
    {
        var ui = new UiContext(new PointerInput(), null, new RectF(0, 0, 10, 10));
        Assert.Throws<InvalidOperationException>(() => ui.Canvas);
    }
}
