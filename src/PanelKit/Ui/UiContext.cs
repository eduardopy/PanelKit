using Microsoft.Xna.Framework;
using PanelKit.Drawing;
using PanelKit.Input;

namespace PanelKit.Ui;

/// <summary>
/// What immediate-mode widgets need in one place: the canvas, the input, a clock, the theme and a
/// tooltip sink. <see cref="InputEnabled"/> is switched off for every screen but the top one
/// (see <see cref="Screens.ScreenStack"/>), so screens underneath keep drawing but ignore the pointer.
/// </summary>
public sealed class UiContext
{
    private readonly Canvas? _canvas;
    private string? _tooltip;

    public UiContext(PointerInput input, Canvas? canvas, RectF bounds, Theme? theme = null)
    {
        Input = input;
        _canvas = canvas;
        Bounds = bounds;
        Theme = theme ?? Theme.Default;
    }

    public PointerInput Input { get; }

    /// <summary>The canvas to draw with. A UiContext built without one (for logic-only tests) throws here.</summary>
    public Canvas Canvas => _canvas ?? throw new InvalidOperationException("This UiContext was created without a Canvas.");

    public Theme Theme { get; set; }

    /// <summary>The area tooltips must stay inside, in virtual units. Usually the whole virtual canvas.</summary>
    public RectF Bounds { get; set; }

    /// <summary>Seconds since the UiContext was created, advanced by <see cref="BeginFrame"/>. Handy for pulses and blinks.</summary>
    public float Time { get; private set; }

    public bool InputEnabled { get; set; } = true;

    /// <summary>The tooltip requested this frame, if any.</summary>
    public string? Tooltip => _tooltip;

    /// <summary>Where the tooltip was drawn last, so a caller can avoid covering it.</summary>
    public RectF TooltipRect { get; private set; }

    /// <summary>Call at the start of each Draw, before any widget.</summary>
    public void BeginFrame(float dt)
    {
        Time += dt;
        _tooltip = null;
        InputEnabled = true;
    }

    public bool Hover(RectF rect) => InputEnabled && Input.PointerIn(rect);

    public bool Clicked(RectF rect) => InputEnabled && Input.TryConsumeClick(rect);

    public bool RightClicked(RectF rect) => InputEnabled && Input.TryConsumeRightClick(rect);

    /// <summary>Wheel notches while the pointer is over <paramref name="rect"/>, else 0.</summary>
    public int WheelOver(RectF rect) => Hover(rect) ? Input.WheelSteps : 0;

    /// <summary>Takes a click that lands on a panel's empty background, so nothing drawn later under the
    /// pointer gets it. Call it after the panel's own widgets.</summary>
    public void Swallow(RectF rect)
    {
        if (Hover(rect)) Input.ConsumeAllClicks();
    }

    /// <summary>Shows <paramref name="text"/> as the tooltip this frame. The last call wins.</summary>
    public void SetTooltip(string? text)
    {
        if (InputEnabled && !string.IsNullOrWhiteSpace(text)) _tooltip = text;
    }

    /// <summary>Sets the tooltip only if nothing more specific has set one this frame.</summary>
    public void SetFallbackTooltip(string? text)
    {
        if (_tooltip is null) SetTooltip(text);
    }

    /// <summary>A plain button. Returns true on the frame it is clicked.</summary>
    public bool Button(RectF rect, string label, bool enabled = true, string? tooltip = null)
    {
        bool hover = Hover(rect);
        bool clicked = enabled && Clicked(rect);
        if (hover) SetTooltip(tooltip);
        Color fill = !enabled ? Theme.SurfacePressed : hover && Input.LeftDown ? Theme.SurfacePressed : hover ? Theme.SurfaceHover : Theme.Surface;
        Canvas.FillRect(rect, fill);
        Canvas.StrokeRect(rect, 1, hover && enabled ? Theme.Accent : Theme.Edge);
        Canvas.TextCentered(label, rect, Theme.TextSize, enabled ? Theme.Ink : Theme.InkMuted);
        return clicked;
    }

    /// <summary>Draws this frame's tooltip, if any. Call once, after every screen has drawn.</summary>
    public void DrawTooltip()
    {
        TooltipRect = default;
        if (string.IsNullOrWhiteSpace(_tooltip)) return;
        int size = Theme.TooltipTextSize;
        float Measure(string s) => Canvas.MeasureText(s, size).X;
        float lineHeight = Canvas.LineHeight(size);
        var (lines, width, height) = TooltipLayout.Measure(_tooltip, Bounds, lineHeight, Measure);
        RectF tip = TooltipLayout.Place(Input.Pointer, width, height, Bounds);
        TooltipRect = tip;
        Canvas.FillRect(tip.Offset(4, 5), Theme.Shadow);
        Canvas.FillRect(tip, Theme.Surface);
        Canvas.StrokeRect(tip, 1, Theme.Edge);
        Canvas.FillRect(new RectF(tip.X, tip.Y + 10, 3, MathF.Max(0, tip.Height - 20)), Theme.Accent);
        for (int i = 0; i < lines.Count; i++)
        {
            Canvas.Text(lines[i], tip.X + TooltipLayout.PaddingX, tip.Y + TooltipLayout.PaddingY + i * lineHeight, size, Theme.Ink);
        }
    }
}
