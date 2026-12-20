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

    [Header("Multi-Part Limb Settings (Optional)")]
    [Tooltip("For lower parts (e.g. LeftLowerArm), assign the upper part's ZombieLimb here.")]
    [SerializeField] private ZombieLimb mainLimb;

    [Tooltip("For upper parts (e.g. LeftUpperArm), assign the lower part GameObject here so both detach together.")]
    [SerializeField] private GameObject connectedLowerPart;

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
        TakeLimbDamage(baseDamage, transform.position, Vector3.up);
    }

    public void TakeLimbDamage(float baseDamage, Vector3 hitPoint, Vector3 hitNormal)
    {
        if (mainLimb != null)
        {
            mainLimb.TakeLimbDamage(baseDamage, hitPoint, hitNormal);
            return;
        }

        if (isDestroyed || parentZombieHealth == null) return;

        parentZombieHealth.SpawnBloodEffect(hitPoint, hitNormal);

        currentLimbHP -= baseDamage;

        float damageToMain = baseDamage * mainHPDamageMultiplier;
        Debug.Log($"[LIMB HIT: {limbType}] Remaining Limb HP: {currentLimbHP} | Damage to Main HP: {damageToMain}");

        parentZombieHealth.TakeMainDamage(damageToMain);

        if (currentLimbHP <= 0f)
        {
            DestroyLimb();
        }
    }

    private void DestroyLimb()
    {
        isDestroyed = true;

        if (limbType != LimbType.Torso && gameObject.activeInHierarchy)
        {
            parentZombieHealth.SpawnBloodEffect(transform.position, Vector3.up, true);
            DetachAndDrop();
        }

        parentZombieHealth.OnLimbDestroyed(limbType);
    }

    private void DetachAndDrop()
    {
        DetachPart(gameObject);

        if (connectedLowerPart != null && connectedLowerPart.activeInHierarchy)
        {
            DetachPart(connectedLowerPart);
        }

        StartCoroutine(DisappearRoutine());
    }

    private void DetachPart(GameObject part)
    {
        part.transform.SetParent(null);

        Rigidbody rb = part.GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = part.AddComponent<Rigidbody>();
        }
    }

    private IEnumerator DisappearRoutine()
    {
        yield return new WaitForSeconds(disappearDelay);

        gameObject.SetActive(false);

        if (connectedLowerPart != null)
        {
            connectedLowerPart.SetActive(false);
        }
    }
}