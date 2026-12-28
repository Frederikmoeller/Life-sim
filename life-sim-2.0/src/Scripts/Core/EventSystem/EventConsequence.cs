using Godot;

public enum EventConsequenceType
{
    ChangeLibido,
    ChangePersonalCorruption,
    ChangeNpcCorruption,
    ChangeWorldCorruption,
    ChangeRelationship,
    SetStoryFlag,
    GiveMoney,
    TakeMoney,
    UnlockEvent
}

[GlobalClass]
public partial class EventConsequence : Resource
{
    [Export] public EventConsequenceType Type { get; set; }
    
    [Export] public float Amount { get; set; }

    [Export] public string TargetId { get; set; } = "";

    [Export] public bool BoolValue { get; set; } = true;
}