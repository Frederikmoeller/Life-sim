using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EventSequenceRunner : Node
{
    public static EventSequenceRunner Instance { get; private set; }

    [Signal] public delegate void minigameRequestedEventHandler(string eventId, int stepIndex, int actionIndex, string minigameId);

    [Signal] public delegate void LocationWaitRequestedEventHandler(string eventId, int stepIndex, string actionIndex, string locationId);

    private EventManager _eventManager;
    private DialogicEventBridge _dialogicBridge;

    private string _activeEventId = "";
    private int _activeStepIndex = -1;
    private EventStep _activeStep;
    private readonly HashSet<int> _pendingBlockingActions = new();
    private readonly Dictionary<int, string> _pendingLocationActions = new();

    private int _dialogueActionIndex = -1;
    private bool _startingStep;

    public override void _Ready()
    {
        Instance = this;
        CallDeferred(nameof(ConnectManagers));
    }

    private void ConnectManagers()
    {
        _eventManager = EventManager.Instance;

        if (_eventManager == null)
        {
            GD.PushError("EventSequenceRunner could not find EventManager.");
            return;
        }

        _eventManager.EventStepStarted += OnEventStepStarted;

        _dialogicBridge = DialogicEventBridge.Instance;

        if (_dialogicBridge == null)
        {
            GD.PushError("EventSequenceRunner could not find DialogicEventBridge.");
            return;
        }

        _dialogicBridge.TimelineFinished += OnTimelineFinished;
        _dialogicBridge.ChoiceIdSelected += OnChoiceIdSelected;
    }

    private void OnEventStepStarted(string eventId, int stepIndex, EventStep step)
    {
        if (_activeEventId != "")
        {
            GD.PushError($"Cannot run event '{eventId}' while event '{_activeEventId}' is already being executed.");
            return;
        }

        if (step == null)
        {
            GD.PushError($"Event '{eventId}' started with a null step.");
            return;
        }

        _activeEventId = eventId;
        _activeStepIndex = stepIndex;
        _activeStep = step;

        _pendingBlockingActions.Clear();
        _pendingLocationActions.Clear();
        _dialogueActionIndex = -1;

        for (int actionIndex = 0; actionIndex < step.Actions.Count; actionIndex++)
        {
            EventAction action = step.Actions[actionIndex];


            if (action == null)
                continue;

            // Choice flag actions are listeners for a choice, not work that
            // blocks the step. The dialogue action itself usually blocks it.
            bool blocksStep = action.WaitForCompletion && action.Type != EventActionType.SetStoryFlagForChoice;

            if (blocksStep)
                _pendingBlockingActions.Add(actionIndex);
        }

        _startingStep = true;

        for (int actionIndex = 0; actionIndex < step.Actions.Count; actionIndex++)
        {
            EventAction action = step.Actions[actionIndex];

            if (action == null)
            {
                _pendingBlockingActions.Remove(actionIndex);
                continue;
            }

            StartAction(actionIndex, action);
        }

        _startingStep = false;
        TryFinishStep();
    }

    private void StartAction(int actionIndex, EventAction action)
    {
        switch (action.Type)
        {
            case EventActionType.PlayDialogue:
                StartDialogue(actionIndex, action);
                break;
            
            case EventActionType.StartMinigame:
                if (string.IsNullOrWhiteSpace(action.MinigameId))
                {
                    GD.PushError($"Event '{_activeEventId}' step {_activeStepIndex}, action {actionIndex}: MinigameId is empty.");
                    CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                    return;
                }
                EmitSignal(SignalName.minigameRequested, _activeEventId, _activeStepIndex, actionIndex, action.MinigameId);
                if (!action.WaitForCompletion)
                    CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                break;

            case EventActionType.WaitForLocation:
                if (string.IsNullOrWhiteSpace(action.LocationId))
                {
                    GD.PushError(
                        $"Event '{_activeEventId}' step {_activeStepIndex}, "
                        + $"action {actionIndex}: LocationId is empty."
                    );
                    CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                    return;
                }

                _pendingLocationActions[actionIndex] = action.LocationId;
                
                EmitSignal(SignalName.LocationWaitRequested, _activeEventId, _activeStepIndex, actionIndex, action.LocationId);
                
                if (!action.WaitForCompletion)
                    CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                break;
            
            case EventActionType.SetStoryFlag:
                SetStoryFlag(action);
                
                if (action.WaitForCompletion)
                    CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                break;
            
            case EventActionType.SetStoryFlagForChoice:
                // The flag is applied when the matching stable choice ID
                // arrives from DialogicEventBridge.
                break;
            
            default:
                GD.PushError($"Unsupported event action type '{action.Type}'.");
                CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
                break;
        }
    }

    private void StartDialogue(int actionIndex, EventAction action)
    {
        if (string.IsNullOrWhiteSpace(action.DialogueTimelinePath))
        {
            GD.PushError($"Event '{_activeEventId}' step {_activeStepIndex}, action {actionIndex}: DialogueTimelinePath is empty.");
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
            return;
        }

        if (_dialogicBridge == null)
        {
            GD.PushError("Cannot start dialogue: DialogicEventBridge is unavailable.");
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
            return;
        }

        if (_dialogueActionIndex != -1)
        {
            GD.PushError("A step tried to start multiple Dialogic timelines. Dialogic supports one active timeline at a time; put the timelines in separate steps.");
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
            return;
        }

        _dialogueActionIndex = actionIndex;

        bool started = _dialogicBridge.PlayTimeline(_activeEventId, action.DialogueTimelinePath);

        if (!started)
        {
            _dialogueActionIndex = -1;
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
            return;
        }

        if (!action.WaitForCompletion)
        {
            _dialogueActionIndex = -1;
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
        }
    }
    
    private void SetStoryFlag(EventAction action)
    {
        if (string.IsNullOrWhiteSpace(action.StoryFlagId))
        {
            GD.PushError("A story-flag action has an empty StoryFlagId.");
            return;
        }

        if (WorldStateManager.Instance == null)
        {
            GD.PushError($"Cannot set story flag: WorldStateManager is unavailable.");
            return;
        }

        WorldStateManager.Instance.SetFlag(action.StoryFlagId, action.StoryFlagValue);
    }

    private void OnChoiceIdSelected(string eventId, string choiceId)
    {
        if (eventId != _activeEventId || _activeStep == null)
            return;
        
        foreach (EventAction action in _activeStep.Actions)
        {
            if (action == null || action.Type != EventActionType.SetStoryFlagForChoice || action.RequiredChoiceId != choiceId)
                continue;
            
            SetStoryFlag(action);
        }
    }

    private void OnTimelineFinished(string eventId)
    {
        if (eventId != _activeEventId || _dialogueActionIndex < 0)
            return;
        
        int actionIndex = _dialogueActionIndex;
        _dialogueActionIndex = -1;

        CompleteAction(eventId, _activeStepIndex, actionIndex);
    }

    /// <summary>
    /// Call this when a requested minigame has finished.
    /// </summary>
    public void CompleteAction(string eventId, int stepIndex, int actionIndex)
    {
        if (eventId != _activeEventId || stepIndex != _activeStepIndex)
            return;
        
        _pendingLocationActions.Remove(actionIndex);
        _pendingBlockingActions.Remove(actionIndex);

        if (!_startingStep)
            TryFinishStep();
    }

    /// <summary>
    /// Call this when the player enters a location requested by a WaitForLocation action.
    /// </summary>
    public void NotifyLocationReached(string locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
            return;
        
        List<int> completedActionIndexes = new();

        foreach (KeyValuePair<int, string> pair in _pendingLocationActions)
        {
            if (pair.Value == locationId)
                completedActionIndexes.Add(pair.Key);
        }

        foreach (int actionIndex in completedActionIndexes)
            CompleteAction(_activeEventId, _activeStepIndex, actionIndex);
    }

    private void TryFinishStep()
    {
        if (_startingStep || _activeEventId == "")
            return;
        
        if (_pendingBlockingActions.Count > 0)
            return;
        
        string completedEventId = _activeEventId;
        
        _activeEventId = "";
        _activeStepIndex = -1;
        _activeStep = null;

        _pendingLocationActions.Clear();
        _pendingBlockingActions.Clear();
        _dialogueActionIndex = -1;

        _eventManager.AdvanceEvent(completedEventId);
    }

    public override void _ExitTree()
    {
        if (_eventManager != null)
            _eventManager.EventStepStarted -= OnEventStepStarted;
        
        if (_dialogicBridge != null)
        {
            _dialogicBridge.TimelineFinished -= OnTimelineFinished;
            _dialogicBridge.ChoiceIdSelected -= OnChoiceIdSelected;
        }

        if (Instance == this)
            Instance = null;
    }
}