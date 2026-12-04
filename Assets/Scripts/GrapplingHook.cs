using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(LineRenderer))]
public class GrapplingHook : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference grappleAction;

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform gunTip;
    [SerializeField] private LayerMask whatIsGrappleable;

    [Header("Hook Settings")]
    [SerializeField] private float maxGrappleDistance = 25f;
    [SerializeField] private float grappleCooldown = 0.5f;

    private LineRenderer lineRenderer;
    private Vector3 hookPoint;
    private bool isHooked;
    private float nextGrappleTime;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.enabled = false;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerMovement == null)
            playerMovement = GetComponentInParent<PlayerMovement>();
    }

    private void OnEnable()
    {
        if (grappleAction != null)
        {
            grappleAction.action.Enable();
            grappleAction.action.performed += OnGrapplePressed;
        }

        if (playerMovement != null)
        {
            playerMovement.OnHookEnd += HandleHookEnded;
        }
    }

    private void OnDisable()
    {
        if (grappleAction != null)
        {
            grappleAction.action.performed -= OnGrapplePressed;
            grappleAction.action.Disable();
        }

        if (playerMovement != null)
        {
            playerMovement.OnHookEnd -= HandleHookEnded;
            playerMovement.StopHook();
        }

        isHooked = false;

        if (lineRenderer != null)
            lineRenderer.enabled = false;
    }

    private void LateUpdate()
    {
        if (isHooked && gunTip != null)
        {
            lineRenderer.SetPosition(0, gunTip.position);
        }
    }

    private void OnGrapplePressed(InputAction.CallbackContext context)
    {
        if (playerMovement == null || playerCamera == null || gunTip == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        bool hitValid = Physics.Raycast(ray, out RaycastHit hit, maxGrappleDistance, whatIsGrappleable);

        if (isHooked)
        {
            if (hitValid && Vector3.Distance(hit.point, hookPoint) >= 1.5f)
            {
                hookPoint = hit.point;
                lineRenderer.SetPosition(0, gunTip.position);
                lineRenderer.SetPosition(1, hookPoint);
                playerMovement.StartHook(hookPoint, maxGrappleDistance);
                return;
            }

            playerMovement.StopHook();
            return;
        }

        if (Time.time < nextGrappleTime || !hitValid) return;

        isHooked = true;
        hookPoint = hit.point;

        lineRenderer.enabled = true;
        lineRenderer.SetPosition(0, gunTip.position);
        lineRenderer.SetPosition(1, hookPoint);

        playerMovement.StartHook(hookPoint, maxGrappleDistance);
    }

    private void HandleHookEnded()
    {
        if (!isHooked) return;

        isHooked = false;
        nextGrappleTime = Time.time + grappleCooldown;
        lineRenderer.enabled = false;
    }
}
