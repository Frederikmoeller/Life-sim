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

        //InventoryManager.Instance.AddItem("EggVibrator");
        //InventoryManager.Instance.Equip("EggVibrator");

        //StatManager.Instance.ApplyStimulus(10f, "debug_test");
    }

    public void StartGame()
    {
        WorldManager.Instance.ChangeScene("res://src/Scenes/Levels/players_room.tscn", true);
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
