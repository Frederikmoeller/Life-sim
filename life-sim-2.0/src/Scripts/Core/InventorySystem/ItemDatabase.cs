using Godot;
using System.Collections.Generic;

public partial class ItemDatabase : Node
{
    public static ItemDatabase Instance { get; private set; }

    [Export]
    public Godot.Collections.Array<ItemDefinition> Items { get; set; } = new();

    private readonly Dictionary<string, ItemDefinition> _items = new();

    public override void _Ready()
    {
        Instance = this;
        RegisterItems();
    }

    private void RegisterItems()
    {
        _items.Clear();

        foreach (ItemDefinition item in Items)
        {
            if (item == null)
            {
                GD.PushWarning("ItemDatabase contains a null item.");
                continue;
            }

            if (string.IsNullOrWhiteSpace(item.Id))
            {
                GD.PushWarning("ItemDatabase contains an item with no ID.");
                continue;
            }

            if (_items.ContainsKey(item.Id))
            {
                GD.PushError($"Duplicate item ID: {item.Id}");
                continue;
            }

            item.MaxStack = Mathf.Max(1, item.MaxStack);
            _items.Add(item.Id, item);
        }

        GD.Print($"ItemDatabase registered {_items.Count} item(s).");
    }

    public bool Exists(string itemId)
    {
        return !string.IsNullOrWhiteSpace(itemId) && _items.ContainsKey(itemId);
    }

    public ItemDefinition Get(string itemId)
    {
        if (string.IsNullOrWhiteSpace(itemId))
            return null;

        return _items.TryGetValue(itemId, out ItemDefinition item) ? item : null;
    }

    public string GetDisplayName(string itemId)
    {
        return Get(itemId)?.DisplayName ?? itemId;
    }

    public int GetMaxStack(string itemId)
    {
        ItemDefinition item = Get(itemId);
        return item == null ? 99 : Mathf.Max(1, item.MaxStack);
    }

    public int GetBuyValue(string itemId)
    {
        return Get(itemId)?.BuyValue ?? 0;
    }

    public int GetSellValue(string itemId)
    {
        return Get(itemId)?.SellValue ?? 0;
    }

    public bool IsUsable(string itemId)
    {
        return Get(itemId)?.Usable ?? false;
    }

    public bool IsConsumable(string itemId)
    {
        return Get(itemId)?.Consumable ?? false;
    }

    public Texture2D GetIcon(string itemId)
    {
        return Get(itemId)?.Icon;
    }

    public override void _ExitTree()
    {
        if (Instance == this)
            Instance = null;
    }
}