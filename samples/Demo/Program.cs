using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using PanelKit;
using PanelKit.Drawing;
using PanelKit.Input;
using PanelKit.Screens;
using PanelKit.Ui;

// Usage: dotnet run                 -> interactive demo
//        dotnet run -- --smoke a.png -> scripted run that saves one frame and exits
string? smokePath = args.Length == 2 && args[0] == "--smoke" ? args[1] : null;
using var game = new DemoGame(smokePath);
game.Run();
return game.ExitCode;

internal sealed class DemoGame : Game
{
    private readonly GraphicsDeviceManager _graphics;
    private readonly string? _smokePath;
    private readonly VirtualViewport _view = new(1600, 900);
    private readonly PointerInput _input = new();
    private readonly ScreenStack _screens = new();
    private Canvas _canvas = null!;
    private UiContext _ui = null!;
    private int _frame;

    public int ExitCode { get; private set; }

    public DemoGame(string? smokePath)
    {
        _smokePath = smokePath;
        _graphics = new GraphicsDeviceManager(this) { PreferredBackBufferWidth = 1280, PreferredBackBufferHeight = 720 };
        IsMouseVisible = true;
        IsFixedTimeStep = true;
        TargetElapsedTime = TimeSpan.FromSeconds(1.0 / 60.0);
        Window.AllowUserResizing = true;
    }

    protected override void LoadContent()
    {
        _canvas = Canvas.WithSystemFont(GraphicsDevice);
        _ui = new UiContext(_input, _canvas, _view.Bounds);
        _screens.Push(new MenuScreen());
    }

    protected override void Update(GameTime gameTime)
    {
        _view.Resize(GraphicsDevice.PresentationParameters.BackBufferWidth, GraphicsDevice.PresentationParameters.BackBufferHeight);
        if (_smokePath is null)
        {
            _input.Update(IsActive, _view.ScreenToVirtual);
        }
        else
        {
            // Scripted input in screen pixels: hover the first button, click it on frame 3, then hover the dialog's OK.
            Vector2 at = _frame < 4 ? _view.ToScreen(new Vector2(800, 380)) : _view.ToScreen(new Vector2(800, 540));
            var mouse = new MouseState((int)at.X, (int)at.Y, 0, _frame == 3 ? ButtonState.Pressed : ButtonState.Released,
                ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
            _input.Update(mouse, default, true, _view.ScreenToVirtual);
        }
        if (_screens.Count == 0) Exit();
        _screens.Update((float)gameTime.ElapsedGameTime.TotalSeconds);
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        GraphicsDevice.Clear(Color.Black);
        _ui.BeginFrame((float)gameTime.ElapsedGameTime.TotalSeconds);
        _canvas.Begin(_view.VirtualToScreen);
        _canvas.VerticalGradient(_view.Bounds, new Color(16, 20, 30), new Color(6, 7, 10));
        _screens.Draw(_ui);
        _ui.DrawTooltip();
        _canvas.End();
        _input.EndFrame();

        if (_smokePath is not null)
        {
            _frame++;
            if (_frame == 2) SaveFrame(Path.ChangeExtension(_smokePath, null) + "-menu.png");
            if (_frame == 8)
            {
                SaveFrame(_smokePath);
                Exit();
            }
        }
        base.Draw(gameTime);
    }

    private void SaveFrame(string path)
    {
        int w = GraphicsDevice.PresentationParameters.BackBufferWidth, h = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var pixels = new Color[w * h];
        GraphicsDevice.GetBackBufferData(pixels);
        using var texture = new Texture2D(GraphicsDevice, w, h);
        // The backbuffer's alpha channel is meaningless on screen; make it opaque so the PNG matches the window.
        for (int i = 0; i < pixels.Length; i++) pixels[i].A = 255;
        texture.SetData(pixels);
        using FileStream file = File.Create(path);
        texture.SaveAsPng(file, w, h);
        bool dialogShown = _screens.Top is DialogScreen;
        Console.WriteLine($"saved {path} ({w}x{h}); dialog open: {dialogShown}");
        ExitCode = dialogShown ? 0 : 1;
    }

    protected override void UnloadContent() => _canvas.Dispose();
}

internal sealed class MenuScreen : Screen
{
    private int _clicks;

    public override void Draw(UiContext ui)
    {
        Canvas c = ui.Canvas;
        var panel = new RectF(560, 220, 480, 460);
        c.FillRoundedRect(panel.Offset(6, 8), 14, new Color(0, 0, 0, 120));
        c.FillRoundedRect(panel, 14, new Color(13, 15, 20));
        c.Text("PanelKit demo", panel.X + 32, panel.Y + 28, 32, ui.Theme.Ink, bold: true);
        c.Glow(new Vector2(panel.Right - 50, panel.Y + 48), 40, ui.Theme.Accent, 0.6f + 0.4f * MathF.Sin(ui.Time * 3));
        c.SoftDisc(new Vector2(panel.Right - 50, panel.Y + 48), 6, ui.Theme.Accent);

        if (ui.Button(new RectF(640, 350, 320, 60), "Open a dialog", tooltip: "Pushes a modal screen. The menu under it keeps drawing but stops taking clicks."))
            Stack!.Push(new DialogScreen());
        if (ui.Button(new RectF(640, 430, 320, 60), $"Clicked {_clicks} times", tooltip: "Each click is claimed by exactly one widget."))
            _clicks++;
        if (ui.Button(new RectF(640, 510, 320, 60), "Quit"))
            Close();
        c.TextWrapped("Resize the window: the layout is drawn in a 1600x900 virtual canvas and letterboxed.",
            panel.X + 32, panel.Bottom - 84, panel.Width - 64, 16, ui.Theme.InkMuted, maxLines: 2);
        ui.Swallow(panel);
    }
}

internal sealed class DialogScreen : Screen
{
    public override void Draw(UiContext ui)
    {
        Canvas c = ui.Canvas;
        c.FillRect(ui.Bounds, ui.Theme.Scrim);
        var box = new RectF(600, 360, 400, 240);
        c.FillRoundedRect(box, 10, ui.Theme.Surface);
        c.StrokeRect(box.Inset(2), 1, ui.Theme.Edge);
        c.Text("A dialog", box.X + 24, box.Y + 20, 24, ui.Theme.Ink, bold: true);
        c.TextWrapped("Only the top screen gets the pointer. Escape or OK closes this.", box.X + 24, box.Y + 64, box.Width - 48, 18, ui.Theme.Ink, maxLines: 3);
        if (ui.Button(new RectF(box.X + 120, box.Bottom - 76, 160, 52), "OK", tooltip: "Closes the dialog.") || ui.Input.TryConsumeKey(Keys.Escape))
            Close();
        ui.Input.ConsumeAllClicks();
    }
}
