using Godot;

public partial class MainGame : Node
{
    [Export] private Node2D World;
    [Export] private Node LevelRoot;
    [Export] private Control HudRoot;
    [Export] private Control PauseRoot;
    [Export] private Control TransitionRoot;
    [Export] private Control DebugRoot;
    public override void _Ready()
    {
        WorldManager.Instance.SetSceneRoots(World, LevelRoot);
        UIManager.Instance.SetRoots(HudRoot, PauseRoot, TransitionRoot, DebugRoot);
        ScreenTransition.Initialize(TransitionRoot);
        UIManager.Instance.ShowMainMenu();
    }
}