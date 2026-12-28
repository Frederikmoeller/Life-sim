using Godot;
using System.Collections.Generic;

public class SaveData
{
    public TimeData Time { get; set; } = new();
    public string Version { get; set; } = "0.1b";
    public SaveMetadata Metadata { get; set; } = new();
    public string ScenePath { get; set; } = "";
    public PlayerData Player { get; set; } = new();
    public WorldData World { get; set; } = new();
    public InventoryData Inventory { get; set; } = new();
    public StatsData Stats { get; set; } = new();
    public List<NPCData> NPCs { get; set; } = new();
    public EventProgressData Events { get; set; } = new();
}

public class PlayerData
{
    public float PositionX { get; set; }
    public float PositionY { get; set; }
}

public class SaveMetadata
{
    public string SaveName { get; set; } = "New Save";

    public long CreatedAt { get; set; }

    public long LastPlayed { get; set; }
}

public class WorldData
{
    public Dictionary<string, bool> Flags { get; set; } = new();

    public Dictionary<string, int> Values { get; set; } = new();

    public Dictionary<string, float> Amounts { get; set; } = new();

    public Dictionary<string, string> Choices { get; set; } = new();
}

public class InventoryData
{
    public int Money { get; set; }
    public Dictionary<string, int> Items { get; set; } = new();
    public Dictionary<string, string> EquippedItems { get; set; } = new();
}

public class StatsData
{
    public float Libido { get; set; }
    public float PersonalCorruption { get; set; }
}

public class TimeData
{
    public int CurrentDay { get; set; }
    public int CurrentMinute { get; set; }
}

public class NPCData
{
    public string NpcId { get; set; } = "";
    public Locations CurrentLocationId { get; set; } = Locations.Home;
    public string CurrentScheduleEntryId { get; set; } = "";
    public int RelationshipValue { get; set; }
    public float Corruption { get; set; }
    public List<string> CompletedConversations { get; set; } = new();
    public List<string> StoryFlags { get; set; } = new();
}

public class EventProgressData
{
    public Dictionary<string, EventStateData> Events { get; set; } = new();
}

public class EventStateData
{
    public EventLifecycleState State { get; set; } = EventLifecycleState.Unavailable;

    public string SelectedOutcomeId { get; set; } = "";
}