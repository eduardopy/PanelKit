using PanelKit.Ui;

namespace PanelKit.Screens;

/// <summary>
/// One layer of the UI: a menu, a pause overlay, a dialog. Every screen in a <see cref="ScreenStack"/>
/// updates and draws each frame, but only the top one gets the pointer.
/// </summary>
public abstract class Screen
{
    /// <summary>The stack this screen is on, or null when it isn't on one.</summary>
    public ScreenStack? Stack { get; internal set; }

    /// <summary>True when this screen fills the view, so the screens under it needn't be drawn.</summary>
    public virtual bool CoversBelow => false;

    public virtual void OnPush() { }

    public virtual void OnPop() { }

    /// <param name="dt">Seconds since the last update.</param>
    /// <param name="isTop">Whether this screen is the top of the stack this frame.</param>
    public virtual void Update(float dt, bool isTop) { }

    public abstract void Draw(UiContext ui);

    /// <summary>Takes this screen off its stack.</summary>
    public void Close() => Stack?.Remove(this);
}
