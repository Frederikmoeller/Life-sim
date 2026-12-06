using System.Collections.Generic;

public sealed class NPCRuntimeState
{
    public string NpcId { get; set; } = "";
    public Locations CurrentLocationId { get; set; }
    public string CurrentScheduleEntryId { get; set; } = "";

    public int RelationshipValue { get; set; }
    public float Corruption { get; set; }

    public HashSet<string> CompletedConversations { get; set; } = new();
    public HashSet<string> StoryFlags { get; set; } = new();
}