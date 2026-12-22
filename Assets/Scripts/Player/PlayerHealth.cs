using System;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health Settings")]
    [SerializeField] private float maxHealth = 100f;

    [Header("Death Settings")]
    [SerializeField] private Behaviour[] componentsToDisableOnDeath;

    private float currentHealth;
    private bool isDead = false;

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsDead => isDead;
    public bool GodMode { get; set; }

    public event Action<float, float> OnHealthChanged;
    public event Action OnPlayerDied;

    private void Awake()
    {
        currentHealth = maxHealth;
    }

    private void Start()
    {
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
    }

    public void TakeDamage(float damage)
    {
        if (isDead || GodMode || damage <= 0f) return;

        currentHealth = Mathf.Clamp(currentHealth - damage, 0f, maxHealth);
        Debug.Log($"[PLAYER] damage taken!: {damage} | Current HP: {currentHealth} / {maxHealth}");

        OnHealthChanged?.Invoke(currentHealth, maxHealth);

        if (currentHealth <= 0f)
        {
            Die();
        }
    }

    public bool Heal(float amount)
    {
        if (isDead || amount <= 0f || currentHealth >= maxHealth) return false;

        currentHealth = Mathf.Clamp(currentHealth + amount, 0f, maxHealth);
        Debug.Log($"[PLAYER] Healed +{amount} | Current HP: {currentHealth} / {maxHealth}");
        OnHealthChanged?.Invoke(currentHealth, maxHealth);
        return true;
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("[PLAYER] is dead!");

        foreach (Behaviour component in componentsToDisableOnDeath)
        {
            if (component != null)
            {
                component.enabled = false;
            }
        }

        OnPlayerDied?.Invoke();
    }

    [ContextMenu("Test Take 25 Damage")]
    private void TestTakeDamage()
    {
        TakeDamage(25f);
    }
}