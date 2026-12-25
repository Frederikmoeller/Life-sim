using Godot;

public enum EventActionType
{
    PlayDialogue,
    StartMinigame,
    WaitForLocation,
    SetStoryFlag,
    SetStoryFlagForChoice
}

[GlobalClass]
public partial class EventAction : Resource
{
    [Export] public string ActionId { get; set; } = "";

    [Export] public EventActionType Type { get; set; } = EventActionType.PlayDialogue;

    // Actions with the same group index are started together.
    [Export] public int GroupIndex { get; set; } = 0;

    // A blocking action must report completion before the next group starts.
    [Export] public bool BlocksNextGroup { get; set; } = true;

    // Timeline ID, minigame ID, location ID, or story-flag key depending on type
    [Export] public string TargetId { get; set; } = "";

    // Used as the story-flag value for SetStoryFlag.
    [Export] public bool FlagValue { get; set; } = true;

    [Export] public string RequiredChoiceId { get; set; } = "";
}