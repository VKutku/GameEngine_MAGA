using UnityEngine;
using UnityEngine.InputSystem;

public class EquipmentManager : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private InputActionReference equipSlot1Action;

    [Header("Equipment References")]
    [SerializeField] private GameObject weaponObject;

    private bool isWeaponEquipped = false;

    private void Start()
    {
        if (weaponObject != null)
        {
            weaponObject.SetActive(false);
            isWeaponEquipped = false;
        }
    }

    private void OnEnable()
    {
        if (equipSlot1Action != null)
        {
            equipSlot1Action.action.Enable();
            equipSlot1Action.action.performed += OnEquipSlot1;
        }
    }

    private void OnDisable()
    {
        if (equipSlot1Action != null)
        {
            equipSlot1Action.action.performed -= OnEquipSlot1;
            equipSlot1Action.action.Disable();
        }
    }

    private void OnEquipSlot1(InputAction.CallbackContext context)
    {
        if (weaponObject == null) return;

        isWeaponEquipped = !isWeaponEquipped;
        weaponObject.SetActive(isWeaponEquipped);
    }
}