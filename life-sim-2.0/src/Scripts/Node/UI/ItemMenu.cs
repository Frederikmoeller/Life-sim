using Godot;
using System.Linq;
using System.Collections.Generic;

public partial class ItemMenu : Control
{	
	[Export] private GridContainer _allItemsGrid;
	[Export] private GridContainer _keyItemsGrid;
	[Export] private GridContainer _equipmentGrid;
	[Export] private GridContainer _consumablesGrid;

	[Export] private PackedScene _itemSlotScene;
	// Called when the node enters the scene tree for the first time.
	public override void _Ready()
	{
		if (InventoryManager.Instance == null)
			return;
		
		InventoryManager.Instance.InventoryChanged += OnInventoryChanged;
		RefreshItems();
	}

	private void OnInventoryChanged(string reason, string itemId)
	{
		RefreshItems();
	}

	private void RefreshItems()
	{
		ClearGrid(_allItemsGrid);
		ClearGrid(_keyItemsGrid);
		ClearGrid(_equipmentGrid);
		ClearGrid(_consumablesGrid);

		InventoryData inventory = InventoryManager.Instance?.GetSaveData();
		if (inventory?.Items == null || ItemDatabase.Instance == null)
		{
			GD.PushWarning("Inventory was empty or Item database was null!");
			return;
		}
		
		foreach (KeyValuePair<string, int> entry in inventory.Items
					.Where(entry => entry.Value > 0)
					.OrderBy(entry => ItemDatabase.Instance.GetDisplayName(entry.Key)))
		{
			ItemDefinition item = ItemDatabase.Instance.Get(entry.Key);
			if (item == null)
				continue;
			
			AddItemButton(_allItemsGrid, item, entry.Value);

			switch (item.Category)
			{
				case ItemCategory.KeyItem:
					AddItemButton(_keyItemsGrid, item, entry.Value);
					break;
				
				case ItemCategory.Equipment:
                    AddItemButton(_equipmentGrid, item, entry.Value);
                    break;

                case ItemCategory.Consumable:
                    AddItemButton(_consumablesGrid, item, entry.Value);
                    break;
			}
		}
	}

	private void AddItemButton(GridContainer grid, ItemDefinition item, int quantity)
	{
		Control slot = _itemSlotScene.Instantiate<Control>();
		slot.CustomMinimumSize = new Vector2(48, 48);

		TextureRect icon = slot.GetNode<TextureRect>("Button/MarginContainer/TextureRect");
		Label count = slot.GetNode<Label>("ItemCount");
    	Label equipped = slot.GetNode<Label>("EquippedLabel");

		icon.Texture = item.Icon;
		count.Text = quantity.ToString();
		equipped.Visible = InventoryManager.Instance.IsEquipped(item.Id);

		slot.GetNode<Button>("Button").TooltipText = $"{item.DisplayName}\n{item.Description}";

		grid.AddChild(slot);
	}

	private static void ClearGrid(GridContainer grid)
    {
        foreach (Node child in grid.GetChildren())
            child.QueueFree();
    }
}
