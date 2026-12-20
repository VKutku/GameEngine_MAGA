using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerChestInteraction : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private Key interactKey = Key.E;

    private PlayerInventoryUI inventoryUI;
    private LootChest[] chests;
    private LootChest nearbyChest;

    private void Awake()
    {
        inventoryUI = GetComponent<PlayerInventoryUI>();
        if (inventoryUI == null)
            inventoryUI = gameObject.AddComponent<PlayerInventoryUI>();
    }

    private void Start()
    {
        RefreshChests();
    }

    public void RefreshChests()
    {
        if (inventoryUI != null && inventoryUI.OpenChestRef != null)
            inventoryUI.CloseAll();

        chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
    }

    private void Update()
    {
        nearbyChest = FindNearestChest();

        if (inventoryUI == null)
            return;

        if (inventoryUI.OpenChestRef != null && inventoryUI.OpenChestRef != nearbyChest)
            inventoryUI.CloseAll();

        inventoryUI.SetChestPrompt(nearbyChest, interactKey);

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[interactKey].wasPressedThisFrame)
        {
            if (inventoryUI.OpenChestRef != null)
            {
                inventoryUI.CloseAll();
            }
            else if (!inventoryUI.IsOpen && nearbyChest != null)
            {
                inventoryUI.OpenChest(nearbyChest);
            }
        }
    }

    private LootChest FindNearestChest()
    {
        if (chests == null || chests.Length == 0)
            return null;

        LootChest nearest = null;
        float bestDistance = interactionDistance * interactionDistance;

        for (int i = 0; i < chests.Length; i++)
        {
            LootChest chest = chests[i];
            if (chest == null || !chest.isActiveAndEnabled)
                continue;

            float distance = (chest.transform.position - transform.position).sqrMagnitude;
            if (distance > bestDistance)
                continue;

            nearest = chest;
            bestDistance = distance;
        }

        return nearest;
    }
}
