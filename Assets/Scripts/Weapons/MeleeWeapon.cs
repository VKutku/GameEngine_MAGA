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

    [Header("Swing Motion Settings")]
    [SerializeField] private bool alternateSwing = false;
    [SerializeField] private Vector3 windupPositionOffset = new Vector3(0.08f, 0.12f, -0.06f);
    [SerializeField] private Vector3 windupRotationOffset = new Vector3(-30f, 20f, -20f);
    [SerializeField] private Vector3 slashPositionOffset = new Vector3(-0.28f, -0.14f, 0.22f);
    [SerializeField] private Vector3 slashRotationOffset = new Vector3(45f, -55f, 35f);

    [Header("Swing Timing")]
    [SerializeField, Min(0.01f)] private float windupDuration = 0.08f;
    [SerializeField, Min(0.01f)] private float slashDuration = 0.09f;
    [SerializeField, Min(0.01f)] private float recoveryDuration = 0.22f;
    [SerializeField, Min(0f)] private float hitStopDuration = 0.035f;

    [Header("Equip Motion Settings")]
    [SerializeField] private Vector3 equipStartPosOffset = new Vector3(0f, -0.35f, -0.08f);
    [SerializeField] private Vector3 equipStartRotOffset = new Vector3(40f, 0f, -15f);
    [SerializeField, Min(0.05f)] private float equipDuration = 0.22f;

    public WeaponData Data => weaponData;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;
    private float nextAttackTime;
    private bool reverseNextSwing;
    private Coroutine swingRoutine;
    private WaitForSeconds hitStopWait;
    private AudioSource audioSource;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;

        if (hitStopDuration > 0f)
        {
            hitStopWait = new WaitForSeconds(hitStopDuration);
        }

        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void OnEnable()
    {
        reverseNextSwing = false;
        nextAttackTime = Mathf.Max(nextAttackTime, Time.time + equipDuration);
        swingRoutine = StartCoroutine(EquipRoutine());

        if (Time.time > 0.1f && weaponData != null)
        {
            PlayClip(weaponData.EquipClip, weaponData.SecondaryVolume, false);
        }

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

        reverseNextSwing = false;
        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
    }

    private void OnAttackPerformed(InputAction.CallbackContext context)
    {
        if (weaponData == null || playerCamera == null) return;
        if (Time.time < nextAttackTime) return;

        nextAttackTime = Time.time + weaponData.FireRate;

        if (swingRoutine != null)
        {
            StopCoroutine(swingRoutine);
        }

        bool useReverse = alternateSwing && reverseNextSwing;
        if (alternateSwing)
        {
            reverseNextSwing = !reverseNextSwing;
        }

        swingRoutine = StartCoroutine(SwingRoutine(useReverse));
    }

    private bool PerformMeleeHit()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (Physics.SphereCast(ray, weaponData.HitRadius, out RaycastHit hit, weaponData.Range, hitLayers, QueryTriggerInteraction.Ignore))
        {
            PlayClip(weaponData.HitClip, weaponData.AttackVolume, true);

            ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
            if (limb != null)
            {
                limb.TakeLimbDamage(weaponData.Damage, hit.point, hit.normal);
                Debug.Log($"[MELEE: {weaponData.WeaponName}] Hit {hit.collider.name} for {weaponData.Damage} damage.");
                return true;
            }
            else
            {
                Debug.Log($"[MELEE: {weaponData.WeaponName}] Hit {hit.collider.name}.");
            }
        }

        return false;
    }

    private IEnumerator SwingRoutine(bool reverse)
    {
        Vector3 startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;

        Vector3 windPos;
        Vector3 slashPos;
        Quaternion windRot;
        Quaternion slashRot;

        if (!reverse)
        {
            windPos = initialLocalPos + windupPositionOffset;
            slashPos = initialLocalPos + slashPositionOffset;
            windRot = Quaternion.Euler(windupRotationOffset) * initialLocalRot;
            slashRot = Quaternion.Euler(slashRotationOffset) * initialLocalRot;
        }
        else
        {
            windPos = initialLocalPos + new Vector3(slashPositionOffset.x, windupPositionOffset.y, windupPositionOffset.z);
            slashPos = initialLocalPos + new Vector3(windupPositionOffset.x, slashPositionOffset.y, slashPositionOffset.z);
            windRot = Quaternion.Euler(windupRotationOffset.x, slashRotationOffset.y, slashRotationOffset.z) * initialLocalRot;
            slashRot = Quaternion.Euler(slashRotationOffset.x, windupRotationOffset.y, windupRotationOffset.z) * initialLocalRot;
        }

        // 1. Wind-up
        float elapsed = 0f;
        while (elapsed < windupDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / windupDuration);
            float ease = 1f - (1f - t) * (1f - t);

            transform.localPosition = Vector3.Lerp(startPos, windPos, ease);
            transform.localRotation = Quaternion.Slerp(startRot, windRot, ease);
            yield return null;
        }

        // 2. Fast Slash + Hit at sweet spot
        elapsed = 0f;
        PlayClip(weaponData.AttackClip, weaponData.AttackVolume, true);
        bool hasDealtHit = false;
        while (elapsed < slashDuration)
        {
            elapsed += Time.deltaTime;
            float rawT = Mathf.Clamp01(elapsed / slashDuration);
            float snapT = Mathf.Pow(rawT, 0.6f);

            transform.localPosition = Vector3.Lerp(windPos, slashPos, snapT);
            transform.localRotation = Quaternion.Slerp(windRot, slashRot, snapT);

            if (!hasDealtHit && rawT >= 0.45f)
            {
                hasDealtHit = true;
                bool hitZombie = PerformMeleeHit();
                if (hitZombie && hitStopWait != null)
                {
                    yield return hitStopWait;
                }
            }

            yield return null;
        }

        // 3. Smooth Recovery
        elapsed = 0f;
        while (elapsed < recoveryDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / recoveryDuration);
            float smooth = t * t * (3f - 2f * t);

            transform.localPosition = Vector3.Lerp(slashPos, initialLocalPos, smooth);
            transform.localRotation = Quaternion.Slerp(slashRot, initialLocalRot, smooth);
            yield return null;
        }

        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
        swingRoutine = null;
    }

    private IEnumerator EquipRoutine()
    {
        Vector3 startPos = initialLocalPos + equipStartPosOffset;
        Quaternion startRot = Quaternion.Euler(equipStartRotOffset) * initialLocalRot;

        transform.localPosition = startPos;
        transform.localRotation = startRot;

        float elapsed = 0f;
        while (elapsed < equipDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / equipDuration);
            float easeOut = 1f - Mathf.Pow(1f - t, 3f);

            transform.localPosition = Vector3.Lerp(startPos, initialLocalPos, easeOut);
            transform.localRotation = Quaternion.Slerp(startRot, initialLocalRot, easeOut);
            yield return null;
        }

        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
        swingRoutine = null;
    }

    private void PlayClip(AudioClip clip, float volume, bool randomizePitch)
    {
        if (clip == null || audioSource == null) return;

        audioSource.pitch = randomizePitch ? Random.Range(0.94f, 1.06f) : 1f;
        audioSource.PlayOneShot(clip, volume);
    }
}