using Godot;
using System;
using System.Collections.Generic;

public partial class EventManager : Node
{
    public static EventManager Instance { get; private set; }

    [Export]
    public Godot.Collections.Array<EventDefinition> Definitions { get; set; } = new();

    [Signal]
    public delegate void EventAvailableEventHandler(string eventId);

    [Signal]
    public delegate void EventStartedEventHandler(string eventId);

    [Signal]
    public delegate void EventCompletedEventHandler(string eventId, string outcomeId);

    private readonly Dictionary<string, EventDefinition> _definitions = new();
    private readonly Dictionary<string, EventRuntimeState> _states = new();

    private string _activeEventId = "";

    

    public override void _Ready()
    {
        Instance = this;
        LoadDefinitions();
        CallDeferred(nameof(ConnectAvailabilitySignals));
    }

    public EventProgressData GetSaveData()
    {
        EventProgressData data = new();

        foreach (KeyValuePair<string, EventRuntimeState> pair in _states)
        {
            data.Events[pair.Key] = new EventStateData
            {
                State = pair.Value.State
            };
        }

        return data;
    }

    public void Load(EventProgressData data)
    {
        if (data?.Events == null)
            return;
        
        foreach (KeyValuePair<string, EventStateData> pair in data.Events)
        {
            if (!_states.TryGetValue(pair.Key, out EventRuntimeState state))
            {
                GD.PushWarning($"Save contains unknown event: {pair.Key}");
                continue;
            }

            EventStateData saved = pair.Value;
            if (saved == null)
                continue;
            
            state.State = saved.State == EventLifecycleState.Active ? EventLifecycleState.Available : saved.State;
        }
        RefreshEventAvailability();
    }
    private void LoadDefinitions()
    {
        _definitions.Clear();
        _states.Clear();

        foreach (EventDefinition definition in Definitions)
        {
            if (definition == null)
            {
                GD.PushWarning("EventManager contains a null event definition.");
                continue;
            }

            List<string> errors = EventDefinitionValidator.Validate(definition);

            if (errors.Count > 0)
            {
                foreach (string error in errors)
                    GD.PushError(error);

                continue;
            }

            if (_definitions.ContainsKey(definition.EventId))
            {
                GD.PushWarning($"Duplicate event ID '{definition.EventId}' was ignored.");
                continue;
            }

            RegisterDefinition(definition);
        }
    }

    private bool RegisterDefinition(EventDefinition definition)
    {
        if (definition == null || string.IsNullOrWhiteSpace(definition.EventId))
            return false;
        
        if (_definitions.ContainsKey(definition.EventId))
            return true;
        
        _definitions.Add(definition.EventId, definition);

        EventLifecycleState initialState = definition.AvailableAtStart ? EventLifecycleState.Available : EventLifecycleState.Unavailable;

        _states.Add(definition.EventId, new EventRuntimeState(definition.EventId, initialState));

        return true;
    }

    public EventRuntimeState GetState(string eventId)
    {
        return _states.TryGetValue(eventId, out EventRuntimeState state) ? state : null;
    }

    public bool MakeAvailable(string eventId)
    {
        if (!_states.TryGetValue(eventId, out EventRuntimeState state))
            return false;

        if (state.State != EventLifecycleState.Unavailable)
            return false;

        state.State = EventLifecycleState.Available;
        EmitSignal(SignalName.EventAvailable, eventId);
        return true;
    }

    /// <summary>
    /// Starts a registered event by ID. Useful for Dialogic or other game code.
    /// </summary>
    public bool StartEvent(string eventId)
    {
        RefreshEventAvailability();
        if (string.IsNullOrWhiteSpace(eventId))
            return false;

        if (_activeEventId != "")
        {
            GD.PushWarning($"Cannot start '{eventId}'; event '{_activeEventId}' is active.");
            return false;
        }

        if (!_definitions.TryGetValue(eventId, out EventDefinition definition) || !_states.TryGetValue(eventId, out EventRuntimeState state))
        {
            GD.PushWarning($"Unknown event '{eventId}'.");
            return false;
        }

        bool canStart = state.State == EventLifecycleState.Available || (definition.Repeatable && state.State == EventLifecycleState.Completed);

        if (!canStart)
            return false;

        if (string.IsNullOrWhiteSpace(definition.DialogicTimelinePath))
        {
            GD.PushError($"Event '{eventId}' has no Dialogic timeline path.");
            return false;
        }

        if (DialogicEventBridge.Instance == null)
        {
            GD.PushError("DialogicEventBridge is unavailable.");
            return false;
        }

        state.State = EventLifecycleState.Active;
        _activeEventId = eventId;

        EmitSignal(SignalName.EventStarted, eventId);

        bool started = DialogicEventBridge.Instance.PlayTimeline(eventId, definition.DialogicTimelinePath);

        if (started)
            return true;

        // Roll back if Dialogic failed to start.
        _activeEventId = "";
        state.State = EventLifecycleState.Available;
        return false;
    }

    /// <summary>
    /// Starts a dragged EventDefinition resource.
    /// An explicit call with a resource makes an unavailable event available
    /// and starts it. Condition evaluation will be added separately.
    /// </summary>
    public bool StartEvent(EventDefinition definition)
    {
        RefreshEventAvailability();
        if (definition == null)
        {
            GD.PushError("Cannot start a null event definition.");
            return false;
        }

        List<string> errors = EventDefinitionValidator.Validate(definition);
        if (errors.Count > 0)
        {
            foreach (string error in errors)
                GD.PushError(error);

            return false;
        }

        if (!_definitions.ContainsKey(definition.EventId))
        {
            RegisterDefinition(definition);
        }
        else if (_definitions[definition.EventId] != definition)
        {
            GD.PushWarning($"An event with ID '{definition.EventId}' is already registered. Using the registered definition.");
        }

        if (_states.TryGetValue(definition.EventId, out EventRuntimeState state) && state.State == EventLifecycleState.Unavailable)
        {
            state.State = EventLifecycleState.Available;
            EmitSignal(SignalName.EventAvailable, definition.EventId);
        }

        return StartEvent(definition.EventId);
    }

    public void RefreshEventAvailability()
    {
        foreach (KeyValuePair<string, EventDefinition> pair in _definitions)
        {
            if (!_states.TryGetValue(pair.Key, out EventRuntimeState state))
                continue;
            
            if (state.State != EventLifecycleState.Unavailable)
                continue;
            
            EventDefinition definition = pair.Value;

            if (definition.Conditions == null || definition.Conditions.Count == 0)
            {
                if (definition.AvailableAtStart)
                    MakeAvailable(definition.EventId);
                
                continue;
            }

            if (AreConditionsMet(definition))
                MakeAvailable(definition.EventId);
        }
    }

    private bool AreConditionsMet(EventDefinition definition)
    {
        if (definition.Conditions == null)
            return true;
        
        // All conditions must pass.
        foreach (EventCondition condition in definition.Conditions)
        {
            if (condition == null || !IsConditionMet(condition))
                return false;
        }

        return true;
    }

    private bool IsConditionMet(EventCondition condition)
    {
        switch (condition.Type)
        {
            case EventConditionType.DayAtLeast:
                return TimeManager.Instance != null
                    && TimeManager.Instance.CurrentDay >= condition.NumberValue;

            case EventConditionType.DayAtMost:
                return TimeManager.Instance != null
                    && TimeManager.Instance.CurrentDay <= condition.NumberValue;

            case EventConditionType.DaySectionIs:
                return TimeManager.Instance != null
                    && TimeManager.Instance.CurrentPeriod == condition.DaySectionValue;

            case EventConditionType.LocationIs:
                return WorldManager.Instance?.CurrentScene != null
                    && WorldManager.Instance.CurrentScene.LocationId == condition.LocationValue;

            case EventConditionType.LibidoAtLeast:
                return StatManager.Instance != null
                    && StatManager.Instance.Libido >= condition.NumberValue;

            case EventConditionType.LibidoAtMost:
                return StatManager.Instance != null
                    && StatManager.Instance.Libido <= condition.NumberValue;

            case EventConditionType.PersonalCorruptionAtLeast:
                return StatManager.Instance != null
                    && StatManager.Instance.PersonalCorruption >= condition.NumberValue;

            case EventConditionType.PersonalCorruptionAtMost:
                return StatManager.Instance != null
                    && StatManager.Instance.PersonalCorruption <= condition.NumberValue;

            case EventConditionType.StoryFlagIs:
                return WorldStateManager.Instance != null
                    && WorldStateManager.Instance.GetFlag(condition.Id) == condition.BoolValue;

            case EventConditionType.EventCompleted:
                return _states.TryGetValue(condition.Id, out EventRuntimeState otherState)
                    && otherState.State == EventLifecycleState.Completed;

            default:
                GD.PushWarning($"Unsupported event condition type '{condition.Type}'.");
                return false;
        }
    }

    private void OnAvailabilityInputChanged()
    {
        RefreshEventAvailability();
    }

    private void OnTimeAdvanced(
        int previousDay,
        int previousMinute,
        int newDay,
        int newMinute)
    {
        RefreshEventAvailability();
    }

    private void ConnectAvailabilitySignals()
    {
        if (TimeManager.Instance != null)
            TimeManager.Instance.TimeAdvanced += OnTimeAdvanced;

        if (StatManager.Instance != null)
            StatManager.Instance.StatChanged += OnStatChanged;

        if (WorldStateManager.Instance != null)
            WorldStateManager.Instance.FlagChanged += OnStoryFlagChanged;

        RefreshEventAvailability();
    }

    private void OnStatChanged(
        string statId,
        float previousValue,
        float newValue,
        float delta,
        string sourceId)
    {
        RefreshEventAvailability();
    }

    private void OnStoryFlagChanged(string flagId, bool value)
    {
        RefreshEventAvailability();
    }

    /// <summary>
    /// Advances the active event after the current step has finished.
    /// The listener responsible for a step should call this when it is done.
    /// </summary>
    public bool CompleteEvent(string eventId, string outcomeId)
    {
        if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(outcomeId))
        {
            GD.PushWarning("CompleteEvent requires event and outcome IDs.");
            return false;
        }

        if (_activeEventId != eventId)
        {
            GD.PushWarning($"Cannot complete '{eventId}': it is not the active event.");
            return false;
        }

        if (!_definitions.TryGetValue(eventId, out EventDefinition definition) || !_states.TryGetValue(eventId, out EventRuntimeState state))
            return false;
        
        EventOutcome selectedOutcome = null;

        if (definition.Outcomes != null)
        {
            foreach (EventOutcome outcome in definition.Outcomes)
            {
                if (outcome != null && string.Equals(outcome.OutcomeId?.Trim(), outcomeId.Trim(), StringComparison.Ordinal))
                {
                    selectedOutcome = outcome;
                    break;
                }
            }
        }

        if (selectedOutcome == null)
        {
            GD.PushWarning($"Outcome '{outcomeId}' is not defined for event '{eventId}'.");
            return false;
        }

        if (!CanApplyOutcome(selectedOutcome))
        {
            GD.PushWarning($"Cannot apply outcome '{selectedOutcome.OutcomeId}' for event '{eventId}'.");
            return false;
        }

        foreach(EventConsequence consequence in selectedOutcome.Consequences)
        {
            if (!ApplyConsequence(eventId, consequence))
            {
                GD.PushError($"Failed applying a consequence for event '{eventId}', outcome '{selectedOutcome.OutcomeId}'.");
                return false;
            }
        }

        state.State = EventLifecycleState.Completed;
        _activeEventId = "";

        RefreshEventAvailability();

        EmitSignal(SignalName.EventCompleted, eventId, outcomeId);

        return true;
    }

    private bool CanApplyOutcome(EventOutcome outcome)
    {
        if (outcome?.Consequences == null)
            return false;

        int simulatedMoney = InventoryManager.Instance?.Money ?? 0;

        foreach (EventConsequence consequence in outcome.Consequences)
        {
            if (consequence == null || float.IsNaN(consequence.Amount) || float.IsInfinity(consequence.Amount))
            {
                return false;
            }

            switch (consequence.Type)
            {
                case EventConsequenceType.ChangeLibido:
                case EventConsequenceType.ChangePersonalCorruption:
                    if (StatManager.Instance == null)
                        return false;
                    break;

                case EventConsequenceType.ChangeNpcCorruption:
                case EventConsequenceType.ChangeRelationship:
                    if (NPCManager.Instance == null ||
                        string.IsNullOrWhiteSpace(consequence.TargetId) ||
                        NPCManager.Instance.GetState(consequence.TargetId) == null)
                    {
                        return false;
                    }
                    break;

                case EventConsequenceType.ChangeWorldCorruption:
                    if (WorldStateManager.Instance == null)
                        return false;
                    break;

                case EventConsequenceType.SetStoryFlag:
                    if (WorldStateManager.Instance == null ||
                        string.IsNullOrWhiteSpace(consequence.TargetId))
                    {
                        return false;
                    }
                    break;

                case EventConsequenceType.GiveMoney:
                case EventConsequenceType.TakeMoney:
                    if (!TryGetWholeAmount(consequence.Amount, out int moneyAmount) ||
                        moneyAmount <= 0 ||
                        InventoryManager.Instance == null)
                    {
                        return false;
                    }

                    if (consequence.Type == EventConsequenceType.GiveMoney)
                    {
                        simulatedMoney += moneyAmount;
                    }
                    else
                    {
                        simulatedMoney -= moneyAmount;

                        if (simulatedMoney < 0)
                            return false;
                    }
                    break;

                case EventConsequenceType.UnlockEvent:
                    if (string.IsNullOrWhiteSpace(consequence.TargetId) ||
                        GetState(consequence.TargetId) == null)
                    {
                        return false;
                    }
                    break;

                default:
                    GD.PushWarning($"Unsupported consequence type '{consequence.Type}'.");
                    return false;
            }
        }

        return true;
    }

    private bool ApplyConsequence(string sourceEventId, EventConsequence consequence)
    {
        switch (consequence.Type)
        {
            case EventConsequenceType.ChangeLibido:
                if (consequence.Amount > 0f)
                {
                    StatManager.Instance.ApplyStimulus(consequence.Amount, sourceEventId);
                }
                else if (consequence.Amount < 0f)
                {
                    StatManager.Instance.ApplySatisfaction(-consequence.Amount, sourceEventId);
                }
                return true;

            case EventConsequenceType.ChangePersonalCorruption:
                if (consequence.Amount > 0f)
                {
                    StatManager.Instance.ApplyCorruptionGain(consequence.Amount, sourceEventId);
                }
                else if (consequence.Amount < 0f)
                {
                    StatManager.Instance.ReduceCorruption(-consequence.Amount, sourceEventId);
                }
                return true;

            case EventConsequenceType.ChangeNpcCorruption:
                return NPCManager.Instance.ApplyCorruptionChange(consequence.TargetId, consequence.Amount);

            case EventConsequenceType.ChangeWorldCorruption:
                WorldStateManager world = WorldStateManager.Instance;
                const string worldCorruptionKey = "world_corruption";

                world.SetAmount(worldCorruptionKey, world.GetAmount(worldCorruptionKey) + consequence.Amount);

                return true;

            case EventConsequenceType.ChangeRelationship:
                if (!TryGetWholeAmount(consequence.Amount, out int relationshipAmount))
                    return false;

                return NPCManager.Instance.ApplyRelationshipChange(consequence.TargetId, relationshipAmount);

            case EventConsequenceType.SetStoryFlag:
                WorldStateManager.Instance.SetFlag(consequence.TargetId, consequence.BoolValue);

                return true;

            case EventConsequenceType.GiveMoney:
                if (!TryGetWholeAmount(consequence.Amount, out int amountToGive))
                    return false;

                InventoryManager.Instance.AddMoney(amountToGive);
                return true;

            case EventConsequenceType.TakeMoney:
                if (!TryGetWholeAmount(consequence.Amount, out int amountToTake))
                    return false;

                return InventoryManager.Instance.SpendMoney(amountToTake);

            case EventConsequenceType.UnlockEvent:
                EventRuntimeState targetState = GetState(consequence.TargetId);

                if (targetState == null)
                    return false;

                // Unlocking an already available/completed event is harmless.
                if (targetState.State != EventLifecycleState.Unavailable)
                    return true;

                return MakeAvailable(consequence.TargetId);

            default:
                GD.PushWarning($"Unsupported consequence type '{consequence.Type}'.");
                return false;
        }
    }

    private bool TryGetWholeAmount(float value, out int result)
    {
        result = 0;

        if (float.IsNaN(value) || float.IsInfinity(value) || value < int.MinValue || value > int.MaxValue)
        {
            return false;
        }

        float rounded = Mathf.Round(value);

        // Money and relationship values are whole numbers in the current systems.
        if (!Mathf.IsEqualApprox(value, rounded))
            return false;

        result = (int)rounded;
        return true;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}