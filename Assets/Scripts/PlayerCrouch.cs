using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCrouch : MonoBehaviour
{
    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float standingHeight = 2f;

    private MovementSystem inputActions;
    private CharacterController controller;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        inputActions = new MovementSystem();

        if (controller != null)
        {
            standingHeight = controller.height;
        }
    }

    private void OnEnable()
    {
        inputActions.Movement.Enable();
    }

    private void OnDisable()
    {
        inputActions.Movement.Disable();
    }

    void Update()
    {
        HandleCrouch();
    }

    void HandleCrouch()
    {
        // Sadece yüksekliği değiştiriyoruz, merkezi ve konumu ellemiyoruz
        if (inputActions.Movement.Crouch.IsPressed())
        {
            controller.height = crouchHeight;
        }
        else
        {
            controller.height = standingHeight;
        }
    }
}