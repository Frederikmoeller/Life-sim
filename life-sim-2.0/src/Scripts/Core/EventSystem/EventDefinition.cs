using Godot;

[GlobalClass]
public partial class EventDefinition : Resource
{
    [Export] public string EventId { get; set; } = "";

    [Export(PropertyHint.File, "*.dtl")] public string DialogicTimelinePath { get; set; } = "";

    [Export] public bool AvailableAtStart { get; set; } = false;
    [Export] public bool Repeatable { get; set; } = false;
    [Export] public bool IsForcedEvent { get; set; } = false;
    [Export] public string ResistanceOutcomeId { get; set; } = "";

    [Export] public Godot.Collections.Array<EventCondition> Conditions { get; set; } = new();

    //[Export] public Godot.Collections.Array<EventStep> Steps { get; set; } = new();

    [Export] public Godot.Collections.Array<EventOutcome> Outcomes { get; set; } = new();

}