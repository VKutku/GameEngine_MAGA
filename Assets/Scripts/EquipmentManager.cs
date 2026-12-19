using UnityEngine;
using UnityEngine.InputSystem;

public class EquipmentManager : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private InputActionReference equipSlot1Action;
    [SerializeField] private InputActionReference equipSlot2Action;

    [Header("Equipment References")]
    [SerializeField] private GameObject weaponObject;
    [SerializeField] private GameObject grapplingHookObject;

    // 0 = Boş, 1 = Weapon, 2 = Grappling Hook
    private int currentSlot = 0;

    private void Start()
    {
        ApplyEquipmentState();
    }

    private void OnEnable()
    {
        if (equipSlot1Action != null)
        {
            equipSlot1Action.action.Enable();
            equipSlot1Action.action.performed += OnEquipSlot1;
        }

        if (equipSlot2Action != null)
        {
            equipSlot2Action.action.Enable();
            equipSlot2Action.action.performed += OnEquipSlot2;
        }
    }

    private void OnDisable()
    {
        if (equipSlot1Action != null)
        {
            equipSlot1Action.action.performed -= OnEquipSlot1;
            equipSlot1Action.action.Disable();
        }

        if (equipSlot2Action != null)
        {
            equipSlot2Action.action.performed -= OnEquipSlot2;
            equipSlot2Action.action.Disable();
        }
    }

    private void OnEquipSlot1(InputAction.CallbackContext context)
    {
        ToggleSlot(1);
    }

    private void OnEquipSlot2(InputAction.CallbackContext context)
    {
        ToggleSlot(2);
    }

    private void ToggleSlot(int slot)
    {
        // Zaten seçili olan slota tekrar basılırsa eli boşalt (0), değilse yeni slota geç.
        currentSlot = (currentSlot == slot) ? 0 : slot;
        ApplyEquipmentState();
    }

    private void ApplyEquipmentState()
    {
        if (weaponObject != null)
            weaponObject.SetActive(currentSlot == 1);

        if (grapplingHookObject != null)
            grapplingHookObject.SetActive(currentSlot == 2);
    }
}