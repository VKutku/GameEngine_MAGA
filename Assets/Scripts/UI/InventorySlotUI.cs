using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum SlotContainerType { Inventory, Chest, Equipment, MedicalSlot }

public class InventorySlotUI : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler,
    IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    private PlayerInventoryUI ownerUI;
    private Image hoverOverlay;
    private Image rarityBar;
    private Image iconImage;
    private TextMeshProUGUI amountText;

    public SlotContainerType ContainerType { get; private set; }
    public int SlotIndex { get; private set; }
    public ItemDefinition CurrentItem { get; private set; }
    public int CurrentAmount { get; private set; }
    public bool IsEmpty => CurrentItem == null || CurrentAmount <= 0;

    public void Setup(PlayerInventoryUI ui, SlotContainerType type, int index, Image hover, Image rarity, Image icon, TextMeshProUGUI amount)
    {
        ownerUI = ui;
        ContainerType = type;
        SlotIndex = index;
        hoverOverlay = hover;
        rarityBar = rarity;
        iconImage = icon;
        amountText = amount;
        hoverOverlay.enabled = false;
        SetSlotData(null, 0);
    }

    public void SetSlotData(ItemDefinition item, int amount)
    {
        CurrentItem = (item != null && amount > 0) ? item : null;
        CurrentAmount = CurrentItem != null ? amount : 0;

        bool filled = !IsEmpty;
        iconImage.enabled = filled;
        if (rarityBar != null) rarityBar.enabled = filled;

        if (!filled)
        {
            iconImage.sprite = null;
            if (amountText != null) amountText.text = string.Empty;
            return;
        }

        Color rarityCol = PlayerInventoryUI.GetRarityColor(CurrentItem.Rarity);
        iconImage.sprite = CurrentItem.Icon;
        iconImage.color = CurrentItem.Icon != null ? Color.white : rarityCol;
        if (rarityBar != null) rarityBar.color = rarityCol;
        if (amountText != null) amountText.text = CurrentAmount > 1 ? $"x{CurrentAmount}" : string.Empty;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && !IsEmpty)
            ownerUI?.BeginDrag(this, eventData);
    }

    public void OnDrag(PointerEventData eventData) => ownerUI?.UpdateDrag(eventData);
    public void OnEndDrag(PointerEventData eventData) => ownerUI?.EndDrag();
    public void OnDrop(PointerEventData eventData) => ownerUI?.HandleDropOnSlot(this);

    public void OnPointerEnter(PointerEventData eventData)
    {
        hoverOverlay.enabled = true;
        if (!IsEmpty) ownerUI?.ShowHoverLabel(CurrentItem, CurrentAmount, eventData.position);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        hoverOverlay.enabled = false;
        ownerUI?.HideHoverLabel();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsEmpty) return;
        if (eventData.button == PointerEventData.InputButton.Right)
            ownerUI?.HandleRightClick(this);
        else if (eventData.button == PointerEventData.InputButton.Left && eventData.clickCount >= 2)
            ownerUI?.HandleDoubleClick(this);
    }
}
