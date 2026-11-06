using UnityEngine;

public class PlayerLook : MonoBehaviour
{
    [Header("Look Settings")]
    [SerializeField] private float mouseSensitivity = 15f;
    [SerializeField] private Transform playerCamera;

    private MovementSystem inputActions;
    private Vector2 lookInput;
    private float xRotation = 0f;

    private void Awake()
    {
        inputActions = new MovementSystem();
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void OnEnable()
    {
        inputActions.Movement.Enable();
    }

    private void OnDisable()
    {
        inputActions.Movement.Disable();
    }

    private void Update()
    {
        ReadInput();
        RotatePlayerAndCamera();
    }

    private void ReadInput()
    {
        lookInput = inputActions.Movement.Look.ReadValue<Vector2>();
    }

    private void RotatePlayerAndCamera()
    {
        float mouseX = lookInput.x * mouseSensitivity * Time.deltaTime;
        float mouseY = lookInput.y * mouseSensitivity * Time.deltaTime;

        xRotation -= mouseY;
        xRotation = Mathf.Clamp(xRotation, -85f, 85f);

        playerCamera.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
        transform.Rotate(Vector3.up * mouseX);
    }
}