using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerInventoryUI : MonoBehaviour
{
    [SerializeField] private Key inventoryKey = Key.I;
    [SerializeField] private Behaviour[] controlsToPause;

    private PlayerInventory inventory;
    private bool inventoryOpen;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
            return;

        if (keyboard[inventoryKey].wasPressedThisFrame)
            SetInventoryOpen(!inventoryOpen);
        else if (inventoryOpen && keyboard.escapeKey.wasPressedThisFrame)
            SetInventoryOpen(false);
    }

    private void SetInventoryOpen(bool open)
    {
        inventoryOpen = open;

        foreach (Behaviour control in controlsToPause)
        {
            if (control != null)
                control.enabled = !open;
        }

        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        
    }

    private void OnGUI()
    {
        if (!inventoryOpen)
            return;

        GUILayout.BeginArea(new Rect(20, 20, 320, Screen.height - 40), GUI.skin.box);
        GUILayout.Label("Inventory");
        GUILayout.Label($"Slots used: {inventory.Slots.Count} / {inventory.Capacity}");

        if (inventory.Slots.Count == 0)
            GUILayout.Label("Inventory is empty.");

        int slotToDrop = -1;

        for (int i = 0; i < inventory.Slots.Count; i++)
        {
            PlayerInventory.Slot slot = inventory.Slots[i];

            GUILayout.BeginHorizontal();
            GUILayout.Label($"{slot.item.ItemName} x {slot.amount}");

            if (GUILayout.Button("Drop 1", GUILayout.Width(75)))
                slotToDrop = i;

            GUILayout.EndHorizontal();
        }

        GUILayout.Label($"{inventoryKey} / Esc — Close");
        GUILayout.EndArea();

        if (slotToDrop >= 0)
            inventory.DropOne(slotToDrop);
    }
}