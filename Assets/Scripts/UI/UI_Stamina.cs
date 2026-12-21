using UnityEngine;
using TMPro;

public class StaminaUI : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TextMeshProUGUI staminaText;

    private void Awake()
    {
        if (staminaText != null)
            staminaText.gameObject.SetActive(false);
    }

    public void UpdateStaminaText(float currentStamina)
    {
    }
}