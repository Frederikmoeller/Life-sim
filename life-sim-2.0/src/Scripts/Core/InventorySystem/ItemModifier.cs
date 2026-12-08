using Godot;

[GlobalClass]
public partial class ItemModifier : Resource
{
    [Export] public ItemModifierType Type { get; set; }
    [Export] public float Value { get; set; }
}

public enum ItemModifierType
{
    LibidoStimulusMultiplier,
    LibidoStimulusBonus,
    SatisfactionMultiplier,
    CorruptionGainMultiplier,
    CorruptionGainBonus
}