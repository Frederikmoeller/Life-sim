using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class EventSequenceRunner : Node
{
    [Signal] public delegate void minigameRequestedEventHandler(string eventId, string ActionId, string minigameId);

    [Signal] public delegate void LocationWaitRequestedEventHandler(string eventId, string actionId, string locationId);

    private EventManager _eventManager;
    private DialogicEventBridge _dialogicBridge;

    private string _activeEventId = "";
    private int _activeStepIndex = -1;
    private EventStep _activeStep;

    private readonly List<int> _groupIndices = new();
    private readonly HashSet<string> _pendingBlockingActions = new();
    private readonly Dictionary<string, EventAction> _pendingLocationActions = new();

    private int _currentGroupPosition;
    private string _dialogueActionId = "";
    private bool _launchingGroup;

    public override void _Ready()
    {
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
            GD.PushError(
                $"Cannot run event '{eventId}' while event '{_activeEventId}' is already being executed.");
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
        _dialogueActionId = "";

        _groupIndices.Clear();

        foreach (EventAction action in step.Actions)
        {
            if (action == null)
                continue;
            
            if (!_groupIndices.Contains(action.GroupIndex))
                _groupIndices.Add(action.GroupIndex);
        }

        _groupIndices.Sort();
        _currentGroupPosition = 0;

        if (_groupIndices.Count == 0)
        {
            FinishStep();
            return;
        }

        StartCurrentGroup();
    }

    private void StartCurrentGroup()
    {
        if (_activeEventId == "" || _activeStep == null)
            return;
        
        if (_currentGroupPosition >= _groupIndices.Count)
        {
            FinishStep();
            return;
        }

        int groupIndex = _groupIndices[_currentGroupPosition];

        _launchingGroup = true;

        foreach (EventAction action in _activeStep.Actions)
        {
            if (action == null || action.GroupIndex != groupIndex)
                continue;
            
            if (string.IsNullOrWhiteSpace(action.ActionId))
            {
                GD.PushError($"Event '{_activeEventId}', step '{_activeStep.StepId}' has an action with an empty ActionId.");
                continue;
            }

            if (action.BlocksNextGroup)
                _pendingBlockingActions.Add(action.ActionId);
            
            StartAction(action);
        }

        _launchingGroup = false;
        TryFinishCurrentGroup();
    }

    private void StartAction(EventAction action)
    {
        switch (action.Type)
        {
            case EventActionType.PlayDialogue:
                StartDialogue(action);
                break;
            
            case EventActionType.StartMinigame:
                EmitSignal(SignalName.minigameRequested, _activeEventId, action.ActionId, action.TargetId);
                break;
            
            case EventActionType.SetStoryFlag:
                SetStoryFlag(action);
                CompleteAction(action.ActionId);
                break;
            
            case EventActionType.SetStoryFlagForChoice:
                // The flag is applied when the matching stable choice ID
                // arrives from DialogicEventBridge.
                break;
            
            default:
                GD.PushError($"Unsupported event action type '{action.Type}'.");
                CompleteAction(action.ActionId);
                break;
        }
    }

    private void StartDialogue(EventAction action)
    {
        if (_dialogicBridge == null)
        {
            GD.PushError("Cannot start event dialogue: DialogicEventBridge is Unavailable.");
            CompleteAction(action.ActionId);
            return;
        }

        if (_dialogueActionId != "")
        {
            GD.PushError("An event step attempoted to start multiple Dialogic timelines at the same time. Dialogic only supports one active timeline.");
            CompleteAction(action.ActionId);
            return;
        }

        _dialogueActionId = action.ActionId;
        
        bool started = _dialogicBridge.PlayTimeline(_activeEventId, action.TargetId);

        if (!started)
        {
            _dialogueActionId = "";
            CompleteAction(action.ActionId);
        }
    }
    
    private void SetStoryFlag(EventAction action)
    {
        if (WorldStateManager.Instance == null)
        {
            GD.PushError(
                $"Cannot set story flag '{action.TargetId}': WorldStateManager is unavailable.");
            return;
        }

        WorldStateManager.Instance.SetFlag(action.TargetId, action.FlagValue);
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
        if (eventId != _activeEventId || _dialogueActionId == "")
            return;
        
        string completedActionId = _dialogueActionId;
        _dialogueActionId = "";

        CompleteAction(completedActionId);
    }

    /// <summary>
    /// Call this when a requested minigame has finished.
    /// </summary>
    public void CompleteAction(string eventId, string actionId)
    {
        if (eventId != _activeEventId)
            return;
        
        CompleteAction(actionId);
    }

    private void CompleteAction(string actionId)
    {
        _pendingLocationActions.Remove(actionId);
        _pendingBlockingActions.Remove(actionId);

        if (!_launchingGroup)
            TryFinishCurrentGroup();
    }

    /// <summary>
    /// Call this when the player enters a location requested by a WaitForLocation action.
    /// </summary>
    public void NotifyLocationReached(string locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
            return;
        
        List<string> completedActions = new();

        foreach (KeyValuePair<string, EventAction> pair in _pendingLocationActions)
        {
            if (pair.Value.TargetId == locationId)
                completedActions.Add(pair.Key);
        }

        foreach (string actionId in completedActions)
            CompleteAction(actionId);
    }

    private void TryFinishCurrentGroup()
    {
        if (_launchingGroup || _activeEventId == "")
            return;
        
        if (_pendingBlockingActions.Count > 0)
            return;
        
        _currentGroupPosition++;
        StartCurrentGroup();
    }

    private void FinishStep()
    {
        string completedEventId = _activeEventId;

        _activeEventId = "";
        _activeStepIndex = -1;
        _activeStep = null;

        _pendingBlockingActions.Clear();
        _pendingLocationActions.Clear();
        _groupIndices.Clear();
        _dialogueActionId = "";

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
    }
}