using Godot;

public sealed class LibidoSystem
{
    public float CurrentLibido { get; private set; }

    private const float MinValue = 0f;
    private const float MaxValue = 100f;

    public void ApplyStimulus(float amount)
    {
        if (amount <= 0f)
            return;
        
        CurrentLibido = Mathf.Clamp(CurrentLibido + amount, MinValue, MaxValue);
    }

    public void ApplySatisfaction(float amount)
    {
        if (amount <= 0f)
            return;
        
        CurrentLibido = Mathf.Clamp(CurrentLibido - amount, MinValue, MaxValue);
    }

    public void SetValue(float value)
    {
        CurrentLibido = Mathf.Clamp(value, MinValue, MaxValue);
    }
}