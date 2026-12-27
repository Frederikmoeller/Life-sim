using Godot;

[GlobalClass]
public partial class EventStep : Resource
{
    //Stable identifier for this step, useful when saving progress
    [Export] public string DisplayName { get; set; } = "";

    [Export] public Godot.Collections.Array<EventAction> Actions { get; set; } = new();
}