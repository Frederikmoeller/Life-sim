using Godot;

public enum NPCType
{
    Main,
    Supporting,
    Ambient
}

public enum GenderIdentity
{
    Woman,
    Man,
    Futa
}

[GlobalClass]
public partial class NPCDefinition : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public NPCType Type { get; set; } = NPCType.Supporting;
    [Export] public GenderIdentity Gender { get; set; } = GenderIdentity.Woman;
    [Export] public PackedScene ActorScene { get; set; }
    [Export] public Locations DefaultLocationId { get; set; } = Locations.City;
    [Export] public string DefaultSpawnPointId { get; set; } = "";
    [Export] public string OrdinaryConversationId { get; set; } = "";

    [Export] public Godot.Collections.Array<NPCScheduleEntry> ScheduleEntries { get; set; } = new();
}