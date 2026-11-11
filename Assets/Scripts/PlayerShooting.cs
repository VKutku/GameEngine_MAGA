using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    [Header("Input Settings")]
    [SerializeField] private InputActionReference fireAction;

    [Header("Raycast & Weapon Settings")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float damage = 24f;
    [SerializeField] private float fireRate = 0.2f;
    [SerializeField] private float range = 100f;
    [SerializeField] private LayerMask hitLayers = ~0;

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

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitLayers))
        {
            Debug.DrawLine(ray.origin, hit.point, Color.red, 1f);

            ZombieLimb limb = hit.collider.GetComponent<ZombieLimb>();
            if (limb != null)
            {
                limb.TakeLimbDamage(damage);
            }
        }
    }
}