using Microsoft.Xna.Framework;

namespace PanelKit.Input;

/// <summary>
/// Tells a right click from a right-button drag (for example drag-to-look or drag-to-pan).
/// A press that travels further than <see cref="Threshold"/> pixels becomes a drag and never
/// produces a click; a press released before that is a click.
/// </summary>
public sealed class RightDragGesture
{
    private Vector2 _origin;
    private bool _down;
    private bool _armed = true;

    public RightDragGesture(float threshold = 6f) => Threshold = threshold;

    /// <summary>How far, in screen pixels, the pointer may move before the press counts as a drag.</summary>
    public float Threshold { get; }

    /// <summary>True from the moment the press passes the threshold until the button is released.</summary>
    public bool Dragging { get; private set; }

    /// <summary>Where the current press started, in screen pixels.</summary>
    public Vector2 Origin => _origin;

    /// <summary>Feed one sample; returns true on the sample where a click completes.</summary>
    public bool Update(Vector2 pointer, bool down)
    {
        if (!down)
        {
            bool click = _armed && _down && !Dragging;
            _down = Dragging = false;
            _armed = true;
            return click;
        }
        if (!_armed) return false;
        if (!_down)
        {
            _origin = pointer;
            _down = true;
        }
        if (Vector2.DistanceSquared(pointer, _origin) > Threshold * Threshold) Dragging = true;
        return false;
    }

    /// <summary>Drops the current press: no click and no drag until the button has been released.</summary>
    public void Cancel()
    {
        _down = Dragging = false;
        _armed = false;
    }
}
