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

        Vector2 boardSize = new Vector2(
            level.Width * GridUtils.TileSize,
            level.Height * GridUtils.TileSize
        );

        camera.Position = boardSize / 2f;
    }

    private void FitCamera()
    {
        Level level = MinigameManager.Instance.CurrentLevel;
        Vector2 viewportSize = GetViewportRect().Size;

        if (level == null || viewportSize.X <= 0f || viewportSize.Y <= 0f)
            return;

        // Largest whole number of screen pixels each 32px tile can occupy
        // while keeping the entire board in the 640x360 viewport.
        float pixelsPerTile = Mathf.Floor(Mathf.Min(
            viewportSize.X / level.Width,
            viewportSize.Y / level.Height
        ));

        pixelsPerTile = Mathf.Max(1f, pixelsPerTile);

        // A tile is 32 world pixels, so this gives finer steps than
        // restricting camera.Zoom to whole numbers.
        float zoom = pixelsPerTile / GridUtils.TileSize;
        camera.Zoom = new Vector2(zoom, zoom);

        // Align the camera center to a screen-pixel boundary.
        Vector2 snappedPosition = new Vector2(
            Mathf.Round(camera.Position.X * zoom) / zoom,
            Mathf.Round(camera.Position.Y * zoom) / zoom
        );

        camera.Position = snappedPosition;
    }

    private async void OnLevelCompleted()
    {
        await ToSignal(GetTree().CreateTimer(1.0), Timer.SignalName.Timeout);

        TimeManager.Instance.AdvanceMinutes(60);
        WorldManager.Instance.ChangeScene(TargetScenePath, false, "FrontDoor");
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