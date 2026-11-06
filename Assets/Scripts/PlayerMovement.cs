using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -19.62f;

    private CharacterController controller;
    private MovementSystem inputActions;

    private Vector2 moveInput;
    private Vector3 moveDirection;
    private Vector3 velocity;
    private bool isGrounded;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        inputActions = new MovementSystem();
    }

    private void OnEnable()
    {
        inputActions.Movement.Enable();
        inputActions.Movement.Jump.performed += OnJump;
    }

    private void OnDisable()
    {
        inputActions.Movement.Jump.performed -= OnJump;
        inputActions.Movement.Disable();
    }

    private void Update()
    {
        CheckGround();
        ReadInput();
        MovePlayer();
        ApplyGravity();
    }

    private void CheckGround()
    {
        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y < 0f)
        {
            velocity.y = -2f;
        }
    }

    private void ReadInput()
    {
        moveInput = inputActions.Movement.Moving.ReadValue<Vector2>();
    }

    private void MovePlayer()
    {
        moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
        controller.Move(moveDirection * moveSpeed * Time.deltaTime);
    }

    private void OnJump(InputAction.CallbackContext context)
    {
        if (isGrounded)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
        }
    }

    private void ApplyGravity()
    {
        velocity.y += gravity * Time.deltaTime;
        controller.Move(velocity * Time.deltaTime);
    }
}