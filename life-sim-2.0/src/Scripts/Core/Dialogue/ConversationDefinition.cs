using Godot;

public enum ConversationCategory
{
    Ordinary,
    Story,
    Event,
}

public enum ConversationTimeMode
{
    NoTimeCost,
    AdvanceMinutes,
    SetTime
}

[GlobalClass]
public partial class ConversationDefinition : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    [Export] public ConversationCategory Category { get; set; } = ConversationCategory.Ordinary;

    // Dialogic timeline resource path.
    [Export(PropertyHint.File, "*.dtl")]
    public string TimelinePath { get; set; } = "";

    [Export] public bool Repeatable { get; set; } = true;

    [Export] public ConversationTimeMode TimeMode { get; set; } = ConversationTimeMode.NoTimeCost;
    
    [Export] public int TimeCostMinutes { get; set; } = 0;

    // Used when TimeMode == SetTime.
    [Export] public int ResultingMinuteOfDay { get; set; } = 0;
}