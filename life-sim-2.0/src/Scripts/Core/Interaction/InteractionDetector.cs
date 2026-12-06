using Godot;
using System.Collections.Generic;

public partial class InteractionDetector : Area2D
{
    private readonly List<IInteractable> _nearby = new();

    private PlayerController _player;
    private InteractionPrompt _prompt;
    private IInteractable _currentTarget;

    public override void _Ready()
    {
        _player = GetParent<PlayerController>();
        _prompt = _player.GetNode<InteractionPrompt>("WorldInteractionPrompt");

        AreaEntered += OnAreaEntered;
        AreaExited += OnAreaExited;

        UpdateTarget();
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("interact"))
            TryInteract();
    }

    private void TryInteract()
    {
        UpdateTarget();

        if (_currentTarget == null)
            return;

        _currentTarget.Interact(_player);
    }

    private void OnAreaEntered(Node2D area)
    {
        IInteractable interactable = GetInteractable(area);

        if (interactable == null)
            return;

        if (_nearby.Contains(interactable))
            return;

        _nearby.Add(interactable);
        UpdateTarget();
    }

    private void OnAreaExited(Node2D area)
    {
        IInteractable interactable = GetInteractable(area);

        if (interactable == null)
            return;

        _nearby.Remove(interactable);
        UpdateTarget();
    }

    private void UpdateTarget()
    {
        IInteractable nearest = FindNearestInteractable();

        if (nearest == _currentTarget)
            return;

        _currentTarget = nearest;

        if (_currentTarget == null)
        {
            _prompt.HidePrompt();
            return;
        }

        string promptText = "Interact";

        if (_currentTarget is IInteractionPrompt promptProvider)
        {
            promptText = promptProvider.GetInteractionPrompt(_player);
        }

        _prompt.ShowPrompt(promptText);
    }

    private IInteractable FindNearestInteractable()
    {
        IInteractable nearest = null;
        float nearestDistance = float.MaxValue;

        foreach (IInteractable interactable in _nearby)
        {
            if (interactable is not Node2D node)
                continue;

            if (!IsInstanceValid(node))
                continue;

            float distance = _player.GlobalPosition.DistanceSquaredTo(node.GlobalPosition);

            if (distance < nearestDistance)
            {
                nearest = interactable;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    private IInteractable GetInteractable(Node2D area)
    {
        if (area is IInteractable interactable)
            return interactable;

        if (area.GetParent() is IInteractable parentInteractable)
            return parentInteractable;

        return null;
    }

    public override void _ExitTree()
    {
        AreaEntered -= OnAreaEntered;
        AreaExited -= OnAreaExited;
    }
}