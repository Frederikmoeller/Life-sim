using Godot;

[GlobalClass]
public partial class EventOutcome : Resource
{
    [Export] public string OutcomeId { get; set; } = "";

    [Export] public Godot.Collections.Array<EventConsequence> Consequences { get; set; } = new();
}