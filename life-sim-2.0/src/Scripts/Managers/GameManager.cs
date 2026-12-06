using Godot;

public enum GameMode
{
    Exploration,
    Sokoban
}

public partial class GameManager : Node
{

    public static GameManager Instance { get; private set; }

    public GameMode CurrentMode { get; private set; }


    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public void StartGame()
    {
        WorldManager.Instance.ChangeScene("res://src/Scenes/Levels/players_room.tscn");
    }

    public void SetMode(GameMode mode)
    {
        CurrentMode = mode;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}
