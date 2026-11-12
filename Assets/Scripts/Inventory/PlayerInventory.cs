using System;
using System.Collections.Generic;
using UnityEngine;

public class PlayerInventory : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public ItemDefinition item;
        public int amount;
    }

    [SerializeField, Min(1)] private int capacity = 8;
    [SerializeField] private List<Slot> slots = new List<Slot>();

    public int Capacity => capacity;
    public IReadOnlyList<Slot> Slots => slots;

    public int AddItem(ItemDefinition item, int amount)
    {
        if (item == null || amount <= 0)
            return 0;

        int remaining = amount;

        foreach (Slot slot in slots)
        {
            if (slot.item != item || slot.amount >= item.MaxStackSize)
                continue;

            int added = Mathf.Min(remaining, item.MaxStackSize - slot.amount);
            slot.amount += added;
            remaining -= added;

            if (remaining == 0)
                return amount;
        }

        while (remaining > 0 && slots.Count < capacity)
        {
            int added = Mathf.Min(remaining, item.MaxStackSize);
            slots.Add(new Slot { item = item, amount = added });
            remaining -= added;
        }

        return amount - remaining;
    }

    public void DropOne(int slotIndex)
    {
        if (slotIndex < 0 || slotIndex >= slots.Count)
            return;

        Slot slot = slots[slotIndex];
        slot.amount--;

        if (slot.amount == 0)
            slots.RemoveAt(slotIndex);
    }
}