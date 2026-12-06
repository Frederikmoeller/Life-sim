using Godot;

public partial class NPCActor : CharacterBody2D, IInteractable, IInteractionPrompt
{
    [Export] public NPCDefinition Definition { get; set; }

    public string NpcId => Definition?.Id ?? "";

    public override void _Ready()
    {
        if (Definition == null)
        {
            GD.PushWarning($"{Name} has no NPC definition assigned.");
            return;
        }

        NPCManager.Instance?.RegisterDefinition(Definition);
        NPCManager.Instance?.RegisterActor(this);
    }

    public void Interact(PlayerController player)
    {
        GD.Print($"Talked to NPC: {Definition.DisplayName}");
    }

    public string GetInteractionPrompt(PlayerController player)
    {
        return "Talk";
    }

    public override void _ExitTree()
    {
        NPCManager.Instance?.UnregisterActor(this);
    }
}