using Godot;

public enum EventLocationTriggerMode
{
    StartEvent,
    NotifyLocationReached
}

public partial class EventLocationTrigger : Area2D
{
    [Export] public EventDefinition EventToStart { get; set; }
    [Export] public bool OneShot { get; set; } = true;
    private bool _used;

    public override void _Ready()
    {
        BodyEntered += OnBodyEntered;
    }

    private void OnBodyEntered(Node2D body)
    {
        if (body is not PlayerController || _used)
            return;

        if (EventToStart == null)
        {
            GD.PushWarning($"{Name}: EventToStart is not assigned.");
            return;
        }

        bool started = EventManager.Instance?.StartEvent(EventToStart) ?? false;

        if (started && OneShot)
            _used = true;
    }

    public override void _ExitTree()
    {
        BodyEntered -= OnBodyEntered;
    }
}