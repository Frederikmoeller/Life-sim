using Godot;

public enum EventConditionType
{
    DayAtLeast,
    DayAtMost,

    DaySectionIs,

    LocationIs,

    LibidoAtLeast,
    LibidoAtMost,

    PersonalCorruptionAtLeast,
    PersonalCorruptionAtMost,
    NPCCorruptionAtLeast,
    NPCCorruptionAtMost,
    WorldCorruptionAtLeast,
    WorldCorruptionAtMost,

    RelationshipAtLeast,
    RelationshipAtMost,

    HasEquipment,
    HasMoney,

    StoryFlagIs,
    EventCompleted,
    EventOutcomeIs
}

[GlobalClass]
public partial class EventCondition : Resource
{
    [Export] public EventConditionType Type { get; set; }

    [Export] public float NumberValue { get; set; }

    [Export] public string Id { get; set; } = "";

    [Export] public bool BoolValue { get; set; } = true;

    [Export] public string OutcomeId { get; set; } = "";

    [Export] public DayTime DaySectionValue { get; set; }

    [Export] public Locations LocationValue { get; set; }
}