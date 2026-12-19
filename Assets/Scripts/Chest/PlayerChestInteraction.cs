using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerChestInteraction : MonoBehaviour
{
    [SerializeField, Min(0.1f)] private float interactionDistance = 3f;
    [SerializeField] private Key interactKey = Key.E;

    private PlayerInventory inventory;
    private LootChest[] chests;
    private LootChest nearbyChest;
    private LootChest openChest;
    private int selectedIndex;
    private string message = "";

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    private void Start()
    {
        RefreshChests();
    }

    public void RefreshChests()
    {
        CloseChest();
        chests = FindObjectsByType<LootChest>();
    }

    private void Update()
    {
        nearbyChest = FindNearestChest();

        if (openChest != null && openChest != nearbyChest)
            CloseChest();

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || nearbyChest == null)
            return;

        if (openChest == null)
        {
            if (keyboard[interactKey].wasPressedThisFrame)
            {
                nearbyChest.Open();
                openChest = nearbyChest;
                selectedIndex = 0;
                message = "";
            }

            return;
        }

        if (keyboard.escapeKey.wasPressedThisFrame)
        {
            CloseChest();
            return;
        }

        int count = openChest.Contents.Count;
        if (count == 0)
            return;

        if (keyboard.upArrowKey.wasPressedThisFrame)
            selectedIndex = (selectedIndex + count - 1) % count;

        if (keyboard.downArrowKey.wasPressedThisFrame)
            selectedIndex = (selectedIndex + 1) % count;

        if (keyboard[interactKey].wasPressedThisFrame)
            TakeSelectedItem();
    }

    private LootChest FindNearestChest()
    {
        LootChest nearest = null;
        float bestDistance = interactionDistance * interactionDistance;

        foreach (LootChest chest in chests)
        {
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

    private void TakeSelectedItem()
    {
        string itemName = openChest.Contents[selectedIndex].item.ItemName;
        int taken = openChest.Take(selectedIndex, inventory);

        message = taken > 0 ? $"Picked up {itemName} x {taken}." : "Inventory is full.";
        selectedIndex = Mathf.Clamp(selectedIndex, 0, Mathf.Max(0, openChest.Contents.Count - 1));
    }

    private void CloseChest()
    {
        openChest = null;
        selectedIndex = 0;
        message = "";
    }

    private void OnGUI()
    {
        if (nearbyChest == null)
            return;

        GUILayout.BeginArea(new Rect(20, 20, 320, Screen.height - 40), GUI.skin.box);

        if (openChest == null)
        {
            GUILayout.Label($"{interactKey} — Open chest");
        }
        else
        {
            GUILayout.Label("Chest");

            if (openChest.Contents.Count == 0)
                GUILayout.Label("The chest is empty.");

            for (int i = 0; i < openChest.Contents.Count; i++)
            {
                PlayerInventory.Slot slot = openChest.Contents[i];
                string marker = i == selectedIndex ? "> " : "   ";
                GUILayout.Label($"{marker}{slot.item.ItemName} × {slot.amount}");
            }

            if (openChest.Contents.Count > 0)
                GUILayout.Label($"↑ ↓ Select    {interactKey} — Take");

            GUILayout.Label("Esc — Close");

            if (message.Length > 0)
                GUILayout.Label(message);
        }

        GUILayout.EndArea();
    }
}