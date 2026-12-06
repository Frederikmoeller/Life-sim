using Godot;

public partial class InteractionPrompt : Control
{
    [Export] private Label _label;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        Hide();
    }

    public void ShowPrompt(string actionText)
    {
        _label.Text = $"[E] {actionText}";
        Show();
    }

    public void HidePrompt()
    {
        Hide();
    }
}
