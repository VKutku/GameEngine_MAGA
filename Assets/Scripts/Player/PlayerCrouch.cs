using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerCrouch : MonoBehaviour
{
    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float standingHeight = 2f;

    private MovementSystem inputActions;
    private CharacterController controller;
    private PlayerMovement playerMovement;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        playerMovement = GetComponent<PlayerMovement>();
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
        bool shouldBeLow = inputActions.Movement.Crouch.IsPressed() || (playerMovement != null && playerMovement.IsSliding);
        float targetHeight = shouldBeLow ? crouchHeight : standingHeight;
        controller.height = Mathf.Lerp(controller.height, targetHeight, 12f * Time.deltaTime);
    }
}