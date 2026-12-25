using Godot;
using System;

public partial class DialogicEventBridge : Node
{
    public static DialogicEventBridge Instance { get; private set; }
    
    public event Action<string> TimelineFinished;
    public event Action<string, int, string> ChoiceSelected;
    public event Action<string, string> ChoiceIdSelected;

    private Node _dialogic;
    private GodotObject _choices;

    private string _activeEventId = "";
    private string _activeTimelineId = "";

    private const string ChoiceSignalPrefix = "event_choice:";

    public override void _Ready()
    {
        Instance = this;

        _dialogic = GetNodeOrNull<Node>("/root/Dialogic");
        if (_dialogic == null)
        {
            GD.PushError("Dialogic autoload was not found.");
            return;
        }

        // Dialogic's main autoload signal fires when a timeline ends.
        _dialogic.Connect("timeline_ended", Callable.From(OnTimelineEnded));
        _dialogic.Connect("signal_event", Callable.From<Variant>(OnDialogicSignalEvent));

        // Dialogic's Choices subsystem emits choice_selected(info).
        Variant choicesVariant = _dialogic.Get("Choices");
        if (choicesVariant.VariantType == Variant.Type.Object)
        {
            _choices = choicesVariant.AsGodotObject();

            _choices.Connect("choice_selected", Callable.From<Godot.Collections.Dictionary>(OnChoiceSelected));
        }
        else
        {
            GD.PushWarning("Dialogic Choices subsystem was not available. Dialogue completion will still be reported.");
        }
    }

    public bool PlayTimeline(string eventId, string timelineId)
    {
        if (_dialogic == null)
            return false;
        
        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(timelineId))
        {
            GD.PushError("Event ID and Dialogic timeline ID are required");
            return false;
        }

        if (!string.IsNullOrEmpty(_activeTimelineId))
        {
            GD.PushWarning($"Cannot start timeline '{timelineId}'; '{_activeTimelineId}' is already active");
            return false;
        }

        _activeEventId = eventId;
        _activeTimelineId = timelineId;

        // Dialogic.start() accepts a timeline resource or path/ID.
        _dialogic.Call("start", timelineId);
        return true;
    }

    private void OnChoiceSelected(Godot.Collections.Dictionary info)
    {
        if (string.IsNullOrEmpty(_activeEventId))
            return;
        
        int choiceIndex = -1;
        string choiceText = "";

        if (info.ContainsKey("button_index"))
            choiceIndex = info["button_index"].AsInt32();

        if (info.ContainsKey("text"))
            choiceText = info["text"].AsString();
        
        ChoiceSelected?.Invoke(_activeEventId, choiceIndex, choiceText);
    }

    private void OnDialogicSignalEvent(Variant argument)
    {
        if (string.IsNullOrEmpty(_activeEventId))
            return;
        
        string signalId = argument.AsString();

        if (!signalId.StartsWith(ChoiceSignalPrefix))
            return;
        
        string choiceId = signalId.Substring(ChoiceSignalPrefix.Length);

        if (string.IsNullOrWhiteSpace(choiceId))
            return;
        
        ChoiceIdSelected?.Invoke(_activeEventId, choiceId);
    }

    private void OnTimelineEnded()
    {
        if (string.IsNullOrEmpty(_activeEventId))
            return;
        
        string eventId = _activeEventId;

        _activeEventId = "";
        _activeTimelineId = "";

        TimelineFinished?.Invoke(eventId);
    }


    public override void _ExitTree()
    {
        if (_choices != null && IsInstanceValid(_choices) && _choices.IsConnected("choice_selected", Callable.From<Godot.Collections.Dictionary>(OnChoiceSelected)))
        {
            _choices.Disconnect("choice_selected", Callable.From<Godot.Collections.Dictionary>(OnChoiceSelected));
        }

        if (_dialogic != null && IsInstanceValid(_dialogic))
        {
            Callable timelineCallback = Callable.From(OnTimelineEnded);

            if (_dialogic.IsConnected("timeline_ended", timelineCallback))
            _dialogic.Disconnect("timeline_ended", timelineCallback);
        }

        Callable signalEventCallback = Callable.From<Variant>(OnDialogicSignalEvent);

        if (_dialogic.IsConnected("signal_event", signalEventCallback))
            _dialogic.Disconnect("signal_event", signalEventCallback);

        if (Instance == this)
            Instance = null;
    }
}