using Godot;

[GlobalClass]
public partial class EventDefinition : Resource
{
    [Export] public string EventId { get; set; } = "";

    [Export] public bool AvailableAtStart { get; set; } = false;
    [Export] public bool Repeatable { get; set; } = false;
    [Export] public Godot.Collections.Array<EventStep> Steps { get; set; } = new();
}