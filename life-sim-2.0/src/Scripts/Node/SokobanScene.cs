using Godot;

public partial class SokobanScene : GameScene
{
    [Export(PropertyHint.File, "*.tscn")] public string TargetScenePath;
    private Camera2D camera;

    public override void _Ready()
    {
        camera = GetNode<Camera2D>("Camera2D");

        SokobanGenerator generator = GetNode<SokobanGenerator>("SokobanGenerator");

        WorldManager.Instance.RegisterScene(this);

        GameManager.Instance.SetMode(GameMode.Sokoban);

        MinigameManager.Instance.RegisterGenerator(generator);
        MinigameManager.Instance.StartNewSokobanGame();

        MinigameManager.Instance.LevelCompleted += OnLevelCompleted;

        camera.Enabled = true;
        CenterCamera();
        FitCamera();
    }

    private void CenterCamera()
    {
        Level level = MinigameManager.Instance.CurrentLevel;

        Vector2 center = new Vector2(
            level.Width * 32 / 2f,
            level.Height * 32 / 2f
        );

        camera.Position = center;
    }

    private void FitCamera()
    {
        Level level = MinigameManager.Instance.CurrentLevel;

        float boardWidth = level.Width * 32;
        float boardHeight = level.Height * 32;

        float viewSize = 500f;

        float zoom = viewSize / Mathf.Max(
            boardWidth,
            boardHeight
        );

        camera.Zoom = new Vector2(zoom, zoom);
    }

    private async void OnLevelCompleted()
    {
        await ToSignal(GetTree().CreateTimer(1.0), Timer.SignalName.Timeout);

        TimeManager.Instance.AdvanceMinutes(60);
        WorldManager.Instance.ChangeScene(TargetScenePath, "FrontDoor");
    }

    public override void _ExitTree()
    {
        if (MinigameManager.Instance != null)
        {
            MinigameManager.Instance.LevelCompleted -=
                OnLevelCompleted;
        }

        MinigameManager.Instance?.ClearCurrentMinigame();
    }
}