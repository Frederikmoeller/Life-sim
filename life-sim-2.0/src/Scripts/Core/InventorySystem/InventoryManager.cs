using Godot;
using System.Collections.Generic;

public partial class InventoryManager : Node
{
    public static InventoryManager Instance { get; private set; }

    private InventoryData _inventory = new();
    public int Money => _inventory.Money;

    [Signal]
    public delegate void InventoryChangedEventHandler(string reason, string itemId);
    [Signal]
    public delegate void MoneyChangedEventHandler(int amount);
    [Signal]
    public delegate void EquipmentChangedEventHandler(string slot, string previousItemId, string newItemId);

    public override void _Ready()
    {
        Instance = this;

        _inventory.Items ??= new Dictionary<string, int>();
        _inventory.EquippedItems ??= new Dictionary<string, string>();
    }


    public void SetMoney(int amount)
    {
        _inventory.Money = Mathf.Max(0, amount);
    }

    public void AddMoney(int amount)
    {
        if (amount > 0)
            _inventory.Money += amount;
            EmitSignal(SignalName.MoneyChanged, amount);
    }

    public bool CanSpend(int amount)
    {
        return amount > 0 && _inventory.Money >= amount;
    }

    public bool SpendMoney(int amount)
    {
        if (!CanSpend(amount))
            return false;

        _inventory.Money -= amount;
        return true;
    }

    public int GetItemCount(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return 0;

        return _inventory.Items.TryGetValue(itemId, out int count) ? count : 0;
    }

    public bool HasItem(string itemId, int amount = 1)
    {
        return amount <= 0 || GetItemCount(itemId) >= amount;
    }

    public bool AddItem(string itemId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
            return false;
        
        ItemDefinition item = ItemDatabase.Instance?.Get(itemId);

        if (item == null)
        {
            GD.PushError($"Cannot add unknown item: {itemId}");
            return false;
        }

        int current = GetItemCount(itemId);
        int next = Mathf.Min(current + amount, item.MaxStack);

        _inventory.Items[itemId] = next;

        EmitSignal(SignalName.InventoryChanged, "item_added", itemId);
        return true;
    }

    public bool RemoveItem(string itemId, int amount = 1)
    {
        if (string.IsNullOrWhiteSpace(itemId) || amount <= 0)
            return false;

        if (!_inventory.Items.TryGetValue(itemId, out int current) || current < amount)
            return false;

        current -= amount;

        if (current <= 0)
            _inventory.Items.Remove(itemId);
        else
            _inventory.Items[itemId] = current;
        
        if (IsEquipped(itemId))
        {
            UnEquip(itemId);
        }

        EmitSignal(SignalName.InventoryChanged, "item_removed", itemId);

        return true;
    }

    public bool UseItem(string itemId)
    {
        if (!HasItem(itemId))
            return false;

        ItemDefinition item = ItemDatabase.Instance?.Get(itemId);

        if (item == null || !item.Usable || !item.Consumable)
            return false;

        bool effectApplied = false;

        switch (item.UseEffect)
        {
            case ItemUseEffect.ReduceCorruption:
                effectApplied = StatManager.Instance != null && StatManager.Instance.ReduceCorruption(item.UseEffectValue, itemId);
                break;

            case ItemUseEffect.None:
                return false;
        }

        if (!effectApplied)
            return false;

        return RemoveItem(itemId);
    }

    public bool Equip(string itemId)
    {
        ItemDefinition item = ItemDatabase.Instance?.Get(itemId);

        if (item == null)
            return false;
        
        if (item.Slot == EquipmentSlot.None)
        {
            GD.PushWarning($"Item '{itemId}' is not equipment.");
            return false;
        }

        if (!HasItem(itemId))
            return false;
        
        string slotKey = item.Slot.ToString();
        string previousItemId;

        _inventory.EquippedItems.TryGetValue(slotKey, out previousItemId);

        // Replace whatever is currently in this slot.
        _inventory.EquippedItems[slotKey] = itemId;

        EmitSignal(SignalName.EquipmentChanged, slotKey, previousItemId ?? "", itemId);

        EmitSignal(SignalName.InventoryChanged, "item_equipped", itemId);

        return true;
    }

    public bool UnEquip(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return false;
        
        string slotToRemove = null;

        foreach (KeyValuePair<string, string> pair in _inventory.EquippedItems)
        {
            if (pair.Value == itemId)
            {
                slotToRemove = pair.Key;
                break;
            }
        }

        if (slotToRemove == null)
            return false;
        
        _inventory.EquippedItems.Remove(slotToRemove);

        EmitSignal(SignalName.EquipmentChanged, slotToRemove, itemId, "");

        EmitSignal(SignalName.InventoryChanged, "item_unequipped", itemId);

        return true;
    }

    public bool IsEquipped(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return false;
        
        foreach (string equippedItemId in _inventory.EquippedItems.Values)
        {
            if (equippedItemId == itemId)
                return true;
        }

        return false;
    }
    
    public string GetEquippedItemId(EquipmentSlot slot)
    {
        if (slot == EquipmentSlot.None)
            return "";

        return _inventory.EquippedItems.TryGetValue(
            slot.ToString(),
            out string itemId)
            ? itemId
            : "";
    }

    public List<ItemDefinition> GetEquippedItems()
    {
        List<ItemDefinition> result = new();

        foreach (string itemId in _inventory.EquippedItems.Values)
        {
            ItemDefinition item = ItemDatabase.Instance?.Get(itemId);

            if (item != null)
                result.Add(item);
        }

        return result;
    }

    public float GetModifier(ItemModifierType type)
    {
        bool isMultiplier =
            type == ItemModifierType.LibidoStimulusMultiplier
            || type == ItemModifierType.SatisfactionMultiplier
            || type == ItemModifierType.CorruptionGainMultiplier;

        float result = isMultiplier ? 1.0f : 0.0f;

        foreach (ItemDefinition item in GetEquippedItems())
        {
            foreach (ItemModifier modifier in item.Modifiers)
            {
                if (modifier == null || modifier.Type != type)
                    continue;

                if (isMultiplier)
                    result *= modifier.Value;
                else
                    result += modifier.Value;
            }
        }

        return result;
    }

    public void Clear()
    {
        _inventory = new InventoryData();

        EmitSignal(SignalName.InventoryChanged, "inventory_cleared", "");
    }

    public InventoryData GetSaveData()
    {
        return new InventoryData
        {
            Money = _inventory.Money,
            Items = new Dictionary<string, int>(_inventory.Items),
            EquippedItems = new Dictionary<string, string>(_inventory.EquippedItems)
        };
    }

    public void Load(InventoryData data)
    {
        _inventory = data ?? new InventoryData();
        
        _inventory.Items ??= new Dictionary<string, int>();
        _inventory.EquippedItems ??= new Dictionary<string, string>();

        EmitSignal(SignalName.InventoryChanged, "inventory_loaded", "");
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}