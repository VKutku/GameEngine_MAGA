using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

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
    [SerializeField, Min(1)] private int maxStackSize = 20;
    [SerializeField] private List<DropAmount> dropAmounts = new List<DropAmount>();

    public string ItemName => itemName;
    public int MaxStackSize => maxStackSize;
    [SerializeField, Min(0)] private int value = 0;
    public int Value => value; // Uyarının Kaldırılması için eklendi sonrasında silinecek unutma!!!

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