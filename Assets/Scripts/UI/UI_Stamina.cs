using UnityEngine;
using TMPro;

public class StaminaUI : MonoBehaviour
{
    [Header("UI Reference")]
    [SerializeField] private TextMeshProUGUI staminaText;

   
    public void UpdateStaminaText(float currentStamina)
    {
        if (staminaText != null)
        {
            staminaText.text = "Stamina: " + Mathf.Round(currentStamina).ToString();
        }
    }
}