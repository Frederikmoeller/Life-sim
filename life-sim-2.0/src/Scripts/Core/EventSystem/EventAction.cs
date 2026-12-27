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
    [Export]
    public EventActionType Type { get; set; } = EventActionType.PlayDialogue;

    // Used by PlayDialogue. Pick a .dtl file in the Inspector.
    [Export(PropertyHint.File, "*.dtl")]
    public string DialogueTimelinePath { get; set; } = "";

    // Used by StartMinigame.
    [Export]
    public string MinigameId { get; set; } = "";

    // Used by WaitForLocation.
    [Export]
    public string LocationId { get; set; } = "";

    // Used by SetStoryFlag and SetStoryFlagForChoice.
    [Export]
    public string StoryFlagId { get; set; } = "";

    [Export]
    public bool StoryFlagValue { get; set; } = true;

    // Used by SetStoryFlagForChoice.
    [Export]
    public string RequiredChoiceId { get; set; } = "";

    // If true, the event waits for this action to report completion.
    [Export]
    public bool WaitForCompletion { get; set; } = true;
}