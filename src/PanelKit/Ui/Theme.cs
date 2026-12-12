using Microsoft.Xna.Framework;

namespace PanelKit.Ui;

/// <summary>The few colours and sizes the built-in widgets and tooltip use. Replace it to restyle them.</summary>
public sealed record Theme
{
    public Color Surface { get; init; } = new(24, 27, 33);
    public Color SurfaceHover { get; init; } = new(38, 43, 52);
    public Color SurfacePressed { get; init; } = new(18, 20, 25);
    public Color Edge { get; init; } = new(78, 86, 100);
    public Color Accent { get; init; } = new(236, 168, 72);
    public Color Ink { get; init; } = new(226, 230, 236);
    public Color InkMuted { get; init; } = new(140, 148, 160);
    public Color Shadow { get; init; } = new(0, 0, 0, 125);
    public Color Scrim { get; init; } = new(0, 0, 0, 150);
    public int TextSize { get; init; } = 18;
    public int TooltipTextSize { get; init; } = 16;

    public static Theme Default { get; } = new();
}
