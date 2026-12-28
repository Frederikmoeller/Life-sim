using Godot;

public partial class SceneTransition : Area2D, IInteractable, IInteractionPrompt
{
    [Export(PropertyHint.File, "*.tscn")] public string TargetScenePath;
    [Export] public string TargetSpawnPoint = "";
    [Export] public bool RequiresInteraction = false;
    [Export] public bool TriggersSleep = false;

    private bool _transitioning;


    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    public string GetInteractionPrompt(PlayerController player)
    {
        return TriggersSleep ? "Sleep" : "Enter";
    }


    private void OnBodyEntered(Node2D body)
    {
        if (body is not PlayerController player)
            return;

        if (!RequiresInteraction)
        {
            Interact(player);
        }
    }


    public void Interact(PlayerController player)
    {
        if (_transitioning)
            return;

        _transitioning = true;

        CallDeferred(nameof(Transition));
    }


    private void Transition()
    {
        if (TriggersSleep)
            TimeManager.Instance.Sleep();

		WorldManager.Instance.ChangeScene(TargetScenePath, false, TargetSpawnPoint);
    }
}