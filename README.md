# PanelKit

Immediate-mode 2D UI plumbing for MonoGame. It's the part every MonoGame game writes again: input
that doesn't lose clicks, one widget per click, a virtual canvas that letterboxes, text that wraps,
tooltips that stay on screen, a screen stack, and a canvas that draws shapes and text in the order
you call it.

It is not a widget library. There's one `Button` to show the pattern; the point is the layer under
your own widgets.

![The demo menu with a tooltip](docs/demo-menu.png)

## Why

**Clicks get dropped.** With `IsFixedTimeStep = true` MonoGame can run two Updates before one Draw.
If you compute "pressed this frame" in Update and read it in Draw, a press that lands on the first of
the two catch-up ticks is gone by the time your button looks. `PointerInput` latches press edges,
releases, key presses and wheel notches until you call `EndFrame()` after drawing.

**Two panels both act on one click.** `TryConsumeClick(rect)` gives the click to the first widget that
asks for it inside its rectangle. A modal calls `ConsumeAllClicks()` so nothing behind it reacts.

**Text and shapes come out in the wrong order.** A SpriteBatch for text plus a separate shape pass
draws all shapes first or all text first. `Canvas` flushes whichever batch is open when you switch, so
a label sits on its panel and the next panel covers both.

## Use

```csharp
var view = new VirtualViewport(1600, 900);       // lay out in 1600x900, letterboxed to any window
var input = new PointerInput();
var screens = new ScreenStack();
Canvas canvas;  UiContext ui;

protected override void LoadContent()
{
    canvas = new Canvas(GraphicsDevice, Fonts.FromFiles("Content/Inter.ttf"));
    ui = new UiContext(input, canvas, view.Bounds);
    screens.Push(new MenuScreen());
}

protected override void Update(GameTime t)
{
    var pp = GraphicsDevice.PresentationParameters;
    view.Resize(pp.BackBufferWidth, pp.BackBufferHeight);
    input.Update(IsActive, view.ScreenToVirtual);  // every Update, even catch-up ones
    screens.Update((float)t.ElapsedGameTime.TotalSeconds);
}

protected override void Draw(GameTime t)
{
    GraphicsDevice.Clear(Color.Black);
    ui.BeginFrame((float)t.ElapsedGameTime.TotalSeconds);
    canvas.Begin(view.VirtualToScreen);
    screens.Draw(ui);       // only the top screen gets the pointer
    ui.DrawTooltip();       // above everything
    canvas.End();
    input.EndFrame();       // clears the latches
}

class MenuScreen : Screen
{
    public override void Draw(UiContext ui)
    {
        ui.Canvas.FillRoundedRect(new RectF(560, 220, 480, 460), 14, ui.Theme.Surface);
        if (ui.Button(new RectF(640, 350, 320, 60), "Settings", tooltip: "Sound, video and controls."))
            Stack!.Push(new SettingsScreen());
        if (ui.Input.TryConsumeKey(Keys.Escape)) Close();
    }
}
```

`samples/Demo` is a complete game you can run with `dotnet run --project samples/Demo`.

## What's in it

| Type | What it does |
| --- | --- |
| `PointerInput` | Mouse and keyboard in virtual units. Latched presses, releases, keys and wheel. One owner per click (`TryConsumeClick`, `TryConsumeRightClick`, `ConsumeAllClicks`) and per key (`TryConsumeKey`). Right click vs right drag. Ignores the click that focuses the window and anything held across a focus change. Touchpad wheel deltas smaller than a notch add up instead of vanishing. A pointer override for UI drawn under its own transform. Takes `MouseState`/`KeyboardState` snapshots, so you can drive it from scripts or replays. |
| `RightDragGesture` | The right click vs drag rule on its own (6 px by default). |
| `VirtualViewport` | Fixed virtual size, uniform scale, letterbox or pillarbox, both matrices. |
| `RectF` | Float rectangle with a half-open `Contains` (neighbours never share an edge pixel), `Inset`, `Offset`, `Intersect`, `TakeTop`/`TakeLeft` for cutting layouts. |
| `TextFlow` | `Wrap`, `Fit` (cut with ".."), `Limit` (max lines, with " ..." on the last), against any measure function. `Fit` binary-searches, so long strings cost about log n measurements. |
| `TooltipLayout` | Sizes a tooltip and places it by the pointer, flipping above near the bottom and clamped inside the bounds. |
| `UiContext` | Input gating for the top screen, `Hover`/`Clicked`/`WheelOver`/`Swallow`, a tooltip sink with a fallback, a clock, a `Theme`, and one `Button`. |
| `Screen`, `ScreenStack` | Every screen updates; only the top gets input. Screens can close themselves mid-frame. A screen with `CoversBelow` skips drawing the ones under it. |
| `Canvas` | Rectangles, gradients, outlines, rounded rectangles, lines, circles, rings, polygons (concave ones too, by ear clipping), textures, additive glows and soft dots made in code, and FontStashSharp text with centring, right alignment, fitting and wrapping. |
| `ShapeBuffer`, `Polygons`, `RadialTexture` | The tessellation and sprite generation behind `Canvas`, usable on their own and testable without a GPU. |
| `Fonts` | Load font files, or find a common system font for a prototype. |

## Notes

- Shape colours are straight alpha. Text and textures are premultiplied, so fade them with `color * alpha`.
- Read keys with `KeyPressed` in either Update or Draw; it's latched like the mouse.
- `PanelKit` references `MonoGame.Framework.DesktopGL` privately, so your game picks its own MonoGame
  platform package. It depends on `FontStashSharp.MonoGame` for text.
- Targets .NET 8.

## Tests

```
dotnet test tests/PanelKit.Tests
```

The tests feed `PointerInput` scripted mouse and keyboard states (two Updates per Draw, focus loss,
touchpad wheels, right drags), check wrapping and tooltip placement, the screen stack, and the
triangles `ShapeBuffer` produces (areas of rectangles, strokes, circles, concave polygons, rounded
rectangles). Drawing itself is checked by running the demo under a virtual display in CI.

## Where it came from

Pulled out of the UI layer of a MonoGame game of mine and cleaned up for general use.

## License

Not chosen yet. Add one before making the repository public.
