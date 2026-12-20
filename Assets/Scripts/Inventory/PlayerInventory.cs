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

    public int GetItemCount(ItemDefinition item)
    {
        if (item == null) return 0;

        int total = 0;
        foreach (Slot slot in slots)
        {
            if (slot.item == item)
            {
                total += slot.amount;
            }
        }

        return total;
    }

    public int ConsumeItem(ItemDefinition item, int amount)
    {
        if (item == null || amount <= 0) return 0;

        int remainingToConsume = amount;

        // Iterate backwards so removing empty slots does not shift upcoming indices
        for (int i = slots.Count - 1; i >= 0 && remainingToConsume > 0; i--)
        {
            Slot slot = slots[i];
            if (slot.item != item) continue;

            int taken = Mathf.Min(slot.amount, remainingToConsume);
            slot.amount -= taken;
            remainingToConsume -= taken;

            if (slot.amount <= 0)
            {
                slots.RemoveAt(i);
            }
        }

        return amount - remainingToConsume;
    }
}