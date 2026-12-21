using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "Inventory/Loot Database", fileName = "LootDatabase")]
public class LootDatabase : ScriptableObject
{
    [SerializeField] private List<ItemDefinition> allItems = new List<ItemDefinition>();

    public IReadOnlyList<ItemDefinition> AllItems => allItems;

    public List<ItemDefinition> GetItemsByRarity(ItemRarity rarity)
    {
        List<ItemDefinition> results = new List<ItemDefinition>();
        for (int i = 0; i < allItems.Count; i++)
        {
            ItemDefinition item = allItems[i];
            if (item != null && item.Rarity == rarity)
                results.Add(item);
        }
        return results;
    }

    public List<ItemDefinition> GetItemsByCategory(ItemCategory category)
    {
        List<ItemDefinition> results = new List<ItemDefinition>();
        for (int i = 0; i < allItems.Count; i++)
        {
            ItemDefinition item = allItems[i];
            if (item != null && item.Category == category)
                results.Add(item);
        }
        return results;
    }

    public ItemDefinition FindByWeapon(WeaponData weapon)
    {
        if (weapon == null) return null;
        for (int i = 0; i < allItems.Count; i++)
            if (allItems[i] != null && allItems[i].LinkedWeapon == weapon)
                return allItems[i];
        return null;
    }
}
