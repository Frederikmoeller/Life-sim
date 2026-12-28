using Godot;
using System.Collections.Generic;

public partial class SaveCoordinator : Node
{
    public static SaveCoordinator Instance { get; private set; }

    public bool CanSave
    {
        get
        {
            if (GameManager.Instance == null)
                return false;

            if (GameManager.Instance.CurrentMode == GameMode.Sokoban)
                return false;

            if (WorldManager.Instance?.CurrentScene == null)
                return false;

            PlayerController player = PlayerManager.Instance?.CurrentPlayer;

            return player != null && IsInstanceValid(player);
        }
    }

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        if (TimeManager.Instance != null)
            TimeManager.Instance.MorningStarted += OnMorningStarted;
    }

    public void SaveGame(int slot)
    {
        if (!CanSave)
        {
            GD.Print("Saving is unavailable right now.");
            return;
        }

        PlayerController player = PlayerManager.Instance.CurrentPlayer;

        SaveData data = new SaveData
        {
            Stats = StatManager.Instance?.CaptureState() ?? new StatsData(),
            Time = TimeManager.Instance?.GetSaveData() ?? new TimeData(),
            ScenePath = WorldManager.Instance.CurrentScenePath,
            Player = player.GetSaveData(),
            World = WorldStateManager.Instance?.GetSaveData() ?? new WorldData(),
            Inventory = InventoryManager.Instance?.GetSaveData() ?? new InventoryData(),
            NPCs = NPCManager.Instance?.CaptureState() ?? new List<NPCData>(),
            Events = EventManager.Instance?.GetSaveData() ?? new EventProgressData()
        };

        SaveManager.Instance.SaveGame(data, slot);
    }

    public void LoadGame(int slot)
    {
        if (SaveManager.Instance == null)
        {
            GD.PushError("Cannot load: SaveManager is unavailable.");
            return;
        }

        SaveData data = SaveManager.Instance.LoadSaveData(slot);

        if (data == null)
            return;

        TimeManager.Instance?.Load(data.Time);
        StatManager.Instance?.RestoreState(data.Stats);
        WorldStateManager.Instance?.Load(data.World);
        InventoryManager.Instance?.Load(data.Inventory);
        NPCManager.Instance?.RestoreState(data.NPCs);

        if (string.IsNullOrWhiteSpace(data.ScenePath))
        {
            GD.PushError("Save has no scene path.");
            return;
        }

        PlayerData playerData = data.Player ?? new PlayerData();

        WorldManager.Instance.ChangeScene(
            data.ScenePath,
            position: new Vector2(
                playerData.PositionX,
                playerData.PositionY
            )
        );
        EventManager.Instance?.Load(data.Events);
    }

    private void OnMorningStarted(int day)
    {
        SaveGame(1);
    }

    public override void _ExitTree()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.MorningStarted -= OnMorningStarted;

        if (Instance == this)
            Instance = null;
    }
}