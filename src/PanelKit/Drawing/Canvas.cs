using FontStashSharp;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using PanelKit.Text;

namespace PanelKit.Drawing;

/// <summary>
/// An immediate-mode 2D surface: shapes, text and sprites, drawn in the order you call them.
/// </summary>
/// <remarks>
/// Shapes go through one triangle batch and text and sprites through one SpriteBatch. Switching
/// from one to the other flushes the batch in use, so a label drawn on a panel stays on top of it
/// and a panel drawn later covers both, which a single SpriteBatch plus a separate shape pass can't do.
/// Keep calls of one kind together where the order doesn't matter to save flushes.
/// Shape colours are straight alpha; text and sprites are premultiplied, so fade them with
/// <c>color * alpha</c>.
/// </remarks>
public sealed class Canvas : IDisposable
{
    private const int MaxShapeVertices = 16384;
    private const int GlowSize = 128;
    private const int DiscSize = 64;

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _sprites;
    private readonly BasicEffect _effect;
    private readonly ShapeBuffer _shapes;
    private readonly FontSystem _font;
    private readonly FontSystem _bold;
    private readonly bool _ownsFonts;
    private readonly Texture2D _glow;
    private readonly Texture2D _disc;
    private Matrix _transform = Matrix.Identity;
    private Mode _mode = Mode.None;

    private enum Mode { None, Shapes, Sprites, Additive }

    /// <param name="device">The game's graphics device.</param>
    /// <param name="font">The regular face.</param>
    /// <param name="bold">The bold face; the regular one is used when null.</param>
    /// <param name="ownsFonts">Dispose the fonts with the canvas.</param>
    public Canvas(GraphicsDevice device, FontSystem font, FontSystem? bold = null, bool ownsFonts = true)
    {
        _device = device;
        _sprites = new SpriteBatch(device);
        _effect = new BasicEffect(device) { VertexColorEnabled = true, TextureEnabled = false, LightingEnabled = false, View = Matrix.Identity };
        _shapes = new ShapeBuffer(MaxShapeVertices, DrawTriangles);
        _font = font;
        _bold = bold ?? font;
        _ownsFonts = ownsFonts;
        _glow = RadialTexture.Create(device, GlowSize, RadialTexture.Glow);
        _disc = RadialTexture.Create(device, DiscSize, RadialTexture.SoftDisc);
    }

    /// <summary>A canvas using a common system sans-serif font. Good for prototypes.</summary>
    public static Canvas WithSystemFont(GraphicsDevice device)
    {
        FontSystem regular = Fonts.FromSystem(Fonts.CommonSans);
        string? boldPath = Fonts.FindSystemFont(Fonts.CommonSansBold);
        return new Canvas(device, regular, boldPath is null ? null : Fonts.FromFiles(boldPath));
    }

    /// <summary>The batch shapes collect in. Use it to add shapes of your own between canvas calls.</summary>
    public ShapeBuffer Shapes
    {
        get { EnterShapes(); return _shapes; }
    }

    public GraphicsDevice Device => _device;

    /// <summary>The transform passed to <see cref="Begin"/>.</summary>
    public Matrix Transform => _transform;

    /// <summary>
    /// Starts drawing. Pass <see cref="VirtualViewport.VirtualToScreen"/> to draw in virtual units.
    /// The projection follows the current viewport, so the canvas can also draw into a render target:
    /// End, set the target, Begin again.
    /// </summary>
    public void Begin(Matrix transform)
    {
        _transform = transform;
        Viewport vp = _device.Viewport;
        _effect.Projection = Matrix.CreateOrthographicOffCenter(0, vp.Width, vp.Height, 0, 0, 1);
        _effect.World = transform;
        _mode = Mode.None;
        _shapes.Clear();
    }

    /// <summary>Flushes whatever is pending. Call before changing render target or ending the frame.</summary>
    public void End()
    {
        if (_mode == Mode.Shapes) _shapes.Flush();
        else if (_mode != Mode.None) _sprites.End();
        _mode = Mode.None;
    }

    // ----- shapes -----

    public void FillRect(RectF rect, Color color) => Shapes.FillRect(rect, color);
    public void VerticalGradient(RectF rect, Color top, Color bottom) => Shapes.VerticalGradient(rect, top, bottom);
    public void StrokeRect(RectF rect, float thickness, Color color) => Shapes.StrokeRect(rect, thickness, color);
    public void FillRoundedRect(RectF rect, float radius, Color color) => Shapes.FillRoundedRect(rect, radius, color);
    public void Line(Vector2 from, Vector2 to, float thickness, Color color) => Shapes.Line(from, to, thickness, color);
    public void FillTriangle(Vector2 a, Vector2 b, Vector2 c, Color color) => Shapes.Triangle(a, b, c, color);
    public void FillCircle(Vector2 center, float radius, Color color, int segments = 28) => Shapes.FillCircle(center, radius, color, segments);
    public void StrokeCircle(Vector2 center, float radius, float thickness, Color color, int segments = 36) => Shapes.StrokeCircle(center, radius, thickness, color, segments);
    public void FillPolygon(IReadOnlyList<Vector2> points, Color color) => Shapes.FillPolygon(points, color);
    public void StrokePolygon(IReadOnlyList<Vector2> points, float thickness, Color color) => Shapes.StrokePolygon(points, thickness, color);

    // ----- sprites and lights -----

    /// <summary>Draws a texture stretched over a rectangle, optionally as additive light.</summary>
    public void DrawTexture(Texture2D texture, RectF dest, Color tint, bool additive = false)
    {
        EnterSprites(additive ? Mode.Additive : Mode.Sprites);
        _sprites.Draw(texture, dest.ToRectangle(), tint);
    }

    public void DrawTexture(Texture2D texture, RectF dest, Rectangle source, Color tint)
    {
        EnterSprites(Mode.Sprites);
        _sprites.Draw(texture, dest.Position, source, tint, 0, Vector2.Zero,
            new Vector2(dest.Width / source.Width, dest.Height / source.Height), SpriteEffects.None, 0);
    }

    /// <summary>When false, the Glow methods draw nothing, so a settings toggle can switch all glows off.</summary>
    public bool GlowEnabled { get; set; } = true;

    /// <summary>A soft additive light, <paramref name="radius"/> units to its faint edge.</summary>
    public void Glow(Vector2 center, float radius, Color color, float intensity = 1f) =>
        Glow(center, radius, radius, color, intensity);

    public void Glow(Vector2 center, float radiusX, float radiusY, Color color, float intensity = 1f)
    {
        if (!GlowEnabled || radiusX <= 0 || radiusY <= 0 || intensity <= 0) return;
        EnterSprites(Mode.Additive);
        _sprites.Draw(_glow, center, null, color * intensity, 0f, new Vector2(GlowSize / 2f),
            new Vector2(radiusX * 2 / GlowSize, radiusY * 2 / GlowSize), SpriteEffects.None, 0f);
    }

    /// <summary>A small anti-aliased dot, crisper than <see cref="FillCircle"/> at a few pixels across.</summary>
    public void SoftDisc(Vector2 center, float radius, Color color)
    {
        if (radius <= 0) return;
        EnterSprites(Mode.Sprites);
        _sprites.Draw(_disc, center, null, color, 0f, new Vector2(DiscSize / 2f), radius * 2f / DiscSize, SpriteEffects.None, 0f);
    }

    // ----- text -----

    public SpriteFontBase Font(int size, bool bold = false) => (bold ? _bold : _font).GetFont(size);

    public void Text(string? text, float x, float y, int size, Color color, bool bold = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        EnterSprites(Mode.Sprites);
        Font(size, bold).DrawText(_sprites, text, new Vector2(MathF.Round(x), MathF.Round(y)), color);
    }

    public Vector2 MeasureText(string? text, int size, bool bold = false) =>
        string.IsNullOrEmpty(text) ? Vector2.Zero : Font(size, bold).MeasureString(text);

    /// <summary>The distance from one line of text to the next at this size.</summary>
    public float LineHeight(int size, bool bold = false) => Font(size, bold).LineHeight;

    public void TextCentered(string? text, RectF area, int size, Color color, bool bold = false)
    {
        Vector2 measured = MeasureText(text, size, bold);
        Text(text, area.X + (area.Width - measured.X) / 2f, area.Y + (area.Height - measured.Y) / 2f, size, color, bold);
    }

    public void TextRight(string? text, float right, float y, int size, Color color, bool bold = false) =>
        Text(text, right - MeasureText(text, size, bold).X, y, size, color, bold);

    /// <summary>Draws text cut with ".." to fit <paramref name="maxWidth"/>.</summary>
    public void TextFitted(string? text, float x, float y, float maxWidth, int size, Color color, bool bold = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        Text(TextFlow.Fit(text, maxWidth, s => MeasureText(s, size, bold).X), x, y, size, color, bold);
    }

    /// <summary>Word-wraps into at most <paramref name="maxLines"/> lines and returns the y below the last one.</summary>
    public float TextWrapped(string? text, float x, float y, float maxWidth, int size, Color color, int maxLines = int.MaxValue, bool bold = false)
    {
        float lineHeight = LineHeight(size, bold);
        foreach (string line in TextFlow.WrapLimited(text, maxWidth, maxLines, s => MeasureText(s, size, bold).X))
        {
            Text(line, x, y, size, color, bold);
            y += lineHeight;
        }
        return y;
    }

    public void Dispose()
    {
        _sprites.Dispose();
        _effect.Dispose();
        _glow.Dispose();
        _disc.Dispose();
        if (_ownsFonts)
        {
            _font.Dispose();
            if (!ReferenceEquals(_bold, _font)) _bold.Dispose();
        }
    }

    // ----- batching -----

    private void EnterShapes()
    {
        if (_mode == Mode.Shapes) return;
        if (_mode != Mode.None) _sprites.End();
        _mode = Mode.Shapes;
    }

    private void EnterSprites(Mode mode)
    {
        if (_mode == mode) return;
        if (_mode == Mode.Shapes) _shapes.Flush();
        else if (_mode != Mode.None) _sprites.End();
        _sprites.Begin(SpriteSortMode.Deferred, mode == Mode.Additive ? BlendState.Additive : BlendState.AlphaBlend,
            SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, _transform);
        _mode = mode;
    }

    private void DrawTriangles(VertexPositionColor[] vertices, int count)
    {
        _device.BlendState = BlendState.NonPremultiplied;
        _device.RasterizerState = RasterizerState.CullNone;
        _device.DepthStencilState = DepthStencilState.None;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.TriangleList, vertices, 0, count / 3);
        }
    }
}
