using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using PanelKit;
using PanelKit.Input;

namespace PanelKit.Tests;

public class InputTests
{
    private static readonly RectF Everywhere = new(-10000, -10000, 20000, 20000);

    internal static MouseState Mouse(int x, int y, bool left = false, bool right = false, int wheel = 0, bool middle = false) =>
        new(x, y, wheel, Btn(left), Btn(middle), Btn(right), ButtonState.Released, ButtonState.Released);

    private static ButtonState Btn(bool down) => down ? ButtonState.Pressed : ButtonState.Released;

    internal static PointerInput Focused(MouseState? first = null, KeyboardState? keys = null)
    {
        var input = new PointerInput();
        input.Update(first ?? Mouse(0, 0), keys ?? default, true, Matrix.Identity);
        input.EndFrame();
        return input;
    }

    private static void Tick(PointerInput input, MouseState mouse, KeyboardState keys = default, bool active = true) =>
        input.Update(mouse, keys, active, Matrix.Identity);

    [Fact]
    public void A_press_on_the_first_of_two_updates_survives_until_draw()
    {
        var input = Focused();
        Tick(input, Mouse(5, 5, left: true));
        Tick(input, Mouse(5, 5, left: true)); // catch-up tick: button still down, no new edge
        Assert.True(input.LeftPressed);
        Assert.True(input.TryConsumeClick(Everywhere));
    }

    [Fact]
    public void A_click_pressed_and_released_between_two_draws_still_counts()
    {
        var input = Focused();
        Tick(input, Mouse(5, 5, left: true));
        Tick(input, Mouse(5, 5));
        Assert.True(input.LeftPressed);
        Assert.True(input.LeftReleased);
        Assert.False(input.LeftDown);
    }

    [Fact]
    public void EndFrame_clears_the_latches()
    {
        var input = Focused();
        Tick(input, Mouse(5, 5, left: true));
        input.EndFrame();
        Tick(input, Mouse(5, 5, left: true));
        Assert.False(input.LeftPressed);
        Assert.True(input.LeftDown);
    }

    [Fact]
    public void Only_the_first_claimant_gets_a_click()
    {
        var input = Focused();
        Tick(input, Mouse(50, 50, left: true));
        var front = new RectF(40, 40, 20, 20);
        var back = new RectF(0, 0, 100, 100);
        Assert.True(input.TryConsumeClick(front));
        Assert.False(input.TryConsumeClick(back));
        Assert.False(input.ClickPending);
    }

    [Fact]
    public void A_click_outside_a_rect_is_left_for_others()
    {
        var input = Focused();
        Tick(input, Mouse(50, 50, left: true));
        Assert.False(input.TryConsumeClick(new RectF(0, 0, 10, 10)));
        Assert.True(input.TryConsumeClick(new RectF(40, 40, 20, 20)));
    }

    [Fact]
    public void ConsumeAllClicks_blocks_click_through()
    {
        var input = Focused();
        Tick(input, Mouse(50, 50, left: true));
        input.ConsumeAllClicks();
        Assert.False(input.TryConsumeClick(Everywhere));
    }

    [Fact]
    public void The_pointer_is_mapped_into_virtual_units()
    {
        var view = new VirtualViewport(1600, 900);
        view.Resize(800, 450);
        var input = new PointerInput();
        input.Update(Mouse(400, 225), default, true, view.ScreenToVirtual);
        Assert.Equal(new Vector2(800, 450), input.Pointer);
        Assert.Equal(new Vector2(400, 225), input.ScreenPointer);
    }

    [Fact]
    public void The_click_that_focuses_the_window_is_ignored()
    {
        var input = new PointerInput();
        Tick(input, Mouse(5, 5), active: false);
        Tick(input, Mouse(5, 5, left: true), active: true);
        Assert.False(input.LeftPressed);
        Tick(input, Mouse(5, 5, left: true));
        Assert.False(input.LeftPressed); // still the same held press
        Tick(input, Mouse(5, 5));
        Tick(input, Mouse(5, 5, left: true));
        Assert.True(input.LeftPressed);
    }

    [Fact]
    public void Losing_focus_drops_held_buttons_and_latches()
    {
        var input = Focused();
        Tick(input, Mouse(5, 5, left: true));
        Tick(input, Mouse(5, 5, left: true), active: false);
        Assert.False(input.LeftDown);
        Assert.False(input.LeftPressed);
        Assert.False(input.KeyDown(Keys.A));
    }

    [Fact]
    public void Wheel_notches_add_up_across_updates()
    {
        var input = Focused();
        Tick(input, Mouse(0, 0, wheel: 120));
        Tick(input, Mouse(0, 0, wheel: 360));
        Assert.Equal(3, input.WheelSteps);
        input.EndFrame();
        Assert.Equal(0, input.WheelSteps);
    }

    [Fact]
    public void Small_touchpad_wheel_deltas_are_not_lost()
    {
        var input = Focused();
        int wheel = 0;
        int total = 0;
        for (int i = 0; i < 12; i++)
        {
            wheel += 30;
            Tick(input, Mouse(0, 0, wheel: wheel));
            total += input.WheelSteps;
            input.EndFrame();
        }
        Assert.Equal(3, total);
    }

    [Fact]
    public void Wheel_scrolling_down_is_negative()
    {
        var input = Focused(Mouse(0, 0, wheel: 1200));
        Tick(input, Mouse(0, 0, wheel: 960));
        Assert.Equal(-2, input.WheelSteps);
    }

    [Fact]
    public void A_key_pressed_on_a_catch_up_tick_is_latched()
    {
        var input = Focused();
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Escape));
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Escape));
        Assert.True(input.KeyPressed(Keys.Escape));
        input.EndFrame();
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Escape));
        Assert.False(input.KeyPressed(Keys.Escape));
        Assert.True(input.KeyDown(Keys.Escape));
    }

    [Fact]
    public void A_key_tapped_between_draws_still_counts()
    {
        var input = Focused();
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Space));
        Tick(input, Mouse(0, 0), default);
        Assert.True(input.KeyPressed(Keys.Space));
    }

    [Fact]
    public void Only_one_layer_gets_to_consume_a_key()
    {
        var input = Focused();
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Escape));
        Assert.True(input.TryConsumeKey(Keys.Escape));
        Assert.False(input.TryConsumeKey(Keys.Escape));
        Assert.True(input.KeyPressed(Keys.Escape));
    }

    [Fact]
    public void A_key_held_while_focus_returns_does_not_fire()
    {
        var input = new PointerInput();
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Enter), active: false);
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Enter), active: true);
        Tick(input, Mouse(0, 0), new KeyboardState(Keys.Enter));
        Assert.False(input.KeyPressed(Keys.Enter));
    }

    [Fact]
    public void A_short_right_press_is_a_right_click()
    {
        var input = Focused();
        Tick(input, Mouse(100, 100, right: true));
        Tick(input, Mouse(102, 101, right: true));
        Assert.False(input.RightClickPending); // completes on release
        Tick(input, Mouse(102, 101));
        Assert.True(input.TryConsumeRightClick(Everywhere));
        Assert.False(input.TryConsumeRightClick(Everywhere));
    }

    [Fact]
    public void A_right_drag_is_not_a_click()
    {
        var input = Focused();
        Tick(input, Mouse(100, 100, right: true));
        Tick(input, Mouse(120, 100, right: true));
        Assert.True(input.RightDragging);
        Tick(input, Mouse(100, 100, right: true)); // coming back doesn't undo the drag
        Tick(input, Mouse(100, 100));
        Assert.False(input.RightDragging);
        Assert.False(input.RightClickPending);
    }

    [Fact]
    public void A_cancelled_right_press_gives_nothing_until_released()
    {
        var input = Focused();
        Tick(input, Mouse(100, 100, right: true));
        input.CancelRightGesture();
        Tick(input, Mouse(100, 100));
        Assert.False(input.RightClickPending);
        Tick(input, Mouse(100, 100, right: true));
        Tick(input, Mouse(100, 100));
        Assert.True(input.RightClickPending);
    }

    [Fact]
    public void The_pointer_override_wins_until_cleared()
    {
        var input = Focused();
        Tick(input, Mouse(10, 10, left: true));
        input.SetPointerOverride(new Vector2(500, 500));
        Assert.False(input.TryConsumeClick(new RectF(0, 0, 50, 50)));
        Assert.True(input.TryConsumeClick(new RectF(490, 490, 20, 20)));
        input.SetPointerOverride(null);
        Assert.Equal(new Vector2(10, 10), input.Pointer);
    }

    [Fact]
    public void Middle_press_is_latched()
    {
        var input = Focused();
        Tick(input, Mouse(0, 0, middle: true));
        Tick(input, Mouse(0, 0));
        Assert.True(input.MiddlePressed);
    }

    [Fact]
    public void A_right_press_held_while_focus_returns_is_not_a_click()
    {
        var input = new PointerInput();
        Tick(input, Mouse(5, 5), active: false);
        Tick(input, Mouse(5, 5, right: true), active: true);
        Tick(input, Mouse(5, 5));
        Assert.False(input.RightClickPending);
        Tick(input, Mouse(5, 5, right: true));
        Tick(input, Mouse(5, 5));
        Assert.True(input.RightClickPending);
    }

    [Fact]
    public void Gesture_threshold_is_configurable()
    {
        var gesture = new RightDragGesture(threshold: 2);
        Assert.False(gesture.Update(new Vector2(0, 0), true));
        gesture.Update(new Vector2(3, 0), true);
        Assert.True(gesture.Dragging);
        Assert.False(gesture.Update(new Vector2(3, 0), false));
    }
}
