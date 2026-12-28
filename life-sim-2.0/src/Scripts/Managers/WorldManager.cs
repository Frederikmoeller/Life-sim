using Godot;

public partial class WorldManager : Node
{
    public static WorldManager Instance { get; private set; }

    public GameScene CurrentScene { get; private set; }

    public string CurrentScenePath => CurrentScene?.SceneFilePath ?? string.Empty;

    public string TargetSpawnId { get; private set; } = string.Empty;

    public Vector2? TargetPosition { get; private set; }
    private Node _levelRoot;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;
    }

    public void SetSceneRoots(Node2D worldRoot, Node levelRoot)
    {
        _levelRoot = levelRoot;
    }

    public void ChangeScene(string scenePath, bool startingGame = false, string spawnId = "", Vector2? position = null)
    {
        if (string.IsNullOrWhiteSpace(scenePath))
        {
            GD.PushError("Cannot change scene: scene path is empty.");
            return;
        }

        TargetSpawnId = spawnId ?? string.Empty;
        TargetPosition = position;

        _ = ScreenTransition.Fade(() => LoadScene(scenePath, startingGame));
        
    }

    public void ChangeSceneFromDialogic(string scenePath)
    {
        CallDeferred(nameof(BeginDialogicSceneChange), scenePath);
    }

    private void BeginDialogicSceneChange(string scenePath)
    {
        ChangeScene(scenePath);
    }

    private void LoadScene(string scenePath, bool startingGame)
    {
        PackedScene _currentScenePacked;
        if (_levelRoot == null)
        {
            GD.PushError("WorldManager has no level root.");
            return;
        }

        PlayerManager.Instance?.DespawnPlayer();

        if (CurrentScene != null && IsInstanceValid(CurrentScene))
        {
            CurrentScene.QueueFree();
            CurrentScene = null;
        }

        _currentScenePacked = GD.Load<PackedScene>(scenePath);

        if (_currentScenePacked == null)
        {
            GD.PushError($"Failed to load world scene: {scenePath}");
            return;
        }

        Node instance = _currentScenePacked.Instantiate();

        if (instance is not GameScene gameScene)
        {
            GD.PushError($"Scene does not inherit from GameScene: {scenePath}");

            instance.QueueFree();
            return;
        }

        CurrentScene = gameScene;
        _levelRoot.AddChild(CurrentScene);
    }

    public void RegisterScene(GameScene scene)
    {
        if (scene == null)
        {
            GD.PushError("WorldManager received a null scene.");
            return;
        }

        CurrentScene = scene;

        GameManager.Instance.SetMode(scene.Mode);

        EventManager.Instance?.RefreshEventAvailability();

        string spawnId = TargetSpawnId;
        Vector2? position = TargetPosition;

        TargetSpawnId = string.Empty;
        TargetPosition = null;

        if (scene.Mode == GameMode.Exploration)
        {
            PlayerManager.Instance.SpawnPlayer(scene, spawnId, position);
        }
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}