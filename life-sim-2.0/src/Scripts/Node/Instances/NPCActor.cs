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
        GetNode("/root/Dialogic").Call("start", "res://src/Data/Conversations/Dialogic/sister_ordinary_01.dtl");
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