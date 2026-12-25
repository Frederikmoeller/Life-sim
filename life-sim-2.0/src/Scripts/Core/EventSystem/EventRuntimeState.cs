public enum EventLifecycleState
{
    Unavailable,
    Available,
    Active,
    Completed
}

public sealed class EventRuntimeState
{
    public string EventId { get; }

    public EventLifecycleState State { get; internal set; }

    // -1 means the event has not started yet.
    public int CurrentStepIndex { get; internal set; } = -1;

    public EventRuntimeState(string eventId, EventLifecycleState initialState)
    {
        EventId = eventId;
        State = initialState;
    }
}