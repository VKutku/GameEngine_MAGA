using UnityEngine;

public class ZombieHealth : MonoBehaviour
{
    [Header("Main Health Settings")]
    [SerializeField] private float maxMainHP = 144f;
    private float currentMainHP;
    private bool isDead = false;

    [Header("Combat & Movement Stats (For Future AI)")]
    [SerializeField] private float currentMoveSpeed = 4f;
    [SerializeField] private float currentAttackDamage = 20f;

    private int destroyedArmsCount = 0;
    private int destroyedLegsCount = 0;
    private bool isCrawling = false;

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
                    currentAttackDamage = 0f;
                    Debug.Log("[ZOMBIE] Both arms severed! Can no longer deal damage.");
                }
                break;

            case LimbType.LeftLeg:
            case LimbType.RightLeg:
                destroyedLegsCount++;
                if (destroyedLegsCount == 1)
                {
                    currentMoveSpeed *= 0.5f;
                    Debug.Log($"[ZOMBIE] 1 leg severed! New speed: {currentMoveSpeed}");
                }
                else if (destroyedLegsCount >= 2)
                {
                    currentMoveSpeed *= 0.5f;
                    isCrawling = true;
                    Debug.Log($"[ZOMBIE] Both legs severed! Switched to crawling mode. Speed: {currentMoveSpeed}");
                }
                break;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        currentMainHP = 0f;

        Debug.Log("[ZOMBIE] ZOMBIE DIED!");
        gameObject.SetActive(false);
    }
}