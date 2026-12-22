using System;
using System.Collections.Generic;
using UnityEngine;

public enum ChestType
{
    Normal,
    Military,
    Medical
}

public class LootChest : MonoBehaviour
{
    [SerializeField] private ChestType chestType = ChestType.Normal;
    [SerializeField] private LootDatabase lootDatabase;
    [SerializeField, Min(1)] private int chestSlots = 16;

    [Header("Normal Chest Settings")]
    [SerializeField, Min(1)] private int minNormalItems = 2;
    [SerializeField, Min(1)] private int maxNormalItems = 4;
    [SerializeField, Range(0f, 100f)] private float commonChance = 58f;
    [SerializeField, Range(0f, 100f)] private float rareChance = 28f;
    [SerializeField, Range(0f, 100f)] private float epicChance = 11f;
    [SerializeField, Range(0f, 100f)] private float legendaryChance = 3f;

    [Header("Military Chest Settings")]
    [SerializeField, Range(1, 4)] private int minMilitaryAmmoTypes = 2;
    [SerializeField, Range(1, 4)] private int maxMilitaryAmmoTypes = 3;
    [SerializeField, Range(0, 3)] private int militaryWeaponsToDrop = 1;

    [Header("Medical Chest Settings")]
    [SerializeField, Range(1, 4)] private int minMedicalItems = 2;
    [SerializeField, Range(1, 4)] private int maxMedicalItems = 3;

    private readonly List<PlayerInventory.Slot> contents = new List<PlayerInventory.Slot>();

    public bool IsOpen { get; private set; }
    public ChestType Type => chestType;
    public LootDatabase Database => lootDatabase;
    public int SlotCount => chestSlots;
    public IReadOnlyList<PlayerInventory.Slot> Contents => contents;

    public event Action OnChestChanged;

    public string ChestTitle => chestType switch
    {
        ChestType.Military => "Military Chest",
        ChestType.Medical => "Medical Chest",
        _ => "Normal Chest"
    };

    private void EnsureSlotCapacity()
    {
        int target = Mathf.Max(1, chestSlots);
        while (contents.Count < target) contents.Add(new PlayerInventory.Slot());
    }

    public PlayerInventory.Slot GetSlot(int index)
    {
        EnsureSlotCapacity();
        return (index >= 0 && index < contents.Count) ? contents[index] : null;
    }

    public void Open()
    {
        EnsureSlotCapacity();
        if (IsOpen) return;
        IsOpen = true;

        if (lootDatabase != null)
        {
            if (chestType == ChestType.Medical) PopulateMedicalChest();
            else if (chestType == ChestType.Military) PopulateMilitaryChest();
            else PopulateNormalChest();
        }

        OnChestChanged?.Invoke();
    }

    private void PopulateMedicalChest()
    {
        List<ItemDefinition> pool = lootDatabase.GetItemsByCategory(ItemCategory.Medical);
        if (pool.Count == 0) return;

        int targetCount = UnityEngine.Random.Range(Mathf.Min(minMedicalItems, maxMedicalItems), Mathf.Max(minMedicalItems, maxMedicalItems) + 1);
        for (int i = 0; i < targetCount && pool.Count > 0; i++)
        {
            ItemDefinition chosen = PickWeighted(pool);
            if (chosen == null) break;
            AddItemToContents(chosen);
            pool.Remove(chosen);
        }
    }

    private void PopulateMilitaryChest()
    {
        List<ItemDefinition> ammoPool = lootDatabase.GetItemsByCategory(ItemCategory.MilitaryAmmo);
        int ammoCount = Mathf.Min(
            UnityEngine.Random.Range(Mathf.Min(minMilitaryAmmoTypes, maxMilitaryAmmoTypes), Mathf.Max(minMilitaryAmmoTypes, maxMilitaryAmmoTypes) + 1),
            ammoPool.Count);
        for (int i = 0; i < ammoCount && ammoPool.Count > 0; i++)
        {
            ItemDefinition chosenAmmo = PickWeighted(ammoPool);
            if (chosenAmmo == null) break;
            AddItemToContents(chosenAmmo);
            ammoPool.Remove(chosenAmmo);
        }

        List<ItemDefinition> weapons = lootDatabase.GetItemsByCategory(ItemCategory.MilitaryWeapon);
        int count = Mathf.Min(militaryWeaponsToDrop, weapons.Count);
        for (int i = 0; i < count && weapons.Count > 0; i++)
        {
            ItemDefinition chosenWeapon = PickWeighted(weapons);
            if (chosenWeapon == null) break;
            AddItemToContents(chosenWeapon);
            weapons.Remove(chosenWeapon);
        }
    }

    private void PopulateNormalChest()
    {
        int targetCount = UnityEngine.Random.Range(Mathf.Min(minNormalItems, maxNormalItems), Mathf.Max(minNormalItems, maxNormalItems) + 1);
        HashSet<ItemDefinition> picked = new HashSet<ItemDefinition>();

        for (int i = 0; i < targetCount; i++)
        {
            List<ItemDefinition> pool = lootDatabase.GetItemsByRarity(RollRarity());
            if (pool.Count == 0) pool = lootDatabase.GetItemsByRarity(ItemRarity.Common);
            if (pool.Count == 0) continue;

            List<ItemDefinition> available = new List<ItemDefinition>(pool.Count);
            for (int k = 0; k < pool.Count; k++)
                if (!picked.Contains(pool[k])) available.Add(pool[k]);

            ItemDefinition chosen = PickWeighted(available.Count > 0 ? available : pool);
            if (chosen == null) continue;

            picked.Add(chosen);
            AddItemToContents(chosen);
        }
    }

    private static ItemDefinition PickWeighted(List<ItemDefinition> pool)
    {
        if (pool == null || pool.Count == 0) return null;

        int totalWeight = 0;
        for (int i = 0; i < pool.Count; i++)
            totalWeight += Mathf.Max(1, pool[i].DropWeight);

        int roll = UnityEngine.Random.Range(0, totalWeight);
        for (int i = 0; i < pool.Count; i++)
        {
            int w = Mathf.Max(1, pool[i].DropWeight);
            if (roll < w) return pool[i];
            roll -= w;
        }
        return pool[pool.Count - 1];
    }

    private ItemRarity RollRarity()
    {
        float total = commonChance + rareChance + epicChance + legendaryChance;
        if (total <= 0f) return ItemRarity.Common;

        float roll = UnityEngine.Random.Range(0f, total);
        if (roll < commonChance) return ItemRarity.Common;
        roll -= commonChance;
        if (roll < rareChance) return ItemRarity.Rare;
        roll -= rareChance;
        return roll < epicChance ? ItemRarity.Epic : ItemRarity.Legendary;
    }

    private void AddItemToContents(ItemDefinition item)
    {
        if (item == null) return;
        EnsureSlotCapacity();

        for (int i = 0; i < contents.Count; i++)
        {
            if (!contents[i].IsEmpty) continue;
            contents[i].item = item;
            contents[i].amount = item.RollDropAmount();
            return;
        }
    }

    public int Take(int index, PlayerInventory inventory)
    {
        PlayerInventory.Slot slot = GetSlot(index);
        if (inventory == null || slot == null || slot.IsEmpty) return 0;

        int taken = inventory.AddItem(slot.item, slot.amount);
        return ConsumeFromSlot(slot, taken);
    }

    public int TakeToSlot(int chestIndex, PlayerInventory inventory, int targetInventorySlot)
    {
        PlayerInventory.Slot slot = GetSlot(chestIndex);
        if (inventory == null || slot == null || slot.IsEmpty) return 0;

        int taken = inventory.AddItemToSlot(targetInventorySlot, slot.item, slot.amount);
        return ConsumeFromSlot(slot, taken);
    }

    public int PutFromInventory(int chestIndex, PlayerInventory inventory, int fromInventorySlot)
    {
        PlayerInventory.Slot target = GetSlot(chestIndex);
        PlayerInventory.Slot invSlot = inventory != null ? inventory.GetSlot(fromInventorySlot) : null;
        if (target == null || invSlot == null || invSlot.IsEmpty) return 0;

        int moved = 0;
        if (target.IsEmpty)
        {
            moved = Mathf.Min(invSlot.amount, invSlot.item.MaxStackSize);
            target.item = invSlot.item;
            target.amount = moved;
        }
        else if (target.item == invSlot.item && target.amount < target.item.MaxStackSize)
        {
            moved = Mathf.Min(invSlot.amount, target.item.MaxStackSize - target.amount);
            target.amount += moved;
        }

        if (moved > 0)
        {
            inventory.RemoveFromSlot(fromInventorySlot, moved);
            OnChestChanged?.Invoke();
        }
        return moved;
    }

    public void MoveOrSwapChestSlot(int fromIndex, int toIndex)
    {
        EnsureSlotCapacity();
        if (PlayerInventory.TransferBetweenSlots(contents, fromIndex, toIndex))
            OnChestChanged?.Invoke();
    }

    public void SetSlotDirect(int index, ItemDefinition item, int amount)
    {
        PlayerInventory.Slot slot = GetSlot(index);
        if (slot == null) return;
        slot.item = (item != null && amount > 0) ? item : null;
        slot.amount = slot.item != null ? amount : 0;
        OnChestChanged?.Invoke();
    }

    private int ConsumeFromSlot(PlayerInventory.Slot slot, int taken)
    {
        if (taken <= 0) return 0;
        slot.amount -= taken;
        if (slot.amount <= 0)
        {
            slot.item = null;
            slot.amount = 0;
        }
        OnChestChanged?.Invoke();
        return taken;
    }
}
