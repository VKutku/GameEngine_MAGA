using System;
using UnityEngine;
using UnityEngine.InputSystem;

public class EquipmentManager : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private InputActionReference equipSlot1Action; // Rifle
    [SerializeField] private InputActionReference equipSlot2Action; // Pistol
    [SerializeField] private InputActionReference equipSlot3Action; // Melee
    [SerializeField] private InputActionReference equipSlot4Action; // Gadget

    [Header("Holder & Gadget References")]
    [SerializeField] private Transform weaponHolder;
    [SerializeField] private GameObject gadgetObject;

    [Header("Starting Loadout (WeaponData)")]
    [SerializeField] private WeaponData startingRifle;
    [SerializeField] private WeaponData startingPistol;
    [SerializeField] private WeaponData startingMelee;

    // 0 = Empty, 1 = Rifle, 2 = Pistol, 3 = Melee, 4 = Gadget
    private int currentSlot = 0;

    private GameObject rifleInstance;
    private GameObject pistolInstance;
    private GameObject meleeInstance;

    public int CurrentSlot => currentSlot;
    public event Action<int, GameObject> OnSlotChanged;

    private void Awake()
    {
        if (startingRifle != null) EquipLoadoutWeapon(startingRifle);
        if (startingPistol != null) EquipLoadoutWeapon(startingPistol);
        if (startingMelee != null) EquipLoadoutWeapon(startingMelee);
    }

    private void Start()
    {
        ApplyEquipmentState();
    }

    private void OnEnable()
    {
        BindSlotAction(equipSlot1Action, OnEquipSlot1);
        BindSlotAction(equipSlot2Action, OnEquipSlot2);
        BindSlotAction(equipSlot3Action, OnEquipSlot3);
        BindSlotAction(equipSlot4Action, OnEquipSlot4);
    }

    private void OnDisable()
    {
        UnbindSlotAction(equipSlot1Action, OnEquipSlot1);
        UnbindSlotAction(equipSlot2Action, OnEquipSlot2);
        UnbindSlotAction(equipSlot3Action, OnEquipSlot3);
        UnbindSlotAction(equipSlot4Action, OnEquipSlot4);

        // Disable active equipment when player dies or controls are disabled
        DisableAllEquipment();
    }

    private void BindSlotAction(InputActionReference actionRef, Action<InputAction.CallbackContext> callback)
    {
        if (actionRef == null) return;
        actionRef.action.Enable();
        actionRef.action.performed += callback;
    }

    private void UnbindSlotAction(InputActionReference actionRef, Action<InputAction.CallbackContext> callback)
    {
        if (actionRef == null) return;
        actionRef.action.performed -= callback;
        actionRef.action.Disable();
    }

    public void EquipLoadoutWeapon(WeaponData weaponData)
    {
        if (weaponData == null || weaponData.WeaponPrefab == null || weaponHolder == null)
        {
            Debug.LogWarning("[EQUIPMENT] Cannot equip weapon: missing WeaponData, WeaponPrefab, or WeaponHolder.");
            return;
        }

        int targetSlot = GetSlotForCategory(weaponData.Category);
        GameObject oldInstance = GetSlotObject(targetSlot);

        if (oldInstance != null)
        {
            Destroy(oldInstance);
        }

        // Instantiate with worldPositionStays = false to preserve the prefab's local hand offset
        GameObject newInstance = Instantiate(weaponData.WeaponPrefab, weaponHolder, false);
        newInstance.name = weaponData.WeaponName;
        SetSlotObject(targetSlot, newInstance);

        bool shouldBeActive = (currentSlot == targetSlot);
        newInstance.SetActive(shouldBeActive);

        if (shouldBeActive)
        {
            OnSlotChanged?.Invoke(currentSlot, newInstance);
        }

        Debug.Log($"[EQUIPMENT] Loadout slot {targetSlot} set to: {weaponData.WeaponName}");
    }

    private void OnEquipSlot1(InputAction.CallbackContext context) => ToggleSlot(1);
    private void OnEquipSlot2(InputAction.CallbackContext context) => ToggleSlot(2);
    private void OnEquipSlot3(InputAction.CallbackContext context) => ToggleSlot(3);
    private void OnEquipSlot4(InputAction.CallbackContext context) => ToggleSlot(4);

    private void ToggleSlot(int slot)
    {
        if (GetSlotObject(slot) == null) return;

        currentSlot = (currentSlot == slot) ? 0 : slot;
        ApplyEquipmentState();
    }

    private void ApplyEquipmentState()
    {
        // Step 1: Disable all non-active slots first so OnDisable runs before the new slot's OnEnable
        for (int slot = 1; slot <= 4; slot++)
        {
            if (slot == currentSlot) continue;

            GameObject obj = GetSlotObject(slot);
            if (obj != null && obj.activeSelf)
            {
                obj.SetActive(false);
            }
        }

        // Step 2: Enable the newly selected slot
        GameObject activeObj = GetSlotObject(currentSlot);
        if (activeObj != null && !activeObj.activeSelf)
        {
            activeObj.SetActive(true);
        }

        OnSlotChanged?.Invoke(currentSlot, activeObj);
    }

    private void DisableAllEquipment()
    {
        for (int slot = 1; slot <= 4; slot++)
        {
            GameObject obj = GetSlotObject(slot);
            if (obj != null)
            {
                obj.SetActive(false);
            }
        }
    }

    private int GetSlotForCategory(WeaponCategory category)
    {
        return category switch
        {
            WeaponCategory.Rifle => 1,
            WeaponCategory.Pistol => 2,
            WeaponCategory.Melee => 3,
            _ => 0
        };
    }

    private GameObject GetSlotObject(int slot)
    {
        return slot switch
        {
            1 => rifleInstance,
            2 => pistolInstance,
            3 => meleeInstance,
            4 => gadgetObject,
            _ => null
        };
    }

    private void SetSlotObject(int slot, GameObject obj)
    {
        switch (slot)
        {
            case 1: rifleInstance = obj; break;
            case 2: pistolInstance = obj; break;
            case 3: meleeInstance = obj; break;
            case 4: gadgetObject = obj; break;
        }
    }
}