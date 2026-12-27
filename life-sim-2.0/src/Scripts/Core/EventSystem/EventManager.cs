using Godot;
using System.Collections.Generic;

public partial class EventManager : Node
{
    public static EventManager Instance { get; private set; }

    [Export]
    public Godot.Collections.Array<EventDefinition> Definitions { get; set; } = new();

    [Export] public Node EventSequenceRunner { get; set; }

    [Signal]
    public delegate void EventAvailableEventHandler(string eventId);

    [Signal]
    public delegate void EventStartedEventHandler(string eventId);

    [Signal]
    public delegate void EventStepStartedEventHandler(string eventId, int stepIndex, EventStep step);

    [Signal]
    public delegate void EventCompletedEventHandler(string eventId);

    private readonly Dictionary<string, EventDefinition> _definitions = new();
    private readonly Dictionary<string, EventRuntimeState> _states = new();

    public override void _Ready()
    {
        Instance = this;
        LoadDefinitions();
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

            if (string.IsNullOrWhiteSpace(definition.EventId))
            {
                GD.PushWarning("EventManager found an event with an empty ID.");
                continue;
            }

            if (_definitions.ContainsKey(definition.EventId))
            {
                GD.PushWarning($"Duplicate event ID '{definition.EventId}' was ignored.");
                continue;
            }

            _definitions.Add(definition.EventId, definition);

            EventLifecycleState initialState = definition.AvailableAtStart ? EventLifecycleState.Available : EventLifecycleState.Unavailable;

            _states.Add(definition.EventId, new EventRuntimeState(definition.EventId, initialState));
        }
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

    public bool StartEvent(string eventId)
    {
        if (!_definitions.TryGetValue(eventId, out EventDefinition definition))
            return false;

        if (!_states.TryGetValue(eventId, out EventRuntimeState state))
            return false;

        bool canStart = state.State == EventLifecycleState.Available || (definition.Repeatable && state.State == EventLifecycleState.Completed);

        if (!canStart)
            return false;

        state.State = EventLifecycleState.Active;
        state.CurrentStepIndex = 0;

        EmitSignal(SignalName.EventStarted, eventId);
        StartCurrentStep(definition, state);

        return true;
    }

    public bool StartEvent(EventDefinition definition)
    {
        if (definition == null)
        {
            GD.PushError("Cannot start a null event definition.");
            return false;
        }

        if (string.IsNullOrWhiteSpace(definition.EventId))
        {
            GD.PushError("Cannot start an event with an empty EventId.");
            return false;
        }

        if (!_definitions.ContainsKey(definition.EventId))
        {
            _definitions.Add(definition.EventId, definition);

            // An explicit call to StartEvent is itself the activation request.
            _states.Add(definition.EventId, new EventRuntimeState(definition.EventId, EventLifecycleState.Available));

            EmitSignal(SignalName.EventAvailable, definition.EventId);
        }
        else if (_states.TryGetValue(definition.EventId, out EventRuntimeState state) && state.State == EventLifecycleState.Unavailable)
        {
            // For this initial implementation, an explicit trigger is allowed
            // to make the event available. Add condition checks before this
            // transition when you implement event availability rules.
            state.State = EventLifecycleState.Available;
            EmitSignal(SignalName.EventAvailable, definition.EventId);
        }

        return StartEvent(definition.EventId);
    }

    /// <summary>
    /// Advances the active event after the current step has finished.
    /// The listener responsible for a step should call this when it is done.
    /// </summary>
    public bool AdvanceEvent(string eventId)
    {
        if (!_definitions.TryGetValue(eventId, out EventDefinition definition))
            return false;

        if (!_states.TryGetValue(eventId, out EventRuntimeState state))
            return false;

        if (state.State != EventLifecycleState.Active)
            return false;

        state.CurrentStepIndex++;

        if (state.CurrentStepIndex >= definition.Steps.Count)
        {
            CompleteEvent(eventId, state);
            return true;
        }

        StartCurrentStep(definition, state);
        return true;
    }

    private void StartCurrentStep(EventDefinition definition, EventRuntimeState state)
    {
        if (state.CurrentStepIndex < 0 || state.CurrentStepIndex >= definition.Steps.Count)
        {
            CompleteEvent(definition.EventId, state);
            return;
        }

        EventStep step = definition.Steps[state.CurrentStepIndex];

        if (step == null)
        {
            GD.PushWarning($"Event '{definition.EventId}' has a null step at index {state.CurrentStepIndex}. Skipping it.");

            AdvanceEvent(definition.EventId);
            return;
        }

        EmitSignal(SignalName.EventStepStarted, definition.EventId, state.CurrentStepIndex, step);
    }

    private void CompleteEvent(string eventId, EventRuntimeState state)
    {
        state.State = EventLifecycleState.Completed;
        state.CurrentStepIndex = -1;

        EmitSignal(SignalName.EventCompleted, eventId);
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}