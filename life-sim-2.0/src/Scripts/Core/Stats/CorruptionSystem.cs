using Godot;

public sealed class CorruptionSystem
{
    public float CurrentCorruption { get; private set; }

    private const float MinValue = 0f;
    private const float MaxValue = 100f;

    public void ApplyGain(float amount)
    {
        if (amount <= 0f)
            return;

        CurrentCorruption = Mathf.Clamp(CurrentCorruption + amount, MinValue, MaxValue);
    }

    public bool Reduce(float amount)
    {
        if (amount <= 0f || CurrentCorruption <= MinValue)
            return false;

        float previousValue = CurrentCorruption;
        CurrentCorruption = Mathf.Clamp(CurrentCorruption - amount, MinValue, MaxValue);

        return CurrentCorruption < previousValue;
    }

    public void SetValue(float value)
    {
        CurrentCorruption = Mathf.Clamp(value, MinValue, MaxValue);
    }
}