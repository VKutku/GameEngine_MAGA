using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private InputActionReference fireAction;

    [Header("Raycast & Weapon Settings")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform firePoint;
    [SerializeField] private float damage = 24f;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float range = 100f;
    [SerializeField] private LayerMask hitLayers = ~0;

    [Header("Visual Effects")]
    [SerializeField] private LineRenderer bulletTrail;
    [SerializeField] private float trailDuration = 0.05f;

    private float nextFireTime = 0f;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }
    }

    private void OnEnable()
    {
        if (fireAction != null)
        {
            fireAction.action.Enable();
            fireAction.action.performed += OnFirePerformed;
        }
    }

    private void OnDisable()
    {
        if (fireAction != null)
        {
            fireAction.action.performed -= OnFirePerformed;
            fireAction.action.Disable();
        }
    }

    private void OnFirePerformed(InputAction.CallbackContext context)
    {
        if (Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    private void Shoot()
    {
        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        Vector3 targetPoint;

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitLayers))
        {
            targetPoint = hit.point;

            ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
            if (limb != null)
            {
                limb.TakeLimbDamage(damage);
            }
        }
        else
        {
            targetPoint = ray.GetPoint(range);
        }

        if (bulletTrail != null && firePoint != null)
        {
            StartCoroutine(SpawnTrail(targetPoint));
        }
    }

    private IEnumerator SpawnTrail(Vector3 hitPoint)
    {
        bulletTrail.enabled = true;
        bulletTrail.SetPosition(0, firePoint.position);
        bulletTrail.SetPosition(1, hitPoint);

        yield return new WaitForSeconds(trailDuration);

        bulletTrail.enabled = false;
    }
}