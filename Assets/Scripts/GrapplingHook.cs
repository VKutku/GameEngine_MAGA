using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[RequireComponent(typeof(LineRenderer))]
public class GrapplingHook : MonoBehaviour
{
    [Header("Input")]
    [SerializeField] private InputActionReference grappleAction;
    [SerializeField] private InputActionReference releaseAction;

    [Header("References")]
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private Camera playerCamera;
    [SerializeField] private Transform gunTip;
    [SerializeField] private LayerMask whatIsGrappleable;

    [Header("Hook Settings")]
    [SerializeField] private float maxGrappleDistance = 25f;
    [SerializeField] private float grappleCooldown = 2.5f;
    [SerializeField] private float airChainCooldown = 0.25f;
    [SerializeField] private float staminaCost = 15f;
    [SerializeField] private int maxAirGrapples = 1;
    [SerializeField] private float ropeLaunchDuration = 0.09f;

    [Header("Game Feel - Crosshair Feedback")]
    [SerializeField] private Image crosshairImage;
    [SerializeField] private Color defaultCrosshairColor = Color.white;
    [SerializeField] private Color validTargetColor = Color.green;
    [SerializeField] private Color unavailableColor = Color.red;

    [Header("Game Feel - Dynamic FOV")]
    [SerializeField] private float maxGrappleFOV = 70f;
    [SerializeField] private float fovLerpSpeed = 8f;

    [Header("Audio Settings")]
    [SerializeField] private AudioClip grappleLaunchClip;
    [SerializeField, Range(0f, 1f)] private float launchVolume = 0.8f;

    private LineRenderer lineRenderer;
    private AudioSource audioSource;
    private Coroutine launchRoutine;
    private Vector3 hookPoint;
    private bool isLaunching;
    private bool isHooked;
    private int airGrapplesUsed;
    private float nextGrappleTime;
    private float defaultFOV = 60f;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
        lineRenderer.useWorldSpace = true;
        lineRenderer.enabled = false;

        if (playerCamera == null)
            playerCamera = Camera.main;

        if (playerCamera != null)
            defaultFOV = playerCamera.fieldOfView;

        if (playerMovement == null)
            playerMovement = GetComponentInParent<PlayerMovement>();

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
        if (grappleAction != null)
        {
            grappleAction.action.Enable();
            grappleAction.action.performed += OnGrapplePressed;
        }

        if (releaseAction != null)
        {
            releaseAction.action.Enable();
            releaseAction.action.performed += OnReleasePressed;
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
        }

        if (releaseAction != null)
        {
            releaseAction.action.performed -= OnReleasePressed;
        }

        if (launchRoutine != null)
        {
            StopCoroutine(launchRoutine);
            launchRoutine = null;
        }

        if (playerMovement != null)
        {
            playerMovement.OnHookEnd -= HandleHookEnded;
            playerMovement.StopHook();
        }

        isLaunching = false;
        isHooked = false;

        if (lineRenderer != null)
            lineRenderer.enabled = false;

        if (crosshairImage != null)
            crosshairImage.color = defaultCrosshairColor;

        if (playerCamera != null)
            playerCamera.fieldOfView = defaultFOV;
    }

    private void Update()
    {
        if (playerMovement == null) return;

        if (playerMovement.IsGrounded && !isHooked && !isLaunching)
        {
            airGrapplesUsed = 0;
        }

        if (isHooked && grappleAction != null)
        {
            playerMovement.SetHookClimbInput(grappleAction.action.IsPressed());
        }

        UpdateCrosshair();
        UpdateDynamicFOV();
    }

    private void LateUpdate()
    {
        if (isHooked && gunTip != null)
        {
            lineRenderer.SetPosition(0, gunTip.position);
            lineRenderer.SetPosition(1, hookPoint);
        }
    }

    private void OnGrapplePressed(InputAction.CallbackContext context)
    {
        if (isHooked || isLaunching) return;
        if (!CanUseGrapple()) return;
        if (playerMovement == null || playerCamera == null || gunTip == null) return;

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        if (!Physics.Raycast(ray, out RaycastHit hit, maxGrappleDistance, whatIsGrappleable))
            return;

        if (!playerMovement.TrySpendStamina(staminaCost))
            return;
            
        if (!playerMovement.IsGrounded)
        {
            airGrapplesUsed++;
        }
        if (grappleLaunchClip != null && audioSource != null)
        {
            audioSource.PlayOneShot(grappleLaunchClip, launchVolume);
        }

        launchRoutine = StartCoroutine(LaunchHookRoutine(hit.point));
    }

    private void OnReleasePressed(InputAction.CallbackContext context)
    {
        if (isLaunching)
        {
            CancelLaunch();
            return;
        }

        if (isHooked && playerMovement != null)
        {
            playerMovement.StopHook();
        }
    }

    private IEnumerator LaunchHookRoutine(Vector3 targetPoint)
    {
        isLaunching = true;
        hookPoint = targetPoint;
        lineRenderer.enabled = true;

        float elapsed = 0f;
        while (elapsed < ropeLaunchDuration)
        {
            elapsed += Time.deltaTime;
            float t = ropeLaunchDuration > 0f ? Mathf.Clamp01(elapsed / ropeLaunchDuration) : 1f;
            Vector3 currentTip = Vector3.Lerp(gunTip.position, hookPoint, t);

            lineRenderer.SetPosition(0, gunTip.position);
            lineRenderer.SetPosition(1, currentTip);
            yield return null;
        }

        isLaunching = false;
        isHooked = true;
        launchRoutine = null;

        lineRenderer.SetPosition(0, gunTip.position);
        lineRenderer.SetPosition(1, hookPoint);

        playerMovement.StartHook(hookPoint, maxGrappleDistance);
    }

    private void CancelLaunch()
    {
        if (launchRoutine != null)
        {
            StopCoroutine(launchRoutine);
            launchRoutine = null;
        }

        isLaunching = false;
        lineRenderer.enabled = false;
        ApplyCooldown();
    }

    private void HandleHookEnded()
    {
        if (!isHooked) return;

        isHooked = false;
        lineRenderer.enabled = false;
        ApplyCooldown();
    }

    private void ApplyCooldown()
    {
        bool canChainInAir = !playerMovement.IsGrounded && airGrapplesUsed < maxAirGrapples;
        float cooldown = canChainInAir ? airChainCooldown : grappleCooldown;
        nextGrappleTime = Time.time + cooldown;
    }

    private bool CanUseGrapple()
    {
        if (playerMovement == null) return false;
        if (Time.time < nextGrappleTime) return false;
        if (!playerMovement.IsGrounded && airGrapplesUsed >= maxAirGrapples) return false;
        if (!playerMovement.CanSpendStamina(staminaCost)) return false;

        return true;
    }

    private void UpdateCrosshair()
    {
        if (crosshairImage == null || playerCamera == null) return;

        if (isHooked || isLaunching)
        {
            crosshairImage.color = validTargetColor;
            return;
        }

        if (!CanUseGrapple())
        {
            crosshairImage.color = unavailableColor;
            return;
        }

        Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        bool hasValidTarget = Physics.Raycast(ray, maxGrappleDistance, whatIsGrappleable);
        crosshairImage.color = hasValidTarget ? validTargetColor : defaultCrosshairColor;
    }

    private void UpdateDynamicFOV()
    {
        if (playerCamera == null || playerMovement == null) return;

        float targetFOV = defaultFOV;
        if (isHooked)
        {
            float speedFactor = Mathf.Clamp01(playerMovement.CurrentSpeed / 20f);
            targetFOV = Mathf.Lerp(defaultFOV, maxGrappleFOV, speedFactor);
        }

        playerCamera.fieldOfView = Mathf.Lerp(playerCamera.fieldOfView, targetFOV, fovLerpSpeed * Time.deltaTime);
    }
}