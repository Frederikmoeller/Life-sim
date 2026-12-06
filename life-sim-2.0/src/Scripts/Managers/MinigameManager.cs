using Godot;

public partial class MinigameManager : Node
{
    public static MinigameManager Instance { get; private set; }

    [Signal]
    public delegate void LevelCompletedEventHandler();

    public Level CurrentLevel { get; private set; }

    private SokobanGenerator _generator;
    private RandomNumberGenerator _rng;
    private bool _levelComplete;

    public override void _Ready()
    {
        Instance = this;
        ProcessMode = ProcessModeEnum.Always;

        _rng = new RandomNumberGenerator();
        _rng.Randomize();
    }

    public void RegisterGenerator(SokobanGenerator generator)
    {
        if (generator == null)
        {
            GD.PushError("MinigameManager received a null Sokoban generator.");

            return;
        }

        _generator = generator;
    }

    public void StartNewSokobanGame()
    {
        if (_generator == null)
        {
            GD.PushError("Cannot start Sokoban: generator has not been registered.");

            return;
        }

        _levelComplete = false;

        int boardSize = _rng.RandiRange(10, 20);
        int boxCount = _rng.RandiRange(3, 7);

        CurrentLevel = _generator.GenerateLevel(boardSize, boxCount);

        if (CurrentLevel == null)
        {
            GD.PushError("Sokoban generator returned a null level.");
        }
    }

    public void Restart()
    {
        if (_generator == null || CurrentLevel == null)
        {
            GD.PushError("Cannot restart Sokoban: no active level.");

            return;
        }

        _levelComplete = false;

        CurrentLevel.Reset();
        _generator.ResetLevel(CurrentLevel);
    }

    public void CheckCompletion()
    {
        if (_levelComplete || CurrentLevel == null)
            return;

        if (!CurrentLevel.IsSolved())
            return;

        _levelComplete = true;

        EmitSignal(SignalName.LevelCompleted);
        GD.Print("Sokoban level completed.");
    }

    public void ClearCurrentMinigame()
    {
        CurrentLevel = null;
        _generator = null;
        _levelComplete = false;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}