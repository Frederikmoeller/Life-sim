using Godot;
using System;
using System.Threading.Tasks;

public static class ScreenTransition
{
    private static ColorRect _overlay;
    private static bool _running;

    // Call once from MainGame._Ready after UIManager.SetRoot(...)
    public static void Initialize(Control transitionRoot)
    {
        _overlay = new ColorRect
        {
            Name = "ScreenFade",
            Color = new Color(0, 0, 0, 0),
            MouseFilter = Control.MouseFilterEnum.Ignore,
            Visible = false,
            ZIndex = 100
        };

        _overlay.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        transitionRoot.AddChild(_overlay);
    }

    /// <summary>Fades to black, runs the optional action, then fades back in.</summary>
    public static async Task Fade(Action duringBlack = null, float duration = 0.4f)
    {
        if (_running || _overlay == null || !GodotObject.IsInstanceValid(_overlay))
            return;
        
        _running = true;
        _overlay.Visible = true;

        await FadeAlpha(1.0f, duration);
        duringBlack?.Invoke();
        await FadeAlpha(0.0f, duration);

        _overlay.Visible = false;
        _running = false;
    }

    private static async Task FadeAlpha(float alpha, float duration)
    {
        var tween = _overlay.CreateTween();
        tween.TweenProperty(_overlay, "color:a", alpha, duration);
        await _overlay.ToSignal(tween, Tween.SignalName.Finished);
    }
}