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
        public bool IsEmpty => item == null || amount <= 0;
    }

    [SerializeField, Min(1)] private int gridColumns = 12;
    [SerializeField, Min(1)] private int gridRows = 12;
    [SerializeField] private List<Slot> slots = new List<Slot>();

    public int GridColumns => gridColumns;
    public int GridRows => gridRows;
    public int Capacity => gridColumns * gridRows;
    public IReadOnlyList<Slot> Slots => slots;

    public event Action OnInventoryChanged;

    private void Awake() => EnsureGridCapacity();

    public void EnsureGridCapacity()
    {
        if (gridColumns < 1) gridColumns = 12;
        if (gridRows < 1) gridRows = 12;

        int target = Capacity;
        while (slots.Count < target) slots.Add(new Slot());
        if (slots.Count > target) slots.RemoveRange(target, slots.Count - target);
        for (int i = 0; i < slots.Count; i++)
            if (slots[i] == null) slots[i] = new Slot();
    }

    public Slot GetSlot(int index)
    {
        EnsureGridCapacity();
        return (index >= 0 && index < slots.Count) ? slots[index] : null;
    }

    public int AddItem(ItemDefinition item, int amount)
    {
        EnsureGridCapacity();
        if (item == null || amount <= 0) return 0;

        int remaining = amount;

        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            Slot slot = slots[i];
            if (slot.item != item || slot.amount >= item.MaxStackSize) continue;
            int added = Mathf.Min(remaining, item.MaxStackSize - slot.amount);
            slot.amount += added;
            remaining -= added;
        }

        for (int i = 0; i < slots.Count && remaining > 0; i++)
        {
            if (!slots[i].IsEmpty) continue;
            int added = Mathf.Min(remaining, item.MaxStackSize);
            slots[i].item = item;
            slots[i].amount = added;
            remaining -= added;
        }

        int totalAdded = amount - remaining;
        if (totalAdded > 0) OnInventoryChanged?.Invoke();
        return totalAdded;
    }

    public int AddItemToSlot(int targetIndex, ItemDefinition item, int amount)
    {
        Slot target = GetSlot(targetIndex);
        if (target == null || item == null || amount <= 0) return 0;

        int added = 0;
        if (target.IsEmpty)
        {
            added = Mathf.Min(amount, item.MaxStackSize);
            target.item = item;
            target.amount = added;
        }
        else if (target.item == item && target.amount < item.MaxStackSize)
        {
            added = Mathf.Min(amount, item.MaxStackSize - target.amount);
            target.amount += added;
        }

        if (added > 0) OnInventoryChanged?.Invoke();
        return added;
    }

    public void MoveOrSwapSlot(int fromIndex, int toIndex)
    {
        EnsureGridCapacity();
        if (TransferBetweenSlots(slots, fromIndex, toIndex))
            OnInventoryChanged?.Invoke();
    }

    public int RemoveFromSlot(int slotIndex, int amount)
    {
        Slot slot = GetSlot(slotIndex);
        if (slot == null || slot.IsEmpty || amount <= 0) return 0;

        int removed = Mathf.Min(slot.amount, amount);
        slot.amount -= removed;
        if (slot.amount <= 0)
        {
            slot.item = null;
            slot.amount = 0;
        }

        OnInventoryChanged?.Invoke();
        return removed;
    }

    public void SetSlotDirect(int slotIndex, ItemDefinition item, int amount)
    {
        Slot slot = GetSlot(slotIndex);
        if (slot == null) return;
        slot.item = (item != null && amount > 0) ? item : null;
        slot.amount = slot.item != null ? amount : 0;
        OnInventoryChanged?.Invoke();
    }

    public int GetItemCount(ItemDefinition item)
    {
        EnsureGridCapacity();
        if (item == null) return 0;

        int total = 0;
        for (int i = 0; i < slots.Count; i++)
            if (slots[i].item == item && slots[i].amount > 0)
                total += slots[i].amount;
        return total;
    }

    public int GetTotalValue()
    {
        EnsureGridCapacity();
        int total = 0;
        for (int i = 0; i < slots.Count; i++)
            if (!slots[i].IsEmpty)
                total += slots[i].item.Value * slots[i].amount;
        return total;
    }

    public int ConsumeItem(ItemDefinition item, int amount)
    {
        EnsureGridCapacity();
        if (item == null || amount <= 0) return 0;

        int remaining = amount;
        for (int i = slots.Count - 1; i >= 0 && remaining > 0; i--)
        {
            Slot slot = slots[i];
            if (slot.item != item || slot.amount <= 0) continue;

            int taken = Mathf.Min(slot.amount, remaining);
            slot.amount -= taken;
            remaining -= taken;
            if (slot.amount <= 0)
            {
                slot.item = null;
                slot.amount = 0;
            }
        }

        int consumed = amount - remaining;
        if (consumed > 0) OnInventoryChanged?.Invoke();
        return consumed;
    }

    public static bool TransferBetweenSlots(List<Slot> list, int fromIndex, int toIndex)
    {
        if (fromIndex == toIndex || fromIndex < 0 || toIndex < 0 || fromIndex >= list.Count || toIndex >= list.Count)
            return false;

        Slot from = list[fromIndex];
        Slot to = list[toIndex];
        if (from.IsEmpty) return false;

        if (to.IsEmpty)
        {
            to.item = from.item;
            to.amount = from.amount;
            from.item = null;
            from.amount = 0;
        }
        else if (to.item == from.item && to.amount < to.item.MaxStackSize)
        {
            int moved = Mathf.Min(from.amount, to.item.MaxStackSize - to.amount);
            to.amount += moved;
            from.amount -= moved;
            if (from.amount <= 0)
            {
                from.item = null;
                from.amount = 0;
            }
        }
        else
        {
            (to.item, from.item) = (from.item, to.item);
            (to.amount, from.amount) = (from.amount, to.amount);
        }

        return true;
    }
}
