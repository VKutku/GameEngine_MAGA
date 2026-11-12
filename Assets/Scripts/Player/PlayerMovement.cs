using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Stamina Settings")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float currentStamina;
    [SerializeField] private float staminaDrainRate = 25f;
    [SerializeField] private float staminaRegenRate = 20f;
    [SerializeField] private float minStaminaToSprint = 20f;
    
    private bool isExhausted = false;

    private CharacterController controller;
    private MovementSystem inputActions;
    private StaminaUI staminaUI;

    private Vector2 moveInput;
    private Vector3 moveDirection;
    private Vector3 velocity;
    private bool isGrounded;
    private bool isSprinting;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        staminaUI = GetComponent<StaminaUI>();
        inputActions = new MovementSystem();
        
        currentStamina = maxStamina;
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
        HandleStamina();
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
        
        bool sprintInput = inputActions.Movement.Sprint.IsPressed();
        bool isMoving = moveInput.sqrMagnitude > 0f;

       
        isSprinting = sprintInput && isMoving && !isExhausted && (currentStamina > 0f);
    }

    private void HandleStamina()
    {
        bool sprintInput = inputActions.Movement.Sprint.IsPressed();
        bool isMoving = moveInput.sqrMagnitude > 0f;

      
        if (isSprinting && isMoving)
        {
            currentStamina -= staminaDrainRate * Time.deltaTime;
            currentStamina = Mathf.Max(0f, currentStamina);

            if (currentStamina <= 0f)
            {
                currentStamina = 0f;
                isExhausted = true;
            }
        }
       
        else if (isExhausted)
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(maxStamina, currentStamina);

            if (currentStamina >= minStaminaToSprint)
            {
                isExhausted = false;
            }
        }
        
        else
        {
            currentStamina += staminaRegenRate * Time.deltaTime;
            currentStamina = Mathf.Min(maxStamina, currentStamina);
        }

       
        if (staminaUI != null)
        {
            staminaUI.UpdateStaminaText(currentStamina);
        }
    }

    private void MovePlayer()
    {
        float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;

        moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
        controller.Move(moveDirection * currentSpeed * Time.deltaTime);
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