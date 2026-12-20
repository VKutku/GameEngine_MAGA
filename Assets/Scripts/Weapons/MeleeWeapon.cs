using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class MeleeWeapon : MonoBehaviour
{
    [Header("Weapon Data")]
    [SerializeField] private WeaponData weaponData;

    [Header("Input Settings")]
    [SerializeField] private InputActionReference fireAction;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Swing Visual Settings")]
    [SerializeField] private Vector3 swingRotationOffset = new Vector3(45f, -35f, 20f);
    [SerializeField] private Vector3 swingPositionOffset = new Vector3(-0.12f, -0.05f, 0.15f);
    [SerializeField] private float swingDuration = 0.18f;

    public WeaponData Data => weaponData;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;
    private float nextAttackTime;
    private Coroutine swingRoutine;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;
    }

    private void OnEnable()
    {
        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;

        if (fireAction != null)
        {
            fireAction.action.Enable();
            fireAction.action.performed += OnAttackPerformed;
        }
    }

    private void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.action.performed -= OnAttackPerformed;
        }

        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
            swingRoutine = null;
        }

        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (weaponData == null || playerCamera == null) return;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + weaponData.FireRate;
        PerformMeleeHit();

        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
        }

        swingRoutine = StartCoroutine(SwingVisualRoutine());
    }

    private void PerformMeleeHit()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.SphereCast(ray, weaponData.HitRadius, out RaycastHit hit, weaponData.Range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
            if (limb != null)
            {
                limb.TakeLimbDamage(weaponData.Damage);
                Debug.Log($"[MELEE: {weaponData.WeaponName}] Hit {hit.collider.name} for {weaponData.Damage} damage.");
            }
            else
            {
                Debug.Log($"[MELEE: {weaponData.WeaponName}] Hit {hit.collider.name}.");
            }
        }
    }

    private IEnumerator SwingVisualRoutine()
    {
        float halfDuration = swingDuration * 0.5f;
        Vector3 targetPos = initialLocalPos + swingPositionOffset;
        Quaternion targetRot = initialLocalRot * Quaternion.Euler(swingRotationOffset);

        // Forward swing
        float elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = halfDuration > 0f ? Mathf.Clamp01(elapsed / halfDuration) : 1f;
            transform.localPosition = Vector3.Lerp(initialLocalPos, targetPos, t);
            transform.localRotation = Quaternion.Slerp(initialLocalRot, targetRot, t);
            yield return null;
        }

        // Return to rest pose
        elapsed = 0f;
        while (elapsed < halfDuration)
        {
            elapsed += Time.deltaTime;
            float t = halfDuration > 0f ? Mathf.Clamp01(elapsed / halfDuration) : 1f;
            transform.localPosition = Vector3.Lerp(targetPos, initialLocalPos, t);
            transform.localRotation = Quaternion.Slerp(targetRot, initialLocalRot, t);
            yield return null;
        }

        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
        swingRoutine = null;
    }
}