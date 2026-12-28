public enum EventLifecycleState
{
    Unavailable,
    Available,
    Active,
    Completed
}

public enum EventActivationMethod
{
    Interaction,
    Location,
    Forced
}

public sealed class EventRuntimeState
{
    public string EventId { get; }

    public EventLifecycleState State { get; internal set; }

    public EventRuntimeState(string eventId, EventLifecycleState initialState)
    {
        EventId = eventId;
        State = initialState;
    }
}