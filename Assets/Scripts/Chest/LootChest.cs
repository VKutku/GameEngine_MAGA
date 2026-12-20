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
    [SerializeField, Min(1)] private int minNormalItems = 3;
    [SerializeField, Min(1)] private int maxNormalItems = 5;
    [SerializeField, Range(0f, 100f)] private float commonChance = 60f;
    [SerializeField, Range(0f, 100f)] private float rareChance = 27f;
    [SerializeField, Range(0f, 100f)] private float epicChance = 10f;
    [SerializeField, Range(0f, 100f)] private float legendaryChance = 3f;

    [Header("Military Chest Settings")]
    [SerializeField, Range(0, 3)] private int militaryWeaponsToDrop = 1;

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
        foreach (ItemDefinition item in lootDatabase.GetItemsByCategory(ItemCategory.Medical))
            AddItemToContents(item);
    }

    private void PopulateMilitaryChest()
    {
        foreach (ItemDefinition ammo in lootDatabase.GetItemsByCategory(ItemCategory.MilitaryAmmo))
            AddItemToContents(ammo);

        List<ItemDefinition> weapons = lootDatabase.GetItemsByCategory(ItemCategory.MilitaryWeapon);
        int count = Mathf.Min(militaryWeaponsToDrop, weapons.Count);
        for (int i = 0; i < count; i++)
        {
            int pick = UnityEngine.Random.Range(0, weapons.Count);
            AddItemToContents(weapons[pick]);
            weapons.RemoveAt(pick);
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

            ItemDefinition chosen = pool[UnityEngine.Random.Range(0, pool.Count)];
            for (int attempt = 0; attempt < 8 && picked.Contains(chosen); attempt++)
                chosen = pool[UnityEngine.Random.Range(0, pool.Count)];

            picked.Add(chosen);
            AddItemToContents(chosen);
        }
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
