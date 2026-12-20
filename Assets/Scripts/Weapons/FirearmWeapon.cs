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

    public WeaponData Data => weaponData;
    public int CurrentAmmo => currentAmmo;
    public bool IsReloading => isReloading;

    // (currentMagazineAmmo, reserveAmmo -> -1 means unlimited)
    public event Action<int, int> OnAmmoChanged;
    public event Action<bool> OnReloadStateChanged;

    private PlayerInventory playerInventory;
    private int currentAmmo;
    private float nextFireTime;
    private bool isReloading;
    private Coroutine reloadRoutine;
    private Coroutine trailRoutine;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = Camera.main;

        playerInventory = GetComponentInParent<PlayerInventory>();

        if (weaponData != null)
        {
            currentAmmo = weaponData.MagazineSize;
        }
    }

    private void OnEnable()
    {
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
    }

    private void Update()
    {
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

        if (currentAmmo <= 0)
        {
            TryStartReload();
            return;
        }

        nextFireTime = Time.time + weaponData.FireRate;
        currentAmmo--;
        Shoot();
        NotifyAmmoChanged();
    }

    private void Shoot()
    {
        int pellets = weaponData.PelletsPerShot;
        Vector3 lastTrailPoint = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)).GetPoint(weaponData.Range);

        for (int i = 0; i < pellets; i++)
        {
            Ray ray = GetShotRay();

            if (Physics.Raycast(ray, out RaycastHit hit, weaponData.Range, hitLayers))
            {
                lastTrailPoint = hit.point;

                ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
                if (limb != null)
                {
                    limb.TakeLimbDamage(weaponData.Damage);
                }
            }
            else if (i == 0)
            {
                lastTrailPoint = ray.GetPoint(weaponData.Range);
            }
        }

        if (bulletTrail != null && firePoint != null)
        {
            if (trailRoutine != null)
            {
                StopCoroutine(trailRoutine);
            }

            trailRoutine = StartCoroutine(SpawnTrail(lastTrailPoint));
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

    public void TryStartReload()
    {
        if (weaponData == null || isReloading) return;
        if (currentAmmo >= weaponData.MagazineSize) return;

        if (weaponData.AmmoItem != null)
        {
            int availableReserve = GetReserveAmmo();
            if (availableReserve <= 0)
            {
                Debug.Log($"[WEAPON: {weaponData.WeaponName}] Out of reserve ammo!");
                return;
            }
        }

        reloadRoutine = StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        isReloading = true;
        OnReloadStateChanged?.Invoke(true);
        Debug.Log($"[WEAPON: {weaponData.WeaponName}] Reloading ({weaponData.ReloadTime}s)...");

        yield return new WaitForSeconds(weaponData.ReloadTime);

        int ammoNeeded = weaponData.MagazineSize - currentAmmo;

        if (weaponData.AmmoItem == null)
        {
            // Unlimited reserve ammo (e.g., Revolver)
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

        isReloading = false;
        OnReloadStateChanged?.Invoke(false);
    }

    public int GetReserveAmmo()
    {
        if (weaponData == null || weaponData.AmmoItem == null)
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

    private IEnumerator SpawnTrail(Vector3 hitPoint)
    {
        bulletTrail.enabled = true;
        bulletTrail.SetPosition(0, firePoint.position);
        bulletTrail.SetPosition(1, hitPoint);

        yield return new WaitForSeconds(trailDuration);

        bulletTrail.enabled = false;
        trailRoutine = null;
    }
}