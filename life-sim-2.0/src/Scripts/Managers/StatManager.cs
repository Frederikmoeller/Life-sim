using Godot;

public partial class StatManager : Node
{
	// public variables
	public static StatManager Instance { get; private set; }

	public float Libido => _libido.CurrentLibido;
	public float PersonalCorruption => _corruption.CurrentCorruption;

	// Signals
	[Signal]
	public delegate void StatChangedEventHandler(string statId,	float previousValue, float newValue, float delta, string sourceId);

	private readonly LibidoSystem _libido = new();
	private readonly CorruptionSystem _corruption = new();

	public const string LibidoStat = "libido";
	public const string PersonalCorruptionStat = "personal_corruption";

	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		Instance = this;
	}

	public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }

	public void ApplyStimulus(float baseAmount, string sourceId)
	{
		float previousValue = Libido;

		float bonus = InventoryManager.Instance?.GetModifier(ItemModifierType.LibidoStimulusBonus) ?? 0f;

		float multiplier = InventoryManager.Instance?.GetModifier(ItemModifierType.LibidoStimulusMultiplier) ?? 1f;

		float finalAmount = (baseAmount + bonus) * multiplier;

		_libido.ApplyStimulus(finalAmount);

		EmitStatChanged(LibidoStat, previousValue, Libido, Libido - previousValue, sourceId);
	}

	public void ApplySatisfaction(float baseReduction, string sourceId)
	{
		float previousValue = Libido;

	    float multiplier = InventoryManager.Instance?.GetModifier(
        ItemModifierType.SatisfactionMultiplier) ?? 1f;

    	float finalAmount = baseReduction * multiplier;

		_libido.ApplySatisfaction(finalAmount);

		EmitStatChanged(LibidoStat, previousValue, Libido, Libido - previousValue, sourceId);
	}

	public void ApplyCorruptionGain(float baseAmount, string sourceId)
	{
		float previousValue = PersonalCorruption;

		float bonus = InventoryManager.Instance?.GetModifier(
			ItemModifierType.CorruptionGainBonus) ?? 0f;

		float multiplier = InventoryManager.Instance?.GetModifier(
			ItemModifierType.CorruptionGainMultiplier) ?? 1f;

		float finalAmount = (baseAmount + bonus) * multiplier;

		_corruption.ApplyGain(finalAmount);

		EmitStatChanged(PersonalCorruptionStat, previousValue, PersonalCorruption, PersonalCorruption - previousValue, sourceId);
	}

	public bool ReduceCorruption(float amount, string sourceId)
	{
		float previousValue = PersonalCorruption;
		bool changed = _corruption.Reduce(amount);

		if (changed)
		{
			EmitStatChanged(PersonalCorruptionStat, previousValue, PersonalCorruption, PersonalCorruption - previousValue, sourceId);
		}

		return changed;
	}

	public StatsData CaptureState()
	{
		return new StatsData
		{
			Libido = _libido.CurrentLibido,
			PersonalCorruption = _corruption.CurrentCorruption
		};
	}

	public void RestoreState(StatsData data)
	{
		if (data == null)
			return;

		_libido.SetValue(data.Libido);
		_corruption.SetValue(data.PersonalCorruption);
	}

	// Private Functions
	private void EmitStatChanged(string statId, float previousValue, float newValue, float delta, string sourceId)
	{
		if (Mathf.IsEqualApprox(previousValue, newValue))
			return;

		EmitSignal(SignalName.StatChanged, statId, previousValue, newValue, delta, sourceId ?? string.Empty);
	}
}
