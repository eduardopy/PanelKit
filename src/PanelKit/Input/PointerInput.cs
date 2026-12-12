using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace PanelKit.Input;

/// <summary>
/// Mouse and keyboard for immediate-mode UI, in virtual-canvas coordinates.
/// </summary>
/// <remarks>
/// <para>Call <see cref="Update(bool, Matrix)"/> in every <c>Game.Update</c> and <see cref="EndFrame"/> at the
/// end of every <c>Game.Draw</c>. With a fixed time step MonoGame can run two or more Updates before one
/// Draw. Immediate-mode widgets look for clicks during Draw, so press edges, releases, key presses and
/// wheel motion are latched until <see cref="EndFrame"/> instead of being recomputed each Update.
/// Recomputing them drops any press that lands on the first of two catch-up ticks.</para>
/// <para>Each click has one owner. The first widget whose <see cref="TryConsumeClick"/> succeeds gets it,
/// so overlapping panels can't both act on one press. A modal calls <see cref="ConsumeAllClicks"/> to
/// stop clicks reaching what is under it.</para>
/// </remarks>
public sealed class PointerInput
{
    /// <summary>One notch of a standard mouse wheel in MonoGame's ScrollWheelValue units.</summary>
    public const int WheelNotch = 120;

    private MouseState _mouse;
    private MouseState _previousMouse;
    private KeyboardState _keys;
    private KeyboardState _previousKeys;
    private bool _active;
    private bool _clickConsumed;
    private bool _rightClickConsumed;
    private bool _rightClicked;
    private int _wheelRemainder;
    private Vector2 _pointer;
    private Vector2 _screenPointer;
    private Vector2? _pointerOverride;
    private readonly RightDragGesture _rightGesture;
    private readonly HashSet<Keys> _keysPressed = [];
    private readonly HashSet<Keys> _keysConsumed = [];

    public PointerInput(float rightDragThreshold = 6f)
    {
        _rightGesture = new RightDragGesture(rightDragThreshold);
    }

    /// <summary>Pointer in virtual units, or the override while one is set.</summary>
    public Vector2 Pointer => _pointerOverride ?? _pointer;

    /// <summary>Pointer in screen pixels, ignoring any override.</summary>
    public Vector2 ScreenPointer => _screenPointer;

    /// <summary>The window had focus at the last Update.</summary>
    public bool Active => _active;

    public bool LeftPressed { get; private set; }
    public bool LeftReleased { get; private set; }
    public bool LeftDown { get; private set; }
    public bool RightPressed { get; private set; }
    public bool RightDown { get; private set; }
    public bool MiddlePressed { get; private set; }

    /// <summary>The right button is held and has moved past the drag threshold.</summary>
    public bool RightDragging => _rightGesture.Dragging;

    /// <summary>Whole wheel notches since the last <see cref="EndFrame"/>; positive is away from the user.
    /// Touchpads send small deltas, so the part of a notch left over carries into the next frame.</summary>
    public int WheelSteps { get; private set; }

    /// <summary>Reads the real mouse and keyboard. Call once per Update.</summary>
    public void Update(bool windowActive, Matrix screenToVirtual) =>
        Update(Mouse.GetState(), Keyboard.GetState(), windowActive, screenToVirtual);

    /// <summary>Feeds a snapshot. Use this to drive the UI from recorded or scripted input, and in tests.</summary>
    public void Update(MouseState mouse, KeyboardState keys, bool windowActive, Matrix screenToVirtual)
    {
        bool regained = windowActive && !_active;
        _previousMouse = _mouse;
        _previousKeys = _keys;
        _mouse = mouse;
        _keys = keys;
        _active = windowActive;
        _screenPointer = new Vector2(mouse.X, mouse.Y);
        _pointer = Vector2.Transform(_screenPointer, screenToVirtual);

        // Losing focus, or getting it back, starts from a clean slate: the click that focused
        // the window, or a key released in another app, must not act here.
        if (!_active || regained)
        {
            _previousMouse = _mouse;
            _previousKeys = _keys;
            LeftDown = RightDown = false;
            _wheelRemainder = 0;
            _rightGesture.Cancel();
            // A right button already up re-arms the gesture; one held through the change stays dead until released.
            _rightGesture.Update(_screenPointer, _active && mouse.RightButton == ButtonState.Pressed);
            EndFrame();
            return;
        }

        LeftPressed |= Pressed(mouse.LeftButton, _previousMouse.LeftButton);
        LeftReleased |= Pressed(_previousMouse.LeftButton, mouse.LeftButton);
        RightPressed |= Pressed(mouse.RightButton, _previousMouse.RightButton);
        MiddlePressed |= Pressed(mouse.MiddleButton, _previousMouse.MiddleButton);
        LeftDown = mouse.LeftButton == ButtonState.Pressed;
        RightDown = mouse.RightButton == ButtonState.Pressed;
        _rightClicked |= _rightGesture.Update(_screenPointer, RightDown);

        _wheelRemainder += mouse.ScrollWheelValue - _previousMouse.ScrollWheelValue;
        int steps = _wheelRemainder / WheelNotch;
        _wheelRemainder -= steps * WheelNotch;
        WheelSteps += steps;

        foreach (Keys key in keys.GetPressedKeys())
        {
            if (_previousKeys.IsKeyUp(key)) _keysPressed.Add(key);
        }
    }

    /// <summary>Clears latched presses and claims. Call once at the end of each Draw.</summary>
    public void EndFrame()
    {
        LeftPressed = LeftReleased = RightPressed = MiddlePressed = false;
        _rightClicked = false;
        WheelSteps = 0;
        _clickConsumed = _rightClickConsumed = false;
        _keysPressed.Clear();
        _keysConsumed.Clear();
    }

    public bool PointerIn(RectF rect) => rect.Contains(Pointer);

    /// <summary>A left press this frame that nothing has claimed yet.</summary>
    public bool ClickPending => LeftPressed && !_clickConsumed;

    /// <summary>A right click (a press released before it became a drag) that nothing has claimed yet.</summary>
    public bool RightClickPending => _rightClicked && !_rightClickConsumed;

    /// <summary>Claims this frame's left click if it landed in <paramref name="rect"/> and nobody has it yet.</summary>
    public bool TryConsumeClick(RectF rect)
    {
        if (!ClickPending || !rect.Contains(Pointer)) return false;
        _clickConsumed = true;
        return true;
    }

    /// <summary>Claims this frame's right click if it landed in <paramref name="rect"/> and nobody has it yet.</summary>
    /// <remarks>Right clicks complete on release, so a right-button drag never claims anything.</remarks>
    public bool TryConsumeRightClick(RectF rect)
    {
        if (!RightClickPending || !rect.Contains(Pointer)) return false;
        _rightClickConsumed = true;
        return true;
    }

    /// <summary>Marks any pending clicks as taken. A modal's backdrop calls this to block click-through.</summary>
    public void ConsumeAllClicks()
    {
        _clickConsumed = true;
        _rightClickConsumed = true;
    }

    /// <summary>Drops the current right-button press so it ends as neither a click nor a drag.</summary>
    public void CancelRightGesture()
    {
        _rightGesture.Cancel();
        _rightClicked = false;
    }

    /// <summary>The key went down since the last frame (latched across catch-up Updates).</summary>
    public bool KeyPressed(Keys key) => _keysPressed.Contains(key);

    /// <summary>Like <see cref="KeyPressed"/>, but only the first caller each frame gets true.
    /// Use it for keys such as Escape that two layers might both answer.</summary>
    public bool TryConsumeKey(Keys key) => _keysPressed.Contains(key) && _keysConsumed.Add(key);

    public bool KeyDown(Keys key) => _active && _keys.IsKeyDown(key);

    public bool ShiftDown => KeyDown(Keys.LeftShift) || KeyDown(Keys.RightShift);
    public bool ControlDown => KeyDown(Keys.LeftControl) || KeyDown(Keys.RightControl);

    /// <summary>
    /// Replaces the pointer while part of the UI is drawn under its own transform (a scrolled list,
    /// a zoomed map, a panel drawn in perspective): pass the pointer mapped into that space, draw, then
    /// pass null. Set and clear it within one frame.
    /// </summary>
    public void SetPointerOverride(Vector2? pointer) => _pointerOverride = pointer;

    private static bool Pressed(ButtonState now, ButtonState before) =>
        now == ButtonState.Pressed && before == ButtonState.Released;
}
