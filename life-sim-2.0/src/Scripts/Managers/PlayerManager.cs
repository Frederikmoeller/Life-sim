using Godot;

public partial class PlayerManager : Node
{
    public static PlayerManager Instance { get; private set; }

    public PlayerController CurrentPlayer { get; private set; }

    private PackedScene _playerScene;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        _playerScene = GD.Load<PackedScene>(
            "res://src/Scenes/Player.tscn"
        );

        if (_playerScene == null)
            GD.PushError("Failed to load Player.tscn.");
    }

    public void SpawnPlayer(
        GameScene scene,
        string spawnId = "",
        Vector2? position = null
    )
    {
        if (scene == null)
        {
            GD.PushError("Cannot spawn player: scene is null.");
            return;
        }

        if (_playerScene == null)
        {
            GD.PushError("Cannot spawn player: player scene is missing.");
            return;
        }

        DespawnPlayer();

        CurrentPlayer = _playerScene.Instantiate<PlayerController>();
        scene.AddChild(CurrentPlayer);

        if (position.HasValue)
        {
            CurrentPlayer.GlobalPosition = position.Value;
        }
        else
        {
            SpawnPoint spawn = null;

            if (!string.IsNullOrEmpty(spawnId))
                spawn = scene.GetSpawnPoint(spawnId);

            if (spawn == null)
            {
                string defaultSpawnId =
                    scene.GetDefaultSpawnPointId();

                if (!string.IsNullOrEmpty(defaultSpawnId))
                    spawn = scene.GetSpawnPoint(defaultSpawnId);
            }

            if (spawn != null)
                CurrentPlayer.GlobalPosition = spawn.GlobalPosition;
        }

        SetupCamera(scene, CurrentPlayer);
    }

    public void DespawnPlayer()
    {
        if (CurrentPlayer != null &&
            IsInstanceValid(CurrentPlayer))
        {
            CurrentPlayer.QueueFree();
        }

        CurrentPlayer = null;
    }

    private void SetupCamera(
        GameScene scene,
        PlayerController player
    )
    {
        Camera2D camera = player.GetNode<Camera2D>("Camera2D");

        bool exploration =
            scene.Mode == GameMode.Exploration;

        camera.Enabled = exploration;

        if (!exploration)
            return;

        Rect2 bounds = scene.GetCameraBounds();

        camera.LimitLeft = (int)bounds.Position.X;
        camera.LimitTop = (int)bounds.Position.Y;
        camera.LimitRight = (int)bounds.End.X;
        camera.LimitBottom = (int)bounds.End.Y;
    }

    public override void _ExitTree()
    {
        DespawnPlayer();

        if (Instance == this)
            Instance = null;
    }
}