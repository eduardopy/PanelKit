using PanelKit.Ui;

namespace PanelKit.Screens;

/// <summary>
/// A plain stack of screens. All of them update every frame so animations below an overlay keep
/// running; only the top one has <see cref="UiContext.InputEnabled"/> set while it draws.
/// Screens may push, pop or close themselves from Update or Draw: a screen removed partway through
/// a frame is skipped for the rest of it, and one added appears from the next frame.
/// </summary>
public sealed class ScreenStack
{
    private readonly List<Screen> _stack = [];

    public Screen? Top => _stack.Count == 0 ? null : _stack[^1];
    public int Count => _stack.Count;
    public IReadOnlyList<Screen> Screens => _stack;

    public void Push(Screen screen)
    {
        if (screen.Stack is not null) throw new InvalidOperationException("That screen is already on a stack.");
        _stack.Add(screen);
        screen.Stack = this;
        screen.OnPush();
    }

    /// <summary>Removes the top screen and returns it, or null if the stack is empty.</summary>
    public Screen? Pop()
    {
        Screen? top = Top;
        if (top is not null) Remove(top);
        return top;
    }

    public bool Remove(Screen screen)
    {
        if (!_stack.Remove(screen)) return false;
        screen.Stack = null;
        screen.OnPop();
        return true;
    }

    /// <summary>Pops every screen, top first.</summary>
    public void Clear()
    {
        while (_stack.Count > 0) Pop();
    }

    public void Update(float dt)
    {
        Screen? top = Top;
        foreach (Screen screen in _stack.ToArray())
        {
            if (screen.Stack == this) screen.Update(dt, ReferenceEquals(screen, top));
        }
    }

    public void Draw(UiContext ui)
    {
        Screen[] frame = _stack.ToArray();
        Screen? top = Top;
        int first = 0;
        for (int i = frame.Length - 1; i >= 0; i--)
        {
            if (frame[i].CoversBelow) { first = i; break; }
        }
        for (int i = first; i < frame.Length; i++)
        {
            Screen screen = frame[i];
            if (screen.Stack != this) continue;
            ui.InputEnabled = ReferenceEquals(screen, top);
            screen.Draw(ui);
        }
        ui.InputEnabled = true;
    }
}
