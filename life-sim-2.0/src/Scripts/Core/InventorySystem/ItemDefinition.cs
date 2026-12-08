using Godot;
using System.Collections.Generic;
using System;

[GlobalClass]
public partial class ItemDefinition : Resource
{
    [Export] public string Id { get; set; } = "";
    [Export] public string DisplayName { get; set; } = "";
    
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";

    [Export] public int MaxStack { get; set; } = 99;
    [Export] public int BuyValue { get; set; }
    [Export] public int SellValue { get; set; }

    [Export] public Texture2D Icon { get; set; }

    [Export] public bool Usable { get; set; }
    [Export] public bool Consumable { get; set; }
    [Export] public ItemUseEffect UseEffect { get; set; } = ItemUseEffect.None;
    [Export] public float UseEffectValue { get; set; } = 0f;

    [Export] public EquipmentSlot Slot { get; set; } = EquipmentSlot.None;

    [Export] public Godot.Collections.Array<ItemModifier> Modifiers { get; set; } = new();
    [Export] public ItemCategory Category { get; set; } = ItemCategory.Miscellaneous;
}

public enum EquipmentSlot
{
    None,
    Dick,
    Clit,
    Pussy,
    Head,
    Mouth,
    RightBoob,
    LeftBoob,
    Anus,
    Nose,
}

public enum ItemUseEffect
{
    None,
    ReduceCorruption
}

public enum ItemCategory
{
    KeyItem,
    Equipment,
    Consumable,
    Miscellaneous
}