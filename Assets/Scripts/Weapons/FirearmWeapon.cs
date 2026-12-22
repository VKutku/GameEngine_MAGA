using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class FirearmWeapon : MonoBehaviour
{
    [Header("Weapon Data")]
    [SerializeField] private WeaponData weaponData;

    [Header("Input Settings")]
    [SerializeField] private InputActionReference fireAction;
    [SerializeField] private InputActionReference reloadAction;

    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform firePoint;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Visual Effects")]
    [SerializeField] private LineRenderer bulletTrail;
    [SerializeField] private float trailDuration = 0.05f;
    [SerializeField] private float tracerSpeed = 180f;
    [SerializeField] private float tracerLength = 4f;
    [SerializeField] private ParticleSystem muzzleFlash;

    [Header("Procedural Motion Settings")]
    [SerializeField] private Vector3 reloadPositionOffset = new Vector3(0f, -0.14f, -0.04f);
    [SerializeField] private Vector3 reloadRotationOffset = new Vector3(35f, 15f, -20f);
    [SerializeField] private float motionLerpSpeed = 14f;

    [Header("Weapon Animator")]
    [SerializeField] private Animator weaponAnimator;
    [SerializeField] private bool hasFireAnimation = false;

    [Header("Equip Motion Settings")]
    [SerializeField] private Vector3 equipStartPosOffset = new Vector3(0f, -0.35f, -0.08f);
    [SerializeField] private Vector3 equipStartRotOffset = new Vector3(40f, 0f, -15f);
    [SerializeField, Min(0.05f)] private float equipDuration = 0.25f;
    [SerializeField, Min(1f)] private float equipLerpSpeed = 12f;

    private static readonly int ReloadAnimHash = Animator.StringToHash("Reload");
    private static readonly int FireAnimHash = Animator.StringToHash("Fire");

    public static bool UnlimitedAmmo { get; set; }
    public WeaponData Data => weaponData;
    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => isReloading;

    public void RefreshAmmoDisplay()
    {
        if (UnlimitedAmmo && weaponData != null)
            currentAmmo = weaponData.MagazineSize;
        NotifyAmmoChanged();
    }

    // (currentMagazineAmmo, reserveAmmo -> -1 means unlimited)
    public event Action<int, int> OnAmmoChanged;
    public event Action<bool> OnReloadStateChanged;

    private PlayerInventory playerInventory;
    private AudioSource audioSource;
    private int currentAmmo;
    private float nextFireTime;
    private bool isReloading;
    private Coroutine reloadRoutine;
    private Coroutine trailRoutine;
    private Vector3[] trailPoints;
    private Vector3[] animatedTrailPoints;
    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;
    private float currentKickBack;
    private float currentKickUp;
    private float equipFinishTime;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        playerInventory = GetComponentInParent<PlayerInventory>();

        if (weaponData != null)
        {
            currentAmmo = weaponData.MagazineSize;
            trailPoints = new Vector3[weaponData.PelletsPerShot * 2];
            animatedTrailPoints = new Vector3[weaponData.PelletsPerShot * 2];
        }

        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;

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
        ResetProceduralMotion();
        StartEquipMotion();

        if (fireAction != null)
        {
            fireAction.action.Enable();
            fireAction.action.performed += OnFirePerformed;
        }

        if (reloadAction != null)
        {
            reloadAction.action.Enable();
            reloadAction.action.performed += OnReloadPerformed;
        }

        if (bulletTrail != null)
        {
            bulletTrail.enabled = false;
        }

        NotifyAmmoChanged();
    }

    private void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.action.performed -= OnFirePerformed;
        }

        if (reloadAction != null)
        {
            reloadAction.action.performed -= OnReloadPerformed;
        }

        CancelReload();

        if (trailRoutine != null)
        {
            StopCoroutine(trailRoutine);
            trailRoutine = null;
        }

        if (bulletTrail != null)
        {
            bulletTrail.enabled = false;
        }

        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        ResetProceduralMotion();
    }

    private void Update()
    {
        UpdateProceduralMotion();

        if (weaponData == null || weaponData.FireMode != FireMode.FullAuto) return;
        if (fireAction == null || !fireAction.action.IsPressed()) return;

        TryShoot();
    }

    private void OnFirePerformed(InputAction.CallbackContext context)
    {
        if (weaponData == null || weaponData.FireMode != FireMode.SemiAuto) return;

        TryShoot();
    }

    private void OnReloadPerformed(InputAction.CallbackContext context)
    {
        TryStartReload();
    }

    private void TryShoot()
    {
        if (weaponData == null || playerCamera == null) return;
        if (isReloading) return;
        if (Time.time < nextFireTime) return;

        if (UnlimitedAmmo)
            currentAmmo = weaponData.MagazineSize;

        if (currentAmmo <= 0)
        {
            if (!TryStartReload())
            {
                nextFireTime = Time.time + 0.25f;
                PlayOneShotClip(weaponData.EmptyClip, weaponData.SecondaryVolume, false);
            }
            return;
        }

        nextFireTime = Time.time + weaponData.FireRate;
        if (!UnlimitedAmmo)
            currentAmmo--;
        Shoot();
        PlayOneShotClip(weaponData.AttackClip, weaponData.AttackVolume, true);

        if (muzzleFlash != null)
        {
            muzzleFlash.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            muzzleFlash.Play(true);
        }

        ApplyRecoilKick();
            
        if (hasFireAnimation && weaponAnimator != null)
        {
            weaponAnimator.SetTrigger(FireAnimHash);
        }
        
        NotifyAmmoChanged();
    }

    private void Shoot()
    {
        int pellets = weaponData.PelletsPerShot;
        Vector3 muzzlePos = firePoint != null ? firePoint.position : playerCamera.transform.position;

        for (int i = 0; i < pellets; i++)
        {
            Ray ray = GetShotRay();
            Vector3 hitPoint;

            if (Physics.Raycast(ray, out RaycastHit hit, weaponData.Range, hitLayers))
            {
                hitPoint = hit.point;

                ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
                if (limb != null)
                {
                    limb.TakeLimbDamage(weaponData.Damage, hit.point, hit.normal);
                }
            }
            else
            {
                hitPoint = ray.GetPoint(weaponData.Range);
            }

            if (trailPoints != null && i * 2 + 1 < trailPoints.Length)
            {
                trailPoints[i * 2] = muzzlePos;
                trailPoints[i * 2 + 1] = hitPoint;
            }
        }

        if (bulletTrail != null && firePoint != null && trailPoints != null)
        {
            if (trailRoutine != null)
            {
                StopCoroutine(trailRoutine);
            }

            trailRoutine = StartCoroutine(SpawnTrail());
        }

        Debug.Log($"[WEAPON: {weaponData.WeaponName}] Fired | Ammo: {currentAmmo}/{weaponData.MagazineSize} | Reserve: {GetReserveAmmoDisplay()}");
    }

    private Ray GetShotRay()
    {
        Ray centerRay = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));

        if (weaponData.SpreadAngle <= 0f)
        {
            return centerRay;
        }

        float spreadX = UnityEngine.Random.Range(-weaponData.SpreadAngle, weaponData.SpreadAngle);
        float spreadY = UnityEngine.Random.Range(-weaponData.SpreadAngle, weaponData.SpreadAngle);
        Quaternion spreadRotation = Quaternion.Euler(spreadY, spreadX, 0f);
        Vector3 spreadDir = playerCamera.transform.rotation * spreadRotation * Vector3.forward;

        return new Ray(centerRay.origin, spreadDir);
    }

    public bool TryStartReload()
    {
        if (weaponData == null || isReloading) return false;
        if (currentAmmo >= weaponData.MagazineSize) return false;

        if (weaponData.AmmoItem != null)
        {
            int availableReserve = GetReserveAmmo();
            if (availableReserve <= 0)
            {
                Debug.Log($"[WEAPON: {weaponData.WeaponName}] Out of reserve ammo!");
                return false;
            }
        }

        reloadRoutine = StartCoroutine(ReloadRoutine());
        return true;
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        OnReloadStateChanged?.Invoke(true);
        
        if (weaponAnimator != null)
        {
            weaponAnimator.SetTrigger(ReloadAnimHash);
        }

        PlayReloadClip();
        Debug.Log($"[WEAPON: {weaponData.WeaponName}] Reloading ({weaponData.ReloadTime}s)...");

        yield return new WaitForSeconds(weaponData.ReloadTime);

        StopReloadClip();

        int ammoNeeded = weaponData.MagazineSize - currentAmmo;

        if (UnlimitedAmmo || weaponData.AmmoItem == null)
        {
            currentAmmo = weaponData.MagazineSize;
        }
        else if (playerInventory != null)
        {
            int consumed = playerInventory.ConsumeItem(weaponData.AmmoItem, ammoNeeded);
            currentAmmo += consumed;
        }

        isReloading = false;
        reloadRoutine = null;
        OnReloadStateChanged?.Invoke(false);
        NotifyAmmoChanged();

        Debug.Log($"[WEAPON: {weaponData.WeaponName}] Reload complete | Ammo: {currentAmmo}/{weaponData.MagazineSize} | Reserve: {GetReserveAmmoDisplay()}");
    }

    private void CancelReload()
    {
        if (!isReloading) return;

        if (reloadRoutine != null)
        {
            StopCoroutine(reloadRoutine);
            reloadRoutine = null;
        }

        if (weaponAnimator != null)
        {
            weaponAnimator.ResetTrigger(ReloadAnimHash);
        }

        StopReloadClip();
        isReloading = false;
        OnReloadStateChanged?.Invoke(false);
    }

    public int GetReserveAmmo()
    {
        if (UnlimitedAmmo || weaponData == null || weaponData.AmmoItem == null)
            return -1;

        return playerInventory != null ? playerInventory.GetItemCount(weaponData.AmmoItem) : 0;
    }

    private string GetReserveAmmoDisplay()
    {
        int reserve = GetReserveAmmo();
        return reserve < 0 ? "INF" : reserve.ToString();
    }

    private void NotifyAmmoChanged()
    {
        OnAmmoChanged?.Invoke(currentAmmo, GetReserveAmmo());
    }

    private IEnumerator SpawnTrail()
    {
        bulletTrail.positionCount = trailPoints.Length;
        bulletTrail.enabled = true;

        if (weaponData.PelletsPerShot == 1)
        {
            Vector3 start = trailPoints[0];
            Vector3 end = trailPoints[1];
            float distance = Vector3.Distance(start, end);
            Vector3 dir = distance > 0.001f ? (end - start) / distance : firePoint.forward;

            float effectiveLength = Mathf.Min(tracerLength, distance * 0.5f);
            float duration = Mathf.Clamp(distance / tracerSpeed, 0.035f, trailDuration);

            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);
                float travel = t * (distance + effectiveLength);

                float headDist = Mathf.Min(travel, distance);
                float tailDist = Mathf.Max(0f, travel - effectiveLength);

                animatedTrailPoints[0] = start + dir * tailDist;
                animatedTrailPoints[1] = start + dir * headDist;
                bulletTrail.SetPositions(animatedTrailPoints);

                yield return null;
            }
        }
        else
        {
            float elapsed = 0f;
            float expandDuration = trailDuration * 0.5f;

            while (elapsed < trailDuration)
            {
                elapsed += Time.deltaTime;
                float t = expandDuration > 0f ? Mathf.Clamp01(elapsed / expandDuration) : 1f;

                for (int i = 0; i < weaponData.PelletsPerShot; i++)
                {
                    int idx = i * 2;
                    animatedTrailPoints[idx] = trailPoints[idx];
                    animatedTrailPoints[idx + 1] = Vector3.Lerp(trailPoints[idx], trailPoints[idx + 1], t);
                }

                bulletTrail.SetPositions(animatedTrailPoints);
                yield return null;
            }
        }

        bulletTrail.enabled = false;
        trailRoutine = null;
    }

        private void ApplyRecoilKick()
    {
        if (weaponData == null) return;

        currentKickBack = Mathf.Min(currentKickBack + weaponData.RecoilKickBack, weaponData.RecoilKickBack * 2.5f);
        currentKickUp = Mathf.Min(currentKickUp + weaponData.RecoilKickUp, weaponData.RecoilKickUp * 3f);
    }

    private void UpdateProceduralMotion()
    {
        float returnSpeed = weaponData != null ? weaponData.RecoilReturnSpeed : 12f;
        currentKickBack = Mathf.Lerp(currentKickBack, 0f, returnSpeed * Time.deltaTime);
        currentKickUp = Mathf.Lerp(currentKickUp, 0f, returnSpeed * Time.deltaTime);

        Vector3 targetPos;
        Quaternion targetRot;

        if (isReloading)
        {
            targetPos = initialLocalPos + reloadPositionOffset;
            targetRot = Quaternion.Euler(reloadRotationOffset) * initialLocalRot;
        }
        else
        {
            targetPos = initialLocalPos + new Vector3(0f, 0f, -currentKickBack);
            targetRot = Quaternion.Euler(-currentKickUp, 0f, 0f) * initialLocalRot;
        }

        float activeLerpSpeed = Time.time < equipFinishTime ? equipLerpSpeed : motionLerpSpeed;
        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, activeLerpSpeed * Time.deltaTime);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, activeLerpSpeed * Time.deltaTime);
    }

    private void ResetProceduralMotion()
    {
        currentKickBack = 0f;
        currentKickUp = 0f;
        transform.localPosition = initialLocalPos;
        transform.localRotation = initialLocalRot;
    }

    private void StartEquipMotion()
    {
        equipFinishTime = Time.time + equipDuration;
        nextFireTime = Mathf.Max(nextFireTime, equipFinishTime);
        transform.localPosition = initialLocalPos + equipStartPosOffset;
        transform.localRotation = Quaternion.Euler(equipStartRotOffset) * initialLocalRot;

        if (Time.time > 0.1f && weaponData != null)
        {
            PlayOneShotClip(weaponData.EquipClip, weaponData.SecondaryVolume, false);
        }
    }

    private void PlayOneShotClip(AudioClip clip, float volume, bool randomizePitch)
    {
        if (clip == null || audioSource == null) return;

        audioSource.pitch = randomizePitch ? UnityEngine.Random.Range(0.96f, 1.04f) : 1f;
        audioSource.PlayOneShot(clip, volume);
    }

    private void PlayReloadClip()
    {
        if (weaponData == null || weaponData.ReloadClip == null || audioSource == null) return;

        audioSource.pitch = 1f;
        audioSource.clip = weaponData.ReloadClip;
        audioSource.volume = weaponData.SecondaryVolume;
        audioSource.Play();
    }

    private void StopReloadClip()
    {
        if (audioSource != null && audioSource.isPlaying && weaponData != null && audioSource.clip == weaponData.ReloadClip)
        {
            audioSource.Stop();
        }
    }
}