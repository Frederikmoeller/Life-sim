using Godot;

public enum EventLocationTriggerMode
{
    StartEvent,
    NotifyLocationReached
}

public partial class EventLocationTrigger : Area2D
{
    [Export] public EventLocationTriggerMode Mode { get; set; } = EventLocationTriggerMode.NotifyLocationReached;
    [Export] public EventDefinition EventToStart { get; set; }
    [Export] public string LocationId { get; set; } = "";

    [Export] public bool OneShot { get; set; } = true;

    private bool _used;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (_used && body is not PlayerController)
            return;

        bool succeeded;

        switch (Mode)
        {
            case EventLocationTriggerMode.StartEvent:
                if (EventToStart == null)
                {
                    GD.PushWarning($"{Name}: StartEvent mode needs an EventToStart resource.");
                    return;
                }

                succeeded = EventManager.Instance?.StartEvent(EventToStart) ?? false;
                break;
            
            case EventLocationTriggerMode.NotifyLocationReached:
                if (string.IsNullOrWhiteSpace(LocationId))
                {
                    GD.PushWarning($"{Name}: NotifyLocationReached mode needs a LocationId.");
                    return;
                }

                EventSequenceRunner runner = EventSequenceRunner.Instance;
                if (runner == null)
                    return;
                
                runner.NotifyLocationReached(LocationId);
                succeeded = true;
                break;
            
            default:
                return;
        }

        if (succeeded && OneShot)
            _used = true;
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
    }
}