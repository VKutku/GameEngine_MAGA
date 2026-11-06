using System;
using System.Collections.Generic;
using UnityEngine;

public class LootChest : MonoBehaviour
{
    [Serializable]
    private class LootEntry
    {
        public ItemDefinition item;
        [Range(0f, 100f)] public float chance = 100f;
    }

    [SerializeField] private List<LootEntry> lootTable = new List<LootEntry>();

    private readonly List<PlayerInventory.Slot> contents = new List<PlayerInventory.Slot>();

    public bool IsOpen { get; private set; }
    public IReadOnlyList<PlayerInventory.Slot> Contents => contents;

    public void Open()
    {
        if (IsOpen)
            return;

        IsOpen = true;

        foreach (LootEntry entry in lootTable)
        {
            if (entry.item == null || entry.chance <= 0f)
                continue;

            if (entry.chance < 100f && UnityEngine.Random.value * 100f >= entry.chance)
                continue;

            int amount = entry.item.RollDropAmount();

            contents.Add(new PlayerInventory.Slot
            {
                item = entry.item,
                amount = amount
            });
        }
    }

    public int Take(int index, PlayerInventory inventory)
    {
        if (inventory == null || index < 0 || index >= contents.Count)
            return 0;

        PlayerInventory.Slot slot = contents[index];
        int taken = inventory.AddItem(slot.item, slot.amount);

        slot.amount -= taken;

        if (slot.amount == 0)
            contents.RemoveAt(index);

        return taken;
    }
}