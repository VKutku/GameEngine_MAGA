using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public enum ItemRarity
{
    Common,
    Rare,
    Epic,
    Legendary
}

public enum ItemCategory
{
    General,
    Medical,
    MilitaryAmmo,
    MilitaryWeapon
}

[CreateAssetMenu(menuName = "Inventory/Item", fileName = "NewItem")]
public class ItemDefinition : ScriptableObject
{
    [Serializable]
    private class DropAmount
    {
        [Min(1)] public int amount = 1;

        [FormerlySerializedAs("weight")]
        [Min(0)] public int chance = 1;
    }

    [SerializeField] private string itemName = "New Item";
    [SerializeField] private Sprite icon;
    [SerializeField] private ItemRarity rarity = ItemRarity.Common;
    [SerializeField] private ItemCategory category = ItemCategory.General;
    [SerializeField, Min(1)] private int maxStackSize = 20;
    [SerializeField, Min(0)] private int value = 0;
    [SerializeField, Range(1, 100)] private int dropWeight = 50;
    [SerializeField] private List<DropAmount> dropAmounts = new List<DropAmount>();
    [SerializeField] private WeaponData linkedWeapon;
    [SerializeField, Min(0f)] private float healAmount = 0f;
    [SerializeField, Min(0f)] private float infiniteStaminaDuration = 0f;

    public string ItemName => itemName;
    public Sprite Icon => icon;
    public ItemRarity Rarity => rarity;
    public ItemCategory Category => category;
    public int MaxStackSize => maxStackSize;
    public int Value => value;
    public int DropWeight => dropWeight;
    public WeaponData LinkedWeapon => linkedWeapon;
    public float HealAmount => healAmount;
    public float InfiniteStaminaDuration => infiniteStaminaDuration;

    public static ItemDefinition CreateRuntimeWeaponItem(WeaponData weapon, Sprite iconSprite)
    {
        ItemDefinition def = CreateInstance<ItemDefinition>();
        def.itemName = weapon != null ? weapon.WeaponName : "Weapon";
        def.icon = iconSprite;
        def.rarity = ItemRarity.Common;
        def.category = ItemCategory.MilitaryWeapon;
        def.maxStackSize = 1;
        def.value = 100;
        def.linkedWeapon = weapon;
        return def;
    }

    public int RollDropAmount()
    {
        int totalChance = 0;

        foreach (DropAmount option in dropAmounts)
            totalChance += option.chance;

        if (totalChance == 0)
            return 1;

        int roll = UnityEngine.Random.Range(0, totalChance);

        foreach (DropAmount option in dropAmounts)
        {
            if (roll < option.chance)
                return option.amount;

            roll -= option.chance;
        }

        return 1;
    }
}
