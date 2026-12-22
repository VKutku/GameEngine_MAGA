using System;
using UnityEngine;

public class ZombieHealth : MonoBehaviour
{
    [Header("Main Health Settings")]
    [SerializeField] private float maxMainHP = 144f;
    private float currentMainHP;
    private bool isDead = false;

    [Header("Combat & Movement Stats")]
    [SerializeField] private float currentMoveSpeed = 4f;
    [SerializeField] private float currentAttackDamage = 12f;
    [SerializeField] private float biteAttackDamage = 4f;

    [Header("Visual Effects")]
    [SerializeField] private ParticleSystem bloodVfxPrefab;
    [SerializeField] private float severBloodScale = 1.6f;

    private int destroyedArmsCount = 0;
    private int destroyedLegsCount = 0;
    private bool isCrawling = false;

    public float CurrentMoveSpeed => currentMoveSpeed;
    public float CurrentAttackDamage => currentAttackDamage;
    public int DestroyedLegsCount => destroyedLegsCount;
    public bool HasNoArms => destroyedArmsCount >= 2;
    public bool IsCrawling => isCrawling;
    public bool IsDead => isDead;

    public event Action<float> OnMoveSpeedChanged;
    public event Action OnStartedCrawling;
    public event Action OnDied;
    public event Action OnDamaged;
    public event Action OnLimbSevered;

    private void Awake()
    {
        currentMainHP = maxMainHP;
    }

    public void TakeMainDamage(float damage)
    {
        if (isDead) return;

        currentMainHP -= damage;
        Debug.Log($"[ZOMBIE] Main HP: {currentMainHP} / {maxMainHP}");

        if (currentMainHP <= 0f)
        {
            Die();
        }
    }

    public void OnLimbDestroyed(LimbType limbType)
    {
        if (isDead) return;

        switch (limbType)
        {
            case LimbType.Head:
                Debug.Log("[ZOMBIE] Head destroyed! Instant death.");
                Die();
                break;

            case LimbType.Torso:
                Debug.Log("[ZOMBIE] Torso destroyed! Death.");
                Die();
                break;

            case LimbType.LeftArm:
            case LimbType.RightArm:
                destroyedArmsCount++;
                if (destroyedArmsCount == 1)
                {
                    currentAttackDamage *= 0.5f;
                    Debug.Log($"[ZOMBIE] 1 arm severed! New attack damage: {currentAttackDamage}");
                }
                else if (destroyedArmsCount >= 2)
                {
                    currentAttackDamage = biteAttackDamage;
                    Debug.Log($"[ZOMBIE] Both arms severed! Switched to bite attack. Damage: {currentAttackDamage}");
                }
                break;

            case LimbType.LeftLeg:
            case LimbType.RightLeg:
                destroyedLegsCount++;
                if (destroyedLegsCount == 1)
                {
                    currentMoveSpeed *= 0.5f;
                    isCrawling = true;
                    OnMoveSpeedChanged?.Invoke(currentMoveSpeed);
                    OnStartedCrawling?.Invoke();
                    Debug.Log($"[ZOMBIE] 1 leg severed! Switched to fast crawling. Speed: {currentMoveSpeed}");
                }
                else if (destroyedLegsCount >= 2)
                {
                    currentMoveSpeed *= 0.5f;
                    OnMoveSpeedChanged?.Invoke(currentMoveSpeed);
                    Debug.Log($"[ZOMBIE] Both legs severed! Switched to slow crawling. Speed: {currentMoveSpeed}");
                }
                break;
        }
    }

    public void SpawnBloodEffect(Vector3 hitPoint, Vector3 hitNormal, bool isLimbSevered = false)
    {
        if (isLimbSevered)
            OnLimbSevered?.Invoke();
            
        else
            OnDamaged?.Invoke();

        if (bloodVfxPrefab == null) return;

        Quaternion rot = hitNormal.sqrMagnitude > 0.001f
            ? Quaternion.LookRotation(hitNormal)
            : Quaternion.identity;

        ParticleSystem vfx = Instantiate(bloodVfxPrefab, hitPoint, rot);

        if (isLimbSevered)
        {
            vfx.transform.localScale *= severBloodScale;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        currentMainHP = 0f;

        Debug.Log("[ZOMBIE] ZOMBIE DIED!");
        OnDied?.Invoke();
    }
}