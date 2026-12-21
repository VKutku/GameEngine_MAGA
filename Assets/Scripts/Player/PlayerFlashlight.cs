using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

public class PlayerFlashlight : MonoBehaviour
{
    [Header("Input Settings")]
    [Tooltip("Optional: Assign Action/Flashlight. If left empty, falls back to Keyboard F.")]
    [SerializeField] private InputActionReference toggleAction;

    [Header("References")]
    [SerializeField] private Transform playerCamera;
    [Tooltip("Optional: Assign an existing Spot Light. If empty, one is created automatically.")]
    [SerializeField] private Light flashlight;
    [Tooltip("Assign Assets/Devtricked/LPGHP/URP/Prefabs/Flashlight here.")]
    [SerializeField] private GameObject flashlightModelPrefab;

    [Header("Model Placement (Left Hand)")]
    [SerializeField] private Vector3 modelLocalPosition = new Vector3(-0.32f, -0.24f, 0.52f);
    [SerializeField] private Vector3 modelLocalRotation = Vector3.zero;
    [SerializeField] private Vector3 modelLocalScale = Vector3.one;
    [SerializeField] private Vector3 loweredOffset = new Vector3(0f, -0.35f, -0.1f);
    [SerializeField, Min(1f)] private float modelMoveSpeed = 12f;

    [Header("Auto Spot Light Settings")]
    [SerializeField] private Vector3 lightLocalOffset = new Vector3(-0.28f, -0.20f, 0.65f);
    [SerializeField] private Color lightColor = new Color(1f, 0.957f, 0.87f);
    [SerializeField, Min(1f)] private float lightRange = 38f;
    [SerializeField, Range(10f, 120f)] private float outerSpotAngle = 58f;
    [SerializeField, Range(5f, 100f)] private float innerSpotAngle = 22f;
    [SerializeField, Min(0f)] private float lightIntensity = 40f;
    [SerializeField] private bool castSoftShadows = true;

    [Header("Behavior")]
    [SerializeField] private bool startOn = false;
    [SerializeField, Min(1f)] private float rotationFollowSpeed = 14f;

    [Header("Audio Settings (Optional)")]
    [SerializeField] private AudioClip toggleClip;
    [SerializeField, Range(0f, 1f)] private float toggleVolume = 0.6f;

    public bool IsOn => isOn;
    public event Action<bool> OnFlashlightToggled;

    private AudioSource audioSource;
    private Transform modelInstance;
    private Quaternion currentWorldRotation;
    private bool isOn;

    private void Awake()
    {
        if (playerCamera == null && Camera.main != null)
        {
            playerCamera = Camera.main.transform;
        }

        SetupAudio();
        SetupLight();
        SetupModel();

        if (playerCamera != null)
        {
            currentWorldRotation = playerCamera.rotation;
        }

        SetState(startOn, playSound: false);

        if (modelInstance != null)
        {
            modelInstance.localPosition = isOn ? modelLocalPosition : modelLocalPosition + loweredOffset;
            modelInstance.gameObject.SetActive(isOn);
        }
    }

    private void OnEnable()
    {
        if (toggleAction != null)
        {
            toggleAction.action.Enable();
            toggleAction.action.performed += OnTogglePerformed;
        }
    }

    private void OnDisable()
    {
        if (toggleAction != null)
        {
            toggleAction.action.performed -= OnTogglePerformed;
        }
    }

    private void Update()
    {
        // Fallback to F key if toggleAction is not assigned in Inspector
        if (toggleAction == null && Keyboard.current != null && Keyboard.current.fKey.wasPressedThisFrame)
        {
            SetState(!isOn, playSound: true);
        }

        UpdateModelMotion();
    }

    private void LateUpdate()
    {
        if (!isOn || flashlight == null || playerCamera == null) return;

        currentWorldRotation = Quaternion.Slerp(
            currentWorldRotation,
            playerCamera.rotation,
            rotationFollowSpeed * Time.deltaTime
        );
        flashlight.transform.rotation = currentWorldRotation;
    }

    private void OnTogglePerformed(InputAction.CallbackContext context)
    {
        SetState(!isOn, playSound: true);
    }

    public void SetState(bool enabledState, bool playSound = true)
    {
        isOn = enabledState;

        if (flashlight != null)
        {
            flashlight.enabled = isOn;

            if (isOn && playerCamera != null)
            {
                currentWorldRotation = playerCamera.rotation;
                flashlight.transform.rotation = currentWorldRotation;
            }
        }

        if (isOn && modelInstance != null && !modelInstance.gameObject.activeSelf)
        {
            modelInstance.localPosition = modelLocalPosition + loweredOffset;
            modelInstance.gameObject.SetActive(true);
        }

        if (playSound && toggleClip != null && audioSource != null)
        {
            audioSource.pitch = isOn ? 1.05f : 0.92f;
            audioSource.PlayOneShot(toggleClip, toggleVolume);
        }

        OnFlashlightToggled?.Invoke(isOn);
    }

    private void UpdateModelMotion()
    {
        if (modelInstance == null || !modelInstance.gameObject.activeSelf) return;

        Vector3 targetPos = isOn ? modelLocalPosition : modelLocalPosition + loweredOffset;
        modelInstance.localPosition = Vector3.Lerp(modelInstance.localPosition, targetPos, modelMoveSpeed * Time.deltaTime);
        modelInstance.localRotation = Quaternion.Euler(modelLocalRotation);
        modelInstance.localScale = modelLocalScale;

        if (!isOn && Vector3.SqrMagnitude(modelInstance.localPosition - targetPos) < 0.0004f)
        {
            modelInstance.gameObject.SetActive(false);
        }
    }

    private void SetupAudio()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
        }
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0f;
    }

    private void SetupLight()
    {
        if (flashlight != null || playerCamera == null) return;

        GameObject lightObj = new GameObject("FlashlightSpot");
        lightObj.transform.SetParent(playerCamera, false);
        lightObj.transform.localPosition = lightLocalOffset;
        lightObj.transform.localRotation = Quaternion.identity;

        flashlight = lightObj.AddComponent<Light>();
        flashlight.type = LightType.Spot;
        flashlight.color = lightColor;
        flashlight.range = lightRange;
        flashlight.spotAngle = outerSpotAngle;
        flashlight.innerSpotAngle = innerSpotAngle;
        flashlight.intensity = lightIntensity;
        flashlight.shadows = castSoftShadows ? LightShadows.Soft : LightShadows.None;
    }

    private void SetupModel()
    {
        if (flashlightModelPrefab == null || playerCamera == null) return;

        GameObject spawned = Instantiate(flashlightModelPrefab, playerCamera);
        spawned.name = "FlashlightModel";
        spawned.transform.localPosition = modelLocalPosition;
        spawned.transform.localRotation = Quaternion.Euler(modelLocalRotation);
        spawned.transform.localScale = modelLocalScale;

        // Remove colliders so the held model never interferes with player movement or raycasts
        Collider[] colliders = spawned.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < colliders.Length; i++)
        {
            Destroy(colliders[i]);
        }

        // Prevent the flashlight mesh from casting shadows onto its own light beam
        Renderer[] renderers = spawned.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].shadowCastingMode = ShadowCastingMode.Off;
        }

        modelInstance = spawned.transform;
    }
}
