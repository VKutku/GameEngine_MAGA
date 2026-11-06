using System.Collections;
using UnityEngine;

public enum LimbType
{
    Head,
    Torso,
    LeftArm,
    RightArm,
    LeftLeg,
    RightLeg
}

public class ZombieLimb : MonoBehaviour
{
    [Header("Limb Settings")]
    [SerializeField] private LimbType limbType;
    [SerializeField] private float maxLimbHP = 72f;
    [SerializeField] private float mainHPDamageMultiplier = 0.75f;

    [Header("Detach Settings")]
    [SerializeField] private float disappearDelay = 3f;

    private float currentLimbHP;
    private bool isDestroyed = false;
    private ZombieHealth parentZombieHealth;

    private void Awake()
    {
        currentLimbHP = maxLimbHP;
        parentZombieHealth = GetComponentInParent<ZombieHealth>();
    }

    public void TakeLimbDamage(float baseDamage)
    {
        if (isDestroyed || parentZombieHealth == null) return;

        currentLimbHP -= baseDamage;

        float damageToMain = baseDamage * mainHPDamageMultiplier;
        Debug.Log($"[UZUV VURULDU: {limbType}] Kalan Uzuv Canı: {currentLimbHP} | Ana Cana Giden Hasar: {damageToMain}");

        parentZombieHealth.TakeMainDamage(damageToMain);

        if (currentLimbHP <= 0f)
        {
            DestroyLimb();
        }
    }

    private void DestroyLimb()
    {
        isDestroyed = true;
        parentZombieHealth.OnLimbDestroyed(limbType);

        if (limbType != LimbType.Torso && gameObject.activeInHierarchy)
        {
            DetachAndDrop();
        }
    }

    private void DetachAndDrop()
    {
        transform.SetParent(null);

        Rigidbody rb = gameObject.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }

        StartCoroutine(DisappearRoutine());
    }

    private IEnumerator DisappearRoutine()
    {
        yield return new WaitForSeconds(disappearDelay);
        gameObject.SetActive(false);
    }
}