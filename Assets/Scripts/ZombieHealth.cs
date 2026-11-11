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
        Debug.Log($"[ZOMBIE] Ana Can: {currentMainHP} / {maxMainHP}");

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
                Debug.Log("[ZOMBIE] Kafa koptu! Anında ölüm.");
                Die();
                break;

            case LimbType.Torso:
                Debug.Log("[ZOMBIE] Gövde parçalandı! Ölüm.");
                Die();
                break;

            case LimbType.LeftArm:
            case LimbType.RightArm:
                destroyedArmsCount++;
                if (destroyedArmsCount == 1)
                {
                    currentAttackDamage *= 0.5f;
                    Debug.Log($"[ZOMBIE] 1 Kol koptu! Yeni Saldırı Gücü: {currentAttackDamage}");
                }
                else if (destroyedArmsCount >= 2)
                {
                    currentAttackDamage = 0f;
                    Debug.Log("[ZOMBIE] 2 Kol da koptu! Artık hasar veremez.");
                }
                break;

            case LimbType.LeftLeg:
            case LimbType.RightLeg:
                destroyedLegsCount++;
                if (destroyedLegsCount == 1)
                {
                    currentMoveSpeed *= 0.5f;
                    Debug.Log($"[ZOMBIE] 1 Bacak koptu! Yeni Hız: {currentMoveSpeed}");
                }
                else if (destroyedLegsCount >= 2)
                {
                    currentMoveSpeed *= 0.5f;
                    isCrawling = true;
                    Debug.Log($"[ZOMBIE] 2 Bacak da koptu! Sürünme (Crawling) moduna geçti. Hız: {currentMoveSpeed}");
                }
                break;
        }
    }

    private void Die()
    {
        if (isDead) return;
        isDead = true;
        currentMainHP = 0f;

        Debug.Log("[ZOMBIE] ZOMBİ ÖLDÜ!");
        gameObject.SetActive(false);
    }
}