using System.Collections.Generic;
using LowPolyMapGen;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(PlayerInventory))]
public class PlayerInventoryUI : MonoBehaviour
{
    [SerializeField] private Key inventoryKey = Key.I;
    [SerializeField] private Key extractKey = Key.E;
    [SerializeField] private LootDatabase lootDatabase;
    [SerializeField] private Sprite frameSprite;
    [SerializeField] private Sprite slotSprite;
    [SerializeField] private Sprite hoverSprite;
    [SerializeField] private Sprite rarityBorderSprite;
    [SerializeField] private Behaviour[] controlsToPause;

    private PlayerInventory inventory;
    private EquipmentManager equipmentManager;
    private PlayerHealth playerHealth;
    private PlayerMovement playerMovement;
    private RaidTimer raidTimer;
    private FirearmWeapon boundFirearm;
    private LootChest openChest;
    private bool isOpen;
    private bool isRaidEnded;
    private int relockCursorFrames;

    private Canvas uiCanvas;
    private GameObject backdrop;
    private GameObject chestSection;
    private TextMeshProUGUI chestTitleText;
    private TextMeshProUGUI inventoryValueText;
    private GameObject promptObj;
    private TextMeshProUGUI promptText;

    private GameObject timerPanel;
    private TextMeshProUGUI timerText;
    private GameObject resultOverlay;
    private TextMeshProUGUI resultTitleText;
    private TextMeshProUGUI resultReasonText;
    private TextMeshProUGUI resultValueText;
    private TextMeshProUGUI resultButtonText;

    private GameObject vitalsPanel;
    private RectTransform hpFillRect;
    private Image hpFillImage;
    private TextMeshProUGUI hpValueText;
    private RectTransform staminaFillRect;
    private Image staminaFillImage;
    private TextMeshProUGUI staminaValueText;

    private GameObject hotbarObj;
    private CanvasGroup hotbarCanvasGroup;
    private readonly InventorySlotUI[] hotbarSlots = new InventorySlotUI[5];
    private readonly Image[] hotbarIcons = new Image[5];
    private readonly Image[] hotbarActiveFrames = new Image[5];
    private readonly TextMeshProUGUI[] hotbarNames = new TextMeshProUGUI[5];
    private readonly TextMeshProUGUI[] hotbarKeys = new TextMeshProUGUI[5];

    private GameObject ammoPanel;
    private TextMeshProUGUI ammoCountText;
    private TextMeshProUGUI ammoStatusText;

    private Sprite rifleIcon;
    private Sprite shotgunIcon;
    private Sprite sniperIcon;
    private Sprite pistolIcon;
    private Sprite meleeIcon;
    private Sprite hookIcon;

    private GameObject hoverLabel;
    private RectTransform hoverRect;
    private TextMeshProUGUI hoverText;
    private TextMeshProUGUI hoverValueText;

    private GameObject dragGhost;
    private RectTransform dragGhostRect;
    private Image dragGhostIcon;

    private readonly List<InventorySlotUI> invSlots = new List<InventorySlotUI>();
    private readonly List<InventorySlotUI> chestSlots = new List<InventorySlotUI>();
    private readonly List<Behaviour> pausedControls = new List<Behaviour>();
    private readonly Dictionary<WeaponData, ItemDefinition> weaponItemCache = new Dictionary<WeaponData, ItemDefinition>();
    private InventorySlotUI draggingSlot;

    public bool IsOpen => isOpen;
    public LootChest OpenChestRef => openChest;

    private void Awake()
    {
        inventory = GetComponent<PlayerInventory>();
        equipmentManager = GetComponentInChildren<EquipmentManager>(true);
        playerHealth = GetComponent<PlayerHealth>();
        playerMovement = GetComponent<PlayerMovement>();
        raidTimer = GetComponent<RaidTimer>();
        if (raidTimer == null) raidTimer = FindAnyObjectByType<RaidTimer>();
        if (raidTimer == null) raidTimer = gameObject.AddComponent<RaidTimer>();
        inventory.EnsureGridCapacity();
        LoadSprites();
        EnsureEventSystem();
        BuildUI();
    }

    private void Start()
    {
        ResolveLootDatabase();
        BindActiveFirearm();
        RefreshHotbar();
        RefreshAmmo();
        RefreshVitals();
        RefreshTimer();
    }

    private void LoadSprites()
    {
        if (frameSprite == null) frameSprite = Resources.Load<Sprite>("UI/UI_InventoryFrame");
        if (slotSprite == null) slotSprite = Resources.Load<Sprite>("UI/UI_SlotHole");
        if (hoverSprite == null) hoverSprite = Resources.Load<Sprite>("UI/UI_SlotHover");
        if (rarityBorderSprite == null) rarityBorderSprite = Resources.Load<Sprite>("UI/UI_RarityBorder");
        rifleIcon = Resources.Load<Sprite>("UI/Icon_Equip_Rifle");
        shotgunIcon = Resources.Load<Sprite>("UI/Icon_Equip_Shotgun");
        sniperIcon = Resources.Load<Sprite>("UI/Icon_Equip_Sniper");
        pistolIcon = Resources.Load<Sprite>("UI/Icon_Equip_Pistol");
        meleeIcon = Resources.Load<Sprite>("UI/Icon_Equip_Melee");
        hookIcon = Resources.Load<Sprite>("UI/Icon_Equip_Hook");
    }

    private void ResolveLootDatabase()
    {
        if (lootDatabase != null) return;
        LootChest[] chests = FindObjectsByType<LootChest>(FindObjectsSortMode.None);
        for (int i = 0; i < chests.Length; i++)
        {
            if (chests[i] != null && chests[i].Database != null)
            {
                lootDatabase = chests[i].Database;
                return;
            }
        }
    }

    private void OnEnable()
    {
        if (inventory != null) inventory.OnInventoryChanged += HandleInventoryChanged;
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged += HandleHealthChanged;
            playerHealth.OnPlayerDied += HandlePlayerDied;
        }
        if (raidTimer != null)
        {
            raidTimer.OnTimerUpdated += HandleTimerUpdated;
            raidTimer.OnTimeUp += HandleTimeUp;
        }
        if (equipmentManager != null)
        {
            equipmentManager.OnSlotChanged += HandleEquipmentChanged;
            equipmentManager.OnLoadoutChanged += HandleLoadoutChanged;
        }
    }

    private void OnDisable()
    {
        if (inventory != null) inventory.OnInventoryChanged -= HandleInventoryChanged;
        if (playerHealth != null)
        {
            playerHealth.OnHealthChanged -= HandleHealthChanged;
            playerHealth.OnPlayerDied -= HandlePlayerDied;
        }
        if (raidTimer != null)
        {
            raidTimer.OnTimerUpdated -= HandleTimerUpdated;
            raidTimer.OnTimeUp -= HandleTimeUp;
        }
        if (equipmentManager != null)
        {
            equipmentManager.OnSlotChanged -= HandleEquipmentChanged;
            equipmentManager.OnLoadoutChanged -= HandleLoadoutChanged;
        }
        UnbindActiveFirearm();
        if (openChest != null) openChest.OnChestChanged -= RefreshChest;
        if (isOpen) CloseAll();
    }

    private void OnDestroy()
    {
        if (uiCanvas != null) Destroy(uiCanvas.gameObject);
    }

    private void Update()
    {
        if (isRaidEnded) return;

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb[inventoryKey].wasPressedThisFrame)
        {
            if (isOpen) CloseAll();
            else OpenInventoryOnly();
        }
        else if (isOpen && kb.escapeKey.wasPressedThisFrame)
        {
            CloseAll();
        }
        else if (!isOpen && kb.digit5Key.wasPressedThisFrame)
        {
            UseMedicalSlot();
        }

        ExtractionPoint activeExtract = ExtractionPoint.ActivePoint;
        if (!isOpen && activeExtract != null)
        {
            promptObj.SetActive(true);
            promptText.text = $"[{extractKey}]  EXTRACT";
            promptText.color = new Color(0.24f, 0.94f, 0.46f);

            if (kb[extractKey].wasPressedThisFrame)
            {
                ShowResultScreen(true, activeExtract.PointName.ToUpperInvariant());
                return;
            }
        }
        else if (!isOpen && promptObj.activeSelf && promptText.text.Contains("EXTRACT"))
        {
            promptObj.SetActive(false);
        }

        if (hoverLabel.activeSelf && Mouse.current != null)
            hoverRect.position = Mouse.current.position.ReadValue() + new Vector2(14f, -14f);

        if (!isOpen && playerMovement != null)
            UpdateStaminaBar();

        if (!isOpen && !isRaidEnded)
        {
            if (relockCursorFrames > 0)
            {
                relockCursorFrames--;
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
            else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }
    }

    public void SetChestPrompt(LootChest nearbyChest, Key interactKey)
    {
        if (!isOpen && !isRaidEnded && ExtractionPoint.ActivePoint != null)
            return;

        bool show = !isOpen && !isRaidEnded && nearbyChest != null;
        promptObj.SetActive(show);
        if (show)
        {
            promptText.text = $"[{interactKey}]  {nearbyChest.ChestTitle}";
            promptText.color = Color.white;
        }
    }

    public void OpenChest(LootChest chest)
    {
        if (chest == null || isRaidEnded) return;
        if (openChest != null) openChest.OnChestChanged -= RefreshChest;

        openChest = chest;
        if (lootDatabase == null && chest.Database != null) lootDatabase = chest.Database;
        openChest.Open();
        openChest.OnChestChanged += RefreshChest;

        SetOpenState(true, true);
        RefreshAll();
    }

    public void OpenInventoryOnly()
    {
        if (openChest != null) openChest.OnChestChanged -= RefreshChest;
        openChest = null;
        SetOpenState(true, false);
        RefreshAll();
    }

    public void CloseAll()
    {
        if (openChest != null) openChest.OnChestChanged -= RefreshChest;
        openChest = null;
        EndDrag();
        HideHoverLabel();
        SetOpenState(false, false);
    }

    private void SetOpenState(bool open, bool showChest)
    {
        isOpen = open;
        backdrop.SetActive(open);
        chestSection.SetActive(open && showChest);
        if (vitalsPanel != null) vitalsPanel.SetActive(!open);
        if (hotbarCanvasGroup != null) hotbarCanvasGroup.blocksRaycasts = open;
        if (open) promptObj.SetActive(false);

        if (open) PauseControls();
        else ResumeControls();

        RefreshHotbar();
        RefreshAmmo();
        RefreshVitals();

        Cursor.lockState = open ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = open;
        relockCursorFrames = open ? 0 : 2;
        if (!open && EventSystem.current != null)
            EventSystem.current.SetSelectedGameObject(null);
    }

    private void HandleTimerUpdated(float remaining) => RefreshTimer();

    private void RefreshTimer()
    {
        if (timerText == null || raidTimer == null) return;

        timerText.text = raidTimer.GetFormattedTime();
        float rem = raidTimer.RemainingSeconds;
        if (rem <= 15f)
            timerText.color = new Color(0.96f, 0.24f, 0.24f);
        else if (rem <= raidTimer.WarningThresholdSeconds)
            timerText.color = new Color(0.98f, 0.80f, 0.16f);
        else
            timerText.color = Color.white;
    }

    private void HandleTimeUp() => ShowResultScreen(false, "TIME'S UP");

    private void HandlePlayerDied() => ShowResultScreen(false, "YOU DIED");

    private void ShowResultScreen(bool won, string reason)
    {
        if (isRaidEnded) return;
        isRaidEnded = true;

        if (raidTimer != null) raidTimer.PauseTimer();
        if (isOpen) CloseAll();
        if (promptObj != null) promptObj.SetActive(false);
        if (vitalsPanel != null) vitalsPanel.SetActive(false);
        if (ammoPanel != null) ammoPanel.SetActive(false);

        PauseControls();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        int totalValue = inventory != null ? inventory.GetTotalValue() : 0;

        if (resultTitleText != null)
        {
            resultTitleText.text = won ? "YOU WON" : "YOU LOST";
            resultTitleText.color = won ? new Color(0.24f, 0.94f, 0.46f) : new Color(0.96f, 0.28f, 0.28f);
        }

        if (resultReasonText != null)
            resultReasonText.text = reason;

        if (resultValueText != null)
        {
            resultValueText.text = won
                ? $"EARNED LOOT: ${totalValue:N0}"
                : $"LOST LOOT: ${totalValue:N0}";
            resultValueText.color = won ? new Color(0.98f, 0.80f, 0.16f) : new Color(0.75f, 0.80f, 0.86f);
        }

        if (resultButtonText != null)
            resultButtonText.text = won ? "PLAY AGAIN" : "RESTART";

        if (resultOverlay != null)
            resultOverlay.SetActive(true);
    }

    private void OnRestartClicked()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    private void OnMainMenuClicked()
    {
        if (Application.CanStreamedLevelBeLoaded("MainMenu"))
            SceneManager.LoadScene("MainMenu");
        else
            SceneManager.LoadScene(0);
    }

    private void HandleHealthChanged(float current, float max) => UpdateHealthBar(current, max);

    private void RefreshVitals()
    {
        if (playerHealth != null)
            UpdateHealthBar(playerHealth.CurrentHealth, playerHealth.MaxHealth);
        if (playerMovement != null)
            UpdateStaminaBar();
    }

    private void UpdateHealthBar(float current, float max)
    {
        if (hpFillRect == null) return;
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        hpFillRect.anchorMax = new Vector2(ratio, 1f);
        hpFillImage.color = ratio <= 0.30f ? new Color(0.96f, 0.16f, 0.18f) : new Color(0.84f, 0.24f, 0.26f);
        hpValueText.text = $"{Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
    }

    private void UpdateStaminaBar()
    {
        if (staminaFillRect == null || playerMovement == null) return;
        if (playerMovement.HasInfiniteStamina)
        {
            staminaFillRect.anchorMax = Vector2.one;
            staminaFillImage.color = new Color(0.24f, 0.94f, 0.46f);
            staminaValueText.text = $"INF ({Mathf.CeilToInt(playerMovement.InfiniteStaminaRemaining)}s)";
            return;
        }
        float max = playerMovement.MaxStamina;
        float current = playerMovement.CurrentStamina;
        float ratio = max > 0f ? Mathf.Clamp01(current / max) : 0f;
        staminaFillRect.anchorMax = new Vector2(ratio, 1f);
        staminaFillImage.color = playerMovement.IsExhausted ? new Color(0.92f, 0.56f, 0.20f) : new Color(0.28f, 0.78f, 0.96f);
        staminaValueText.text = $"{Mathf.RoundToInt(current)}";
    }

    private void UseMedicalSlot()
    {
        if (inventory == null) return;
        PlayerInventory.Slot med = inventory.MedicalSlot;
        if (med == null || med.IsEmpty || med.item.Category != ItemCategory.Medical) return;

        float heal = med.item.HealAmount;
        float stamDur = med.item.InfiniteStaminaDuration;
        if (heal <= 0f && stamDur <= 0f)
        {
            string lower = med.item.ItemName.ToLowerInvariant();
            if (lower.Contains("adrenaline")) stamDur = 10f;
            else if (lower.Contains("first aid")) heal = 70f;
            else heal = 20f;
        }

        bool used = false;
        if (heal > 0f && playerHealth != null && playerHealth.Heal(heal))
            used = true;

        if (stamDur > 0f && playerMovement != null)
        {
            playerMovement.ActivateInfiniteStamina(stamDur);
            used = true;
        }

        if (used)
        {
            inventory.ConsumeOneFromMedicalSlot();
            RefreshHotbar();
            RefreshVitals();
        }
    }

    private void HandleInventoryChanged()
    {
        RefreshInventory();
        RefreshHotbar();
        RefreshAmmo();
    }

    private void HandleEquipmentChanged(int slot, GameObject obj)
    {
        BindActiveFirearm();
        RefreshHotbar();
        RefreshAmmo();
    }

    private void HandleLoadoutChanged()
    {
        BindActiveFirearm();
        RefreshHotbar();
        RefreshAmmo();
    }

    private void BindActiveFirearm()
    {
        UnbindActiveFirearm();
        if (equipmentManager == null) return;

        GameObject activeObj = equipmentManager.GetActiveSlotObject();
        if (activeObj == null) return;

        boundFirearm = activeObj.GetComponentInChildren<FirearmWeapon>(true);
        if (boundFirearm != null)
            boundFirearm.OnAmmoChanged += HandleAmmoChanged;
    }

    private void UnbindActiveFirearm()
    {
        if (boundFirearm != null)
        {
            boundFirearm.OnAmmoChanged -= HandleAmmoChanged;
            boundFirearm = null;
        }
    }

    private void HandleAmmoChanged(int mag, int reserve) => RefreshAmmo();

    private void RefreshAmmo()
    {
        if (ammoPanel == null) return;

        bool show = !isOpen && boundFirearm != null && boundFirearm.Data != null;
        ammoPanel.SetActive(show);
        if (!show) return;

        int mag = boundFirearm.CurrentAmmo;
        int reserve = boundFirearm.GetReserveAmmo();
        string reserveStr = reserve < 0 ? "INF" : reserve.ToString();

        ammoCountText.text = $"{mag} / {reserveStr}";
        ammoCountText.color = mag == 0 ? new Color(0.95f, 0.30f, 0.28f) : Color.white;
        ammoStatusText.text = boundFirearm.Data.WeaponName.ToUpperInvariant();
        ammoStatusText.color = new Color(0.75f, 0.82f, 0.90f);
    }

    private void RefreshAll()
    {
        RefreshInventory();
        RefreshChest();
        RefreshHotbar();
    }

    private void RefreshInventory()
    {
        for (int i = 0; i < invSlots.Count; i++)
        {
            PlayerInventory.Slot s = inventory.GetSlot(i);
            invSlots[i].SetSlotData(s?.item, s != null ? s.amount : 0);
        }

        if (inventoryValueText != null)
            inventoryValueText.text = $"VALUE: ${inventory.GetTotalValue():N0}";
    }

    private void RefreshChest()
    {
        if (openChest == null) return;
        chestTitleText.text = openChest.ChestTitle.ToUpperInvariant();
        for (int i = 0; i < chestSlots.Count; i++)
        {
            PlayerInventory.Slot s = openChest.GetSlot(i);
            chestSlots[i].SetSlotData(s?.item, s != null ? s.amount : 0);
        }
    }

    private void RefreshHotbar()
    {
        if (hotbarObj == null) return;

        int active = equipmentManager != null ? equipmentManager.CurrentSlot : 0;
        for (int i = 0; i < 4; i++)
        {
            int slot = i + 1;
            bool hasItem = equipmentManager != null && equipmentManager.HasSlotItem(slot);
            bool selected = !isOpen && active == slot;

            hotbarActiveFrames[i].enabled = selected;
            hotbarKeys[i].color = selected ? new Color(0.98f, 0.80f, 0.16f) : new Color(0.70f, 0.76f, 0.84f);
            hotbarNames[i].text = hasItem ? FormatShortSlotName(slot, equipmentManager.GetSlotName(slot)) : string.Empty;

            if (slot <= 3 && hotbarSlots[i] != null)
            {
                WeaponData data = equipmentManager != null ? equipmentManager.GetSlotWeaponData(slot) : null;
                ItemDefinition item = data != null ? GetOrCreateItemForWeapon(data) : null;
                hotbarSlots[i].SetSlotData(item, item != null ? 1 : 0);
                if (item != null && item.Icon == null)
                {
                    hotbarIcons[i].sprite = GetEquipmentIconForWeapon(data);
                    hotbarIcons[i].color = Color.white;
                }
            }
            else
            {
                hotbarIcons[i].enabled = hasItem && hookIcon != null;
                hotbarIcons[i].sprite = hookIcon;
                hotbarIcons[i].color = Color.white;
            }
        }

        if (hotbarSlots[4] != null && inventory != null)
        {
            PlayerInventory.Slot med = inventory.MedicalSlot;
            bool hasMed = med != null && !med.IsEmpty;
            hotbarSlots[4].SetSlotData(hasMed ? med.item : null, hasMed ? med.amount : 0);
            hotbarActiveFrames[4].enabled = false;
            hotbarKeys[4].color = hasMed ? new Color(0.24f, 0.94f, 0.46f) : new Color(0.70f, 0.76f, 0.84f);
            hotbarNames[4].text = hasMed ? string.Empty : "MED";
        }
    }

    private ItemDefinition GetOrCreateItemForWeapon(WeaponData data)
    {
        if (data == null) return null;
        if (weaponItemCache.TryGetValue(data, out ItemDefinition cached) && cached != null)
            return cached;

        ResolveLootDatabase();
        ItemDefinition found = lootDatabase != null ? lootDatabase.FindByWeapon(data) : null;

        if (found == null)
        {
            ItemDefinition[] loaded = Resources.FindObjectsOfTypeAll<ItemDefinition>();
            for (int i = 0; i < loaded.Length; i++)
            {
                if (loaded[i] != null && loaded[i].LinkedWeapon == data)
                {
                    found = loaded[i];
                    break;
                }
            }
        }

        if (found == null)
            found = ItemDefinition.CreateRuntimeWeaponItem(data, GetEquipmentIconForWeapon(data));

        weaponItemCache[data] = found;
        return found;
    }

    private Sprite GetEquipmentIconForWeapon(WeaponData data)
    {
        if (data == null) return rifleIcon;
        if (data.Category == WeaponCategory.Melee) return meleeIcon;
        if (data.Category == WeaponCategory.Pistol) return pistolIcon;

        string name = data.WeaponName.ToLowerInvariant();
        if (name.Contains("shotgun")) return shotgunIcon;
        if (name.Contains("sniper")) return sniperIcon;
        return rifleIcon;
    }

    private static string FormatShortSlotName(int slot, string raw)
    {
        if (slot == 4) return "HOOK";
        if (string.IsNullOrEmpty(raw)) return string.Empty;
        return raw.Length > 10 ? raw.Substring(0, 10) : raw;
    }

    public void BeginDrag(InventorySlotUI source, PointerEventData eventData)
    {
        if (source == null || source.IsEmpty) return;
        if (source.ContainerType == SlotContainerType.Equipment && source.SlotIndex >= 3) return;

        draggingSlot = source;
        HideHoverLabel();
        dragGhost.SetActive(true);
        Sprite icon = source.CurrentItem.Icon;
        if (icon == null && source.CurrentItem.LinkedWeapon != null)
            icon = GetEquipmentIconForWeapon(source.CurrentItem.LinkedWeapon);
        dragGhostIcon.sprite = icon;
        dragGhostIcon.color = icon != null ? Color.white : GetRarityColor(source.CurrentItem.Rarity);
        dragGhostRect.position = eventData.position;
    }

    public void UpdateDrag(PointerEventData eventData)
    {
        if (draggingSlot != null) dragGhostRect.position = eventData.position;
    }

    public void EndDrag()
    {
        draggingSlot = null;
        if (dragGhost != null) dragGhost.SetActive(false);
    }

    public void HandleDropOnSlot(InventorySlotUI target)
    {
        if (draggingSlot == null || target == null || draggingSlot == target) return;

        SlotContainerType fromType = draggingSlot.ContainerType;
        SlotContainerType toType = target.ContainerType;

        if (fromType == SlotContainerType.Chest && toType == SlotContainerType.Inventory)
            openChest?.TakeToSlot(draggingSlot.SlotIndex, inventory, target.SlotIndex);
        else if (fromType == SlotContainerType.Inventory && toType == SlotContainerType.Inventory)
            inventory.MoveOrSwapSlot(draggingSlot.SlotIndex, target.SlotIndex);
        else if (fromType == SlotContainerType.Inventory && toType == SlotContainerType.Chest)
            openChest?.PutFromInventory(target.SlotIndex, inventory, draggingSlot.SlotIndex);
        else if (fromType == SlotContainerType.Chest && toType == SlotContainerType.Chest)
            openChest?.MoveOrSwapChestSlot(draggingSlot.SlotIndex, target.SlotIndex);
        else if (fromType == SlotContainerType.Inventory && toType == SlotContainerType.Equipment)
            EquipFromInventory(draggingSlot.SlotIndex, target.SlotIndex + 1);
        else if (fromType == SlotContainerType.Chest && toType == SlotContainerType.Equipment)
            EquipFromChest(draggingSlot.SlotIndex, target.SlotIndex + 1);
        else if (fromType == SlotContainerType.Equipment && toType == SlotContainerType.Inventory)
            UnequipToInventory(draggingSlot.SlotIndex + 1, target.SlotIndex);
        else if (fromType == SlotContainerType.Equipment && toType == SlotContainerType.Chest)
            UnequipToChest(draggingSlot.SlotIndex + 1, target.SlotIndex);
        else if (fromType == SlotContainerType.Inventory && toType == SlotContainerType.MedicalSlot)
            inventory.EquipMedicalFromInventory(draggingSlot.SlotIndex);
        else if (fromType == SlotContainerType.Chest && toType == SlotContainerType.MedicalSlot)
            EquipMedicalFromChest(draggingSlot.SlotIndex);
        else if (fromType == SlotContainerType.MedicalSlot && toType == SlotContainerType.Inventory)
            inventory.UnequipMedicalToInventory(target.SlotIndex);
        else if (fromType == SlotContainerType.MedicalSlot && toType == SlotContainerType.Chest)
            UnequipMedicalToChest(target.SlotIndex);

        EndDrag();
        RefreshAll();
    }

    private void EquipMedicalFromChest(int chestIndex)
    {
        if (openChest == null || inventory == null) return;
        PlayerInventory.Slot src = openChest.GetSlot(chestIndex);
        if (src == null || src.IsEmpty || src.item.Category != ItemCategory.Medical) return;

        PlayerInventory.Slot med = inventory.MedicalSlot;
        if (med.IsEmpty)
        {
            inventory.SetMedicalSlotDirect(src.item, src.amount);
            openChest.SetSlotDirect(chestIndex, null, 0);
        }
        else if (med.item == src.item && med.amount < med.item.MaxStackSize)
        {
            int moved = Mathf.Min(src.amount, med.item.MaxStackSize - med.amount);
            inventory.SetMedicalSlotDirect(med.item, med.amount + moved);
            openChest.SetSlotDirect(chestIndex, src.amount - moved > 0 ? src.item : null, src.amount - moved);
        }
        else
        {
            ItemDefinition oldItem = med.item;
            int oldAmt = med.amount;
            inventory.SetMedicalSlotDirect(src.item, src.amount);
            openChest.SetSlotDirect(chestIndex, oldItem, oldAmt);
        }
    }

    private void UnequipMedicalToChest(int targetChestIndex)
    {
        if (openChest == null || inventory == null) return;
        PlayerInventory.Slot med = inventory.MedicalSlot;
        if (med == null || med.IsEmpty) return;

        PlayerInventory.Slot dst = openChest.GetSlot(targetChestIndex);
        if (dst == null) return;

        if (dst.IsEmpty)
        {
            openChest.SetSlotDirect(targetChestIndex, med.item, med.amount);
            inventory.SetMedicalSlotDirect(null, 0);
        }
        else if (dst.item == med.item && dst.amount < dst.item.MaxStackSize)
        {
            int moved = Mathf.Min(med.amount, dst.item.MaxStackSize - dst.amount);
            openChest.SetSlotDirect(targetChestIndex, dst.item, dst.amount + moved);
            inventory.SetMedicalSlotDirect(med.amount - moved > 0 ? med.item : null, med.amount - moved);
        }
        else if (dst.item.Category == ItemCategory.Medical)
        {
            ItemDefinition oldItem = dst.item;
            int oldAmt = dst.amount;
            openChest.SetSlotDirect(targetChestIndex, med.item, med.amount);
            inventory.SetMedicalSlotDirect(oldItem, oldAmt);
        }
    }

    private void EquipFromInventory(int invIndex, int targetEquipSlot)
    {
        if (equipmentManager == null || targetEquipSlot < 1 || targetEquipSlot > 3) return;
        PlayerInventory.Slot src = inventory.GetSlot(invIndex);
        if (src == null || src.IsEmpty || src.item.LinkedWeapon == null) return;

        WeaponData newWeapon = src.item.LinkedWeapon;
        if (equipmentManager.GetSlotForWeapon(newWeapon) != targetEquipSlot) return;

        weaponItemCache[newWeapon] = src.item;
        WeaponData oldWeapon = equipmentManager.GetSlotWeaponData(targetEquipSlot);
        ItemDefinition oldItem = oldWeapon != null ? GetOrCreateItemForWeapon(oldWeapon) : null;

        equipmentManager.EquipLoadoutWeapon(newWeapon);
        if (isOpen)
        {
            PauseAll<FirearmWeapon>();
            PauseAll<MeleeWeapon>();
        }
        inventory.SetSlotDirect(invIndex, oldItem, oldItem != null ? 1 : 0);
    }

    private void EquipFromChest(int chestIndex, int targetEquipSlot)
    {
        if (equipmentManager == null || openChest == null || targetEquipSlot < 1 || targetEquipSlot > 3) return;
        PlayerInventory.Slot src = openChest.GetSlot(chestIndex);
        if (src == null || src.IsEmpty || src.item.LinkedWeapon == null) return;

        WeaponData newWeapon = src.item.LinkedWeapon;
        if (equipmentManager.GetSlotForWeapon(newWeapon) != targetEquipSlot) return;

        weaponItemCache[newWeapon] = src.item;
        WeaponData oldWeapon = equipmentManager.GetSlotWeaponData(targetEquipSlot);
        ItemDefinition oldItem = oldWeapon != null ? GetOrCreateItemForWeapon(oldWeapon) : null;

        equipmentManager.EquipLoadoutWeapon(newWeapon);
        if (isOpen)
        {
            PauseAll<FirearmWeapon>();
            PauseAll<MeleeWeapon>();
        }
        openChest.SetSlotDirect(chestIndex, oldItem, oldItem != null ? 1 : 0);
    }

    private void UnequipToInventory(int equipSlot, int targetInvIndex)
    {
        if (equipmentManager == null || equipSlot < 1 || equipSlot > 3) return;
        WeaponData currentWeapon = equipmentManager.GetSlotWeaponData(equipSlot);
        if (currentWeapon == null) return;

        PlayerInventory.Slot dst = inventory.GetSlot(targetInvIndex);
        if (dst == null) return;

        if (!dst.IsEmpty)
        {
            if (dst.item.LinkedWeapon != null && equipmentManager.GetSlotForWeapon(dst.item.LinkedWeapon) == equipSlot)
                EquipFromInventory(targetInvIndex, equipSlot);
            return;
        }

        ItemDefinition currentItem = GetOrCreateItemForWeapon(currentWeapon);
        equipmentManager.UnequipSlot(equipSlot);
        inventory.SetSlotDirect(targetInvIndex, currentItem, 1);
    }

    private void UnequipToChest(int equipSlot, int targetChestIndex)
    {
        if (equipmentManager == null || openChest == null || equipSlot < 1 || equipSlot > 3) return;
        WeaponData currentWeapon = equipmentManager.GetSlotWeaponData(equipSlot);
        if (currentWeapon == null) return;

        PlayerInventory.Slot dst = openChest.GetSlot(targetChestIndex);
        if (dst == null) return;

        if (!dst.IsEmpty)
        {
            if (dst.item.LinkedWeapon != null && equipmentManager.GetSlotForWeapon(dst.item.LinkedWeapon) == equipSlot)
                EquipFromChest(targetChestIndex, equipSlot);
            return;
        }

        ItemDefinition currentItem = GetOrCreateItemForWeapon(currentWeapon);
        equipmentManager.UnequipSlot(equipSlot);
        openChest.SetSlotDirect(targetChestIndex, currentItem, 1);
    }

    public void HandleRightClick(InventorySlotUI slot)
    {
        if (slot.ContainerType == SlotContainerType.Chest)
        {
            openChest?.Take(slot.SlotIndex, inventory);
        }
        else if (slot.ContainerType == SlotContainerType.Inventory)
        {
            inventory.RemoveFromSlot(slot.SlotIndex, 1);
        }
        else if (slot.ContainerType == SlotContainerType.Equipment && equipmentManager != null)
        {
            int equipSlot = slot.SlotIndex + 1;
            WeaponData current = equipmentManager.GetSlotWeaponData(equipSlot);
            if (current != null)
            {
                ItemDefinition item = GetOrCreateItemForWeapon(current);
                if (inventory.AddItem(item, 1) > 0)
                    equipmentManager.UnequipSlot(equipSlot);
            }
        }
        else if (slot.ContainerType == SlotContainerType.MedicalSlot)
        {
            inventory.UnequipMedicalToInventory(-1);
        }
        HideHoverLabel();
        RefreshAll();
    }

    public void HandleDoubleClick(InventorySlotUI slot)
    {
        if (slot.ContainerType == SlotContainerType.Chest)
        {
            openChest?.Take(slot.SlotIndex, inventory);
        }
        else if (slot.ContainerType == SlotContainerType.Inventory && slot.CurrentItem != null)
        {
            if (slot.CurrentItem.Category == ItemCategory.Medical)
            {
                inventory.EquipMedicalFromInventory(slot.SlotIndex);
            }
            else if (equipmentManager != null && slot.CurrentItem.LinkedWeapon != null)
            {
                int targetEquipSlot = equipmentManager.GetSlotForWeapon(slot.CurrentItem.LinkedWeapon);
                EquipFromInventory(slot.SlotIndex, targetEquipSlot);
            }
        }
        HideHoverLabel();
        RefreshAll();
    }

    private void OnLootAllClicked()
    {
        if (openChest == null) return;
        for (int i = 0; i < openChest.SlotCount; i++)
            openChest.Take(i, inventory);
        HideHoverLabel();
        RefreshAll();
    }

    public void ShowHoverLabel(ItemDefinition item, int amount, Vector2 pos)
    {
        if (draggingSlot != null || item == null) return;
        hoverText.text = item.ItemName;
        hoverText.color = GetRarityColor(item.Rarity);
        hoverValueText.text = amount > 1
            ? $"${item.Value:N0}  (Total: ${item.Value * amount:N0})"
            : $"${item.Value:N0}";
        hoverLabel.SetActive(true);
        hoverRect.position = pos + new Vector2(14f, -14f);
    }

    public void HideHoverLabel()
    {
        if (hoverLabel != null) hoverLabel.SetActive(false);
    }

    private void PauseControls()
    {
        if (playerMovement != null) playerMovement.SetInputLocked(true);
        if (pausedControls.Count > 0) return;
        if (controlsToPause != null)
            foreach (Behaviour c in controlsToPause) TryPause(c);

        PauseAll<PlayerLook>();
        PauseAll<EquipmentManager>();
        PauseAll<PlayerLean>();
        PauseAll<PlayerCrouch>();
        PauseAll<FirearmWeapon>();
        PauseAll<MeleeWeapon>();
        PauseAll<GrapplingHook>();
    }

    private void ResumeControls()
    {
        if (playerMovement != null) playerMovement.SetInputLocked(false);
        foreach (Behaviour c in pausedControls)
            if (c != null) c.enabled = true;
        pausedControls.Clear();

        if (equipmentManager != null)
        {
            equipmentManager.RestoreActiveEquipment();
            BindActiveFirearm();
            RefreshHotbar();
            RefreshAmmo();
        }
    }

    private void PauseAll<T>() where T : Behaviour
    {
        foreach (T c in GetComponentsInChildren<T>(true)) TryPause(c);
    }

    private void TryPause(Behaviour c)
    {
        if (c == null || c is PlayerMovement || !c.enabled || pausedControls.Contains(c)) return;
        c.enabled = false;
        pausedControls.Add(c);
    }

    private void EnsureEventSystem()
    {
        if (EventSystem.current != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private void BuildUI()
    {
        GameObject canvasObj = new GameObject("InventoryCanvas");
        uiCanvas = canvasObj.AddComponent<Canvas>();
        uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        uiCanvas.sortingOrder = 50;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvasObj.AddComponent<GraphicRaycaster>();

        promptObj = CreateObj("Prompt", canvasObj.transform);
        RectTransform pRt = promptObj.GetComponent<RectTransform>();
        pRt.anchorMin = pRt.anchorMax = pRt.pivot = new Vector2(0.5f, 0f);
        pRt.anchoredPosition = new Vector2(0f, 160f);
        pRt.sizeDelta = new Vector2(360f, 62f);
        SetSlicedImage(promptObj, frameSprite, Color.white, false);
        promptText = CreateText("Text", promptObj.transform, 22, Color.white, TextAlignmentOptions.Center);
        promptText.fontStyle = FontStyles.Bold;
        Stretch(promptText.rectTransform, 18, 0, 18, 0);

        backdrop = CreateObj("Backdrop", canvasObj.transform);
        Stretch(backdrop.GetComponent<RectTransform>(), 0, 0, 0, 0);
        backdrop.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.65f);

        GameObject row = CreateObj("Row", backdrop.transform);
        RectTransform rowRt = row.GetComponent<RectTransform>();
        rowRt.anchorMin = rowRt.anchorMax = rowRt.pivot = new Vector2(0.5f, 0.5f);
        rowRt.anchoredPosition = new Vector2(0f, 38f);
        rowRt.sizeDelta = new Vector2(1500f, 860f);
        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 44f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = hlg.childControlHeight = hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;

        chestSection = BuildGridSection(row.transform, "CHEST", 4, 4, 96f, 8f, SlotContainerType.Chest, chestSlots, out chestTitleText, out _, true);
        BuildGridSection(row.transform, "INVENTORY", inventory.GridColumns, inventory.GridRows, 58f, 5f, SlotContainerType.Inventory, invSlots, out _, out inventoryValueText, false);

        BuildBottomHud(canvasObj.transform);
        BuildVitalsHud(canvasObj.transform);
        BuildTimerHud(canvasObj.transform);
        BuildResultOverlay(canvasObj.transform);

        dragGhost = CreateObj("DragGhost", canvasObj.transform);
        dragGhostRect = dragGhost.GetComponent<RectTransform>();
        dragGhostRect.sizeDelta = new Vector2(72f, 72f);
        dragGhostIcon = dragGhost.AddComponent<Image>();
        dragGhostIcon.preserveAspect = true;
        dragGhostIcon.raycastTarget = false;

        hoverLabel = CreateObj("HoverLabel", canvasObj.transform);
        hoverRect = hoverLabel.GetComponent<RectTransform>();
        hoverRect.pivot = new Vector2(0f, 1f);
        hoverRect.sizeDelta = new Vector2(310f, 78f);
        SetSlicedImage(hoverLabel, frameSprite, Color.white, false);
        hoverText = CreateText("Name", hoverLabel.transform, 20, Color.white, TextAlignmentOptions.TopLeft);
        hoverText.fontStyle = FontStyles.Bold;
        Stretch(hoverText.rectTransform, 20, 36, 20, 12);
        hoverValueText = CreateText("Price", hoverLabel.transform, 18, new Color(0.98f, 0.80f, 0.16f), TextAlignmentOptions.BottomLeft);
        hoverValueText.fontStyle = FontStyles.Bold;
        Stretch(hoverValueText.rectTransform, 20, 12, 20, 38);

        backdrop.SetActive(false);
        promptObj.SetActive(false);
        dragGhost.SetActive(false);
        hoverLabel.SetActive(false);
        ammoPanel.SetActive(false);
        resultOverlay.SetActive(false);
    }

    private void BuildTimerHud(Transform parent)
    {
        timerPanel = CreateObj("TimerPanel", parent);
        RectTransform tRt = timerPanel.GetComponent<RectTransform>();
        tRt.anchorMin = tRt.anchorMax = tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -14f);
        tRt.sizeDelta = new Vector2(180f, 62f);
        SetSlicedImage(timerPanel, frameSprite, Color.white, false);

        timerText = CreateText("TimerText", timerPanel.transform, 28, Color.white, TextAlignmentOptions.Center);
        timerText.fontStyle = FontStyles.Bold;
        Stretch(timerText.rectTransform, 14, 0, 14, 0);
    }

    private void BuildResultOverlay(Transform parent)
    {
        resultOverlay = CreateObj("ResultOverlay", parent);
        Stretch(resultOverlay.GetComponent<RectTransform>(), 0, 0, 0, 0);
        resultOverlay.AddComponent<Image>().color = new Color(0.03f, 0.04f, 0.06f, 0.85f);

        GameObject card = CreateObj("ResultCard", resultOverlay.transform);
        RectTransform cRt = card.GetComponent<RectTransform>();
        cRt.anchorMin = cRt.anchorMax = cRt.pivot = new Vector2(0.5f, 0.5f);
        cRt.sizeDelta = new Vector2(540f, 290f);
        SetSlicedImage(card, frameSprite, Color.white, true);

        resultTitleText = CreateText("Title", card.transform, 38, Color.white, TextAlignmentOptions.Center);
        resultTitleText.fontStyle = FontStyles.Bold;
        RectTransform tRt = resultTitleText.rectTransform;
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.anchoredPosition = new Vector2(0f, -30f);
        tRt.sizeDelta = new Vector2(-32f, 48f);

        resultReasonText = CreateText("Reason", card.transform, 16, new Color(0.75f, 0.82f, 0.90f), TextAlignmentOptions.Center);
        resultReasonText.fontStyle = FontStyles.Bold;
        RectTransform rRt = resultReasonText.rectTransform;
        rRt.anchorMin = new Vector2(0f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(0.5f, 1f);
        rRt.anchoredPosition = new Vector2(0f, -84f);
        rRt.sizeDelta = new Vector2(-32f, 24f);

        resultValueText = CreateText("LootValue", card.transform, 24, new Color(0.98f, 0.80f, 0.16f), TextAlignmentOptions.Center);
        resultValueText.fontStyle = FontStyles.Bold;
        RectTransform vRt = resultValueText.rectTransform;
        vRt.anchorMin = new Vector2(0f, 1f);
        vRt.anchorMax = new Vector2(1f, 1f);
        vRt.pivot = new Vector2(0.5f, 1f);
        vRt.anchoredPosition = new Vector2(0f, -120f);
        vRt.sizeDelta = new Vector2(-32f, 36f);

        GameObject btnRow = CreateObj("ButtonsRow", card.transform);
        RectTransform brRt = btnRow.GetComponent<RectTransform>();
        brRt.anchorMin = new Vector2(0.5f, 0f);
        brRt.anchorMax = new Vector2(0.5f, 0f);
        brRt.pivot = new Vector2(0.5f, 0f);
        brRt.anchoredPosition = new Vector2(0f, 32f);
        brRt.sizeDelta = new Vector2(460f, 58f);
        HorizontalLayoutGroup btnHlg = btnRow.AddComponent<HorizontalLayoutGroup>();
        btnHlg.spacing = 20f;
        btnHlg.childAlignment = TextAnchor.MiddleCenter;
        btnHlg.childControlWidth = btnHlg.childControlHeight = btnHlg.childForceExpandWidth = btnHlg.childForceExpandHeight = false;

        GameObject btnObj = CreateObj("RestartButton", btnRow.transform);
        btnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(215f, 58f);
        Image btnImg = SetSlicedImage(btnObj, frameSprite, Color.white, true);

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = btnImg;
        ColorBlock cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(0.85f, 0.95f, 0.88f, 1f);
        cb.pressedColor = new Color(0.70f, 0.85f, 0.74f, 1f);
        btn.colors = cb;
        btn.onClick.AddListener(OnRestartClicked);

        resultButtonText = CreateText("Label", btnObj.transform, 19, Color.white, TextAlignmentOptions.Center);
        resultButtonText.text = "PLAY AGAIN";
        resultButtonText.fontStyle = FontStyles.Bold;
        Stretch(resultButtonText.rectTransform, 0, 0, 0, 0);

        GameObject menuBtnObj = CreateObj("MainMenuButton", btnRow.transform);
        menuBtnObj.GetComponent<RectTransform>().sizeDelta = new Vector2(215f, 58f);
        Image mImg = SetSlicedImage(menuBtnObj, frameSprite, Color.white, true);

        Button mBtn = menuBtnObj.AddComponent<Button>();
        mBtn.targetGraphic = mImg;
        mBtn.colors = cb;
        mBtn.onClick.AddListener(OnMainMenuClicked);

        TextMeshProUGUI mTxt = CreateText("Label", menuBtnObj.transform, 19, new Color(0.98f, 0.80f, 0.16f), TextAlignmentOptions.Center);
        mTxt.text = "MAIN MENU";
        mTxt.fontStyle = FontStyles.Bold;
        Stretch(mTxt.rectTransform, 0, 0, 0, 0);
    }

    private void BuildVitalsHud(Transform parent)
    {
        vitalsPanel = CreateObj("VitalsPanel", parent);
        RectTransform vRt = vitalsPanel.GetComponent<RectTransform>();
        vRt.anchorMin = vRt.anchorMax = vRt.pivot = Vector2.zero;
        vRt.anchoredPosition = new Vector2(24f, 18f);
        vRt.sizeDelta = new Vector2(320f, 120f);
        SetSlicedImage(vitalsPanel, frameSprite, Color.white, false);

        BuildVitalRow(vitalsPanel.transform, "HP", -20f, new Color(0.84f, 0.24f, 0.26f), out hpFillRect, out hpFillImage, out hpValueText);
        BuildVitalRow(vitalsPanel.transform, "STAMINA", -66f, new Color(0.28f, 0.78f, 0.96f), out staminaFillRect, out staminaFillImage, out staminaValueText);
    }

    private void BuildVitalRow(Transform parent, string label, float yOffset, Color fillColor, out RectTransform fillRect, out Image fillImg, out TextMeshProUGUI valueText)
    {
        GameObject row = CreateObj($"{label}Row", parent);
        RectTransform rRt = row.GetComponent<RectTransform>();
        rRt.anchorMin = new Vector2(0f, 1f);
        rRt.anchorMax = new Vector2(1f, 1f);
        rRt.pivot = new Vector2(0.5f, 1f);
        rRt.anchoredPosition = new Vector2(0f, yOffset);
        rRt.sizeDelta = new Vector2(-40f, 38f);

        TextMeshProUGUI lbl = CreateText("Label", row.transform, 14, new Color(0.82f, 0.87f, 0.93f), TextAlignmentOptions.TopLeft);
        lbl.text = label;
        lbl.fontStyle = FontStyles.Bold;
        Stretch(lbl.rectTransform, 2, 20, 0, 0);

        valueText = CreateText("Value", row.transform, 14, Color.white, TextAlignmentOptions.TopRight);
        valueText.fontStyle = FontStyles.Bold;
        Stretch(valueText.rectTransform, 0, 20, 2, 0);

        GameObject track = CreateObj("Track", row.transform);
        RectTransform tRt = track.GetComponent<RectTransform>();
        tRt.anchorMin = new Vector2(0f, 0f);
        tRt.anchorMax = new Vector2(1f, 0f);
        tRt.pivot = new Vector2(0.5f, 0f);
        tRt.sizeDelta = new Vector2(0f, 16f);
        SetSlicedImage(track, slotSprite, Color.white, false);

        GameObject fillArea = CreateObj("FillArea", track.transform);
        Stretch(fillArea.GetComponent<RectTransform>(), 3, 3, 3, 3);

        GameObject fill = CreateObj("Fill", fillArea.transform);
        fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
        fillImg = fill.AddComponent<Image>();
        fillImg.color = fillColor;
        fillImg.raycastTarget = false;
    }

    private void BuildBottomHud(Transform parent)
    {
        GameObject bottomRow = CreateObj("BottomHud", parent);
        RectTransform bRt = bottomRow.GetComponent<RectTransform>();
        bRt.anchorMin = bRt.anchorMax = bRt.pivot = new Vector2(0.5f, 0f);
        bRt.anchoredPosition = new Vector2(0f, 18f);
        bRt.sizeDelta = new Vector2(760f, 120f);

        HorizontalLayoutGroup hlg = bottomRow.AddComponent<HorizontalLayoutGroup>();
        hlg.spacing = 16f;
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = hlg.childControlHeight = hlg.childForceExpandWidth = hlg.childForceExpandHeight = false;

        const float cellSize = 88f;
        const float spacing = 8f;
        const float pad = 16f;
        float gridW = 5f * cellSize + 4f * spacing;

        hotbarObj = CreateObj("EquipmentHotbar", bottomRow.transform);
        hotbarObj.GetComponent<RectTransform>().sizeDelta = new Vector2(gridW + pad * 2f, cellSize + pad * 2f);
        hotbarCanvasGroup = hotbarObj.AddComponent<CanvasGroup>();
        hotbarCanvasGroup.blocksRaycasts = false;
        SetSlicedImage(hotbarObj, frameSprite, Color.white, true);

        GameObject gridObj = CreateObj("HotbarGrid", hotbarObj.transform);
        RectTransform gRt = gridObj.GetComponent<RectTransform>();
        gRt.anchorMin = gRt.anchorMax = gRt.pivot = new Vector2(0.5f, 0.5f);
        gRt.sizeDelta = new Vector2(gridW, cellSize);

        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = 5;

        for (int i = 0; i < 5; i++)
        {
            GameObject slotObj = CreateObj($"EquipSlot_{i + 1}", gridObj.transform);
            SetSlicedImage(slotObj, slotSprite, Color.white, true);

            GameObject iconObj = CreateObj("Icon", slotObj.transform);
            Stretch(iconObj.GetComponent<RectTransform>(), 8, 20, 8, 12);
            Image icon = iconObj.AddComponent<Image>();
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            hotbarIcons[i] = icon;

            Image medRarity = null;
            TextMeshProUGUI medAmt = null;
            if (i == 4)
            {
                GameObject rarityObj = CreateObj("RarityBorder", slotObj.transform);
                Stretch(rarityObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
                medRarity = SetSlicedImage(rarityObj, rarityBorderSprite, Color.white, false);

                medAmt = CreateText("Amt", slotObj.transform, 16, Color.white, TextAlignmentOptions.BottomRight);
                medAmt.fontStyle = FontStyles.Bold;
                Stretch(medAmt.rectTransform, 4, 4, 6, 4);
            }

            TextMeshProUGUI keyTxt = CreateText("Key", slotObj.transform, 15, new Color(0.70f, 0.76f, 0.84f), TextAlignmentOptions.TopLeft);
            keyTxt.text = (i + 1).ToString();
            keyTxt.fontStyle = FontStyles.Bold;
            Stretch(keyTxt.rectTransform, 6, 4, 4, 4);
            hotbarKeys[i] = keyTxt;

            TextMeshProUGUI nameTxt = CreateText("Name", slotObj.transform, 12, Color.white, TextAlignmentOptions.Bottom);
            nameTxt.fontStyle = FontStyles.Bold;
            Stretch(nameTxt.rectTransform, 4, 4, 4, 4);
            hotbarNames[i] = nameTxt;

            GameObject activeObj = CreateObj("Active", slotObj.transform);
            Stretch(activeObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
            Image activeImg = SetSlicedImage(activeObj, hoverSprite, Color.white, false);
            activeImg.enabled = false;
            hotbarActiveFrames[i] = activeImg;

            if (i < 3 || i == 4)
            {
                GameObject hoverObj = CreateObj("Hover", slotObj.transform);
                Stretch(hoverObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
                Image hoverImg = SetSlicedImage(hoverObj, hoverSprite, Color.white, false);

                InventorySlotUI slotUI = slotObj.AddComponent<InventorySlotUI>();
                SlotContainerType slotType = i == 4 ? SlotContainerType.MedicalSlot : SlotContainerType.Equipment;
                slotUI.Setup(this, slotType, i, hoverImg, medRarity, icon, medAmt);
                hotbarSlots[i] = slotUI;
            }
        }

        ammoPanel = CreateObj("AmmoPanel", bottomRow.transform);
        ammoPanel.GetComponent<RectTransform>().sizeDelta = new Vector2(190f, cellSize + pad * 2f);
        SetSlicedImage(ammoPanel, frameSprite, Color.white, false);

        ammoCountText = CreateText("AmmoCount", ammoPanel.transform, 30, Color.white, TextAlignmentOptions.Center);
        ammoCountText.fontStyle = FontStyles.Bold;
        Stretch(ammoCountText.rectTransform, 14, 38, 14, 14);

        ammoStatusText = CreateText("AmmoStatus", ammoPanel.transform, 14, new Color(0.75f, 0.82f, 0.90f), TextAlignmentOptions.Bottom);
        ammoStatusText.fontStyle = FontStyles.Bold;
        Stretch(ammoStatusText.rectTransform, 14, 16, 14, 60);
    }

    private GameObject BuildGridSection(Transform parent, string title, int cols, int rows, float cellSize, float spacing, SlotContainerType type, List<InventorySlotUI> list, out TextMeshProUGUI titleTmp, out TextMeshProUGUI rightHeaderTmp, bool includeLootAll)
    {
        float gridW = cols * cellSize + (cols - 1) * spacing;
        float gridH = rows * cellSize + (rows - 1) * spacing;
        float pad = 24f;
        float frameW = gridW + pad * 2f;
        float frameH = gridH + pad * 2f;
        float extraBottom = includeLootAll ? 72f : (type == SlotContainerType.Inventory ? 38f : 0f);

        GameObject sec = CreateObj(title, parent);
        sec.GetComponent<RectTransform>().sizeDelta = new Vector2(frameW, frameH + 38f + extraBottom);

        titleTmp = CreateText("Title", sec.transform, 24, new Color(0.88f, 0.92f, 0.96f), TextAlignmentOptions.Center);
        titleTmp.text = title;
        titleTmp.fontStyle = FontStyles.Bold;
        RectTransform tRt = titleTmp.rectTransform;
        tRt.anchorMin = new Vector2(0f, 1f);
        tRt.anchorMax = new Vector2(1f, 1f);
        tRt.pivot = new Vector2(0.5f, 1f);
        tRt.sizeDelta = new Vector2(0f, 32f);

        rightHeaderTmp = null;
        if (type == SlotContainerType.Inventory)
        {
            rightHeaderTmp = CreateText("Value", sec.transform, 22, new Color(0.98f, 0.80f, 0.16f), TextAlignmentOptions.Center);
            rightHeaderTmp.fontStyle = FontStyles.Bold;
            RectTransform vRt = rightHeaderTmp.rectTransform;
            vRt.anchorMin = new Vector2(0f, 0f);
            vRt.anchorMax = new Vector2(1f, 0f);
            vRt.pivot = new Vector2(0.5f, 0f);
            vRt.anchoredPosition = new Vector2(0f, 2f);
            vRt.sizeDelta = new Vector2(0f, 30f);
        }

        GameObject frameObj = CreateObj("Frame", sec.transform);
        RectTransform fRt = frameObj.GetComponent<RectTransform>();
        fRt.anchorMin = new Vector2(0.5f, 1f);
        fRt.anchorMax = new Vector2(0.5f, 1f);
        fRt.pivot = new Vector2(0.5f, 1f);
        fRt.anchoredPosition = new Vector2(0f, -38f);
        fRt.sizeDelta = new Vector2(frameW, frameH);
        SetSlicedImage(frameObj, frameSprite, Color.white, true);

        GameObject gridObj = CreateObj("Grid", frameObj.transform);
        RectTransform gRt = gridObj.GetComponent<RectTransform>();
        gRt.anchorMin = gRt.anchorMax = gRt.pivot = new Vector2(0.5f, 0.5f);
        gRt.sizeDelta = new Vector2(gridW, gridH);

        GridLayoutGroup grid = gridObj.AddComponent<GridLayoutGroup>();
        grid.cellSize = new Vector2(cellSize, cellSize);
        grid.spacing = new Vector2(spacing, spacing);
        grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        grid.constraintCount = cols;

        list.Clear();
        int fontSize = cellSize >= 90f ? 20 : 15;
        for (int i = 0; i < cols * rows; i++)
            list.Add(CreateSlot(gridObj.transform, type, i, fontSize));

        if (includeLootAll)
        {
            GameObject btnObj = CreateObj("LootAllButton", sec.transform);
            RectTransform bRt = btnObj.GetComponent<RectTransform>();
            bRt.anchorMin = new Vector2(0.5f, 0f);
            bRt.anchorMax = new Vector2(0.5f, 0f);
            bRt.pivot = new Vector2(0.5f, 0f);
            bRt.sizeDelta = new Vector2(frameW, 60f);
            Image btnImg = SetSlicedImage(btnObj, frameSprite, Color.white, true);

            Button btn = btnObj.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(0.85f, 0.95f, 0.88f, 1f);
            cb.pressedColor = new Color(0.70f, 0.85f, 0.74f, 1f);
            btn.colors = cb;
            btn.onClick.AddListener(OnLootAllClicked);

            TextMeshProUGUI btnTxt = CreateText("Label", btnObj.transform, 22, Color.white, TextAlignmentOptions.Center);
            btnTxt.text = "LOOT ALL";
            btnTxt.fontStyle = FontStyles.Bold;
            Stretch(btnTxt.rectTransform, 0, 0, 0, 0);
        }

        return sec;
    }

    private InventorySlotUI CreateSlot(Transform parent, SlotContainerType type, int index, int fontSize)
    {
        GameObject obj = CreateObj($"Slot_{index}", parent);
        SetSlicedImage(obj, slotSprite, Color.white, true);

        GameObject iconObj = CreateObj("Icon", obj.transform);
        Stretch(iconObj.GetComponent<RectTransform>(), 5, 5, 5, 5);
        Image icon = iconObj.AddComponent<Image>();
        icon.preserveAspect = true;
        icon.raycastTarget = false;

        GameObject rarityObj = CreateObj("RarityBorder", obj.transform);
        Stretch(rarityObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
        Image rarity = SetSlicedImage(rarityObj, rarityBorderSprite, Color.white, false);

        TextMeshProUGUI amt = CreateText("Amt", obj.transform, fontSize, Color.white, TextAlignmentOptions.BottomRight);
        amt.fontStyle = FontStyles.Bold;
        Stretch(amt.rectTransform, 3, 3, 5, 3);

        GameObject hoverObj = CreateObj("Hover", obj.transform);
        Stretch(hoverObj.GetComponent<RectTransform>(), 0, 0, 0, 0);
        Image hover = SetSlicedImage(hoverObj, hoverSprite, Color.white, false);

        InventorySlotUI ui = obj.AddComponent<InventorySlotUI>();
        ui.Setup(this, type, index, hover, rarity, icon, amt);
        return ui;
    }

    public static Color GetRarityColor(ItemRarity rarity) => rarity switch
    {
        ItemRarity.Rare => new Color(0.24f, 0.82f, 0.36f),
        ItemRarity.Epic => new Color(0.72f, 0.34f, 0.98f),
        ItemRarity.Legendary => new Color(0.98f, 0.80f, 0.16f),
        _ => new Color(0.66f, 0.70f, 0.75f)
    };

    private static Image SetSlicedImage(GameObject obj, Sprite sprite, Color color, bool raycast)
    {
        Image img = obj.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = raycast;
        return img;
    }

    private static GameObject CreateObj(string name, Transform parent)
    {
        GameObject obj = new GameObject(name, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static TextMeshProUGUI CreateText(string name, Transform parent, int size, Color color, TextAlignmentOptions align)
    {
        TextMeshProUGUI t = CreateObj(name, parent).AddComponent<TextMeshProUGUI>();
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private static void Stretch(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(l, b);
        rt.offsetMax = new Vector2(-r, -t);
    }
}
