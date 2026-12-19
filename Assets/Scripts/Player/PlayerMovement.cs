using UnityEngine;
using System;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed = 6f;
    [SerializeField] private float sprintSpeed = 10f;
    [SerializeField] private float crouchSpeed = 3f;
    [SerializeField] private float jumpHeight = 1.5f;
    [SerializeField] private float gravity = -19.62f;

    [Header("Stamina Settings")]
    [SerializeField] private float maxStamina = 100f;
    [SerializeField] private float currentStamina;
    [SerializeField] private float staminaDrainRate = 25f;
    [SerializeField] private float staminaRegenRate = 20f;
    [SerializeField] private float minStaminaToSprint = 20f;

    [Header("Hook Settings")]
    [SerializeField] private float climbSpeed = 14f;
    [SerializeField] private float descendSpeed = 10f;
    [SerializeField] private float swingSteerForce = 18f;
    [SerializeField] private float maxSwingSpeed = 22f;
    [SerializeField] private float swingDrag = 0.06f;
    [SerializeField] private float pullStopDistance = 2f;
    [SerializeField] private float ledgeHopBoost = 8f;
    [SerializeField] private float releaseJumpBoost = 6f;

    [Header("Slide Settings")]
    [SerializeField] private float slideSpeed = 15f;
    [SerializeField] private float slideEndSpeed = 4f;
    [SerializeField] private float slideDuration = 0.7f;
    [SerializeField] private float slideCooldown = 0.8f;
    
    private bool isExhausted = false;

    private CharacterController controller;
    private MovementSystem inputActions;
    private StaminaUI staminaUI;

    private Vector2 moveInput;
    private Vector3 moveDirection;
    private Vector3 velocity;
    private bool isGrounded;
    private bool isSprinting;
    private bool isCrouching;
    private bool isHooked;
    private Vector3 hookPoint;
    private float ropeLength;
    private float maxRopeLength;
    private float targetRopeLength;

    public event Action OnHookEnd;

    private bool isSliding;
    private float slideTimer;
    private float nextSlideTime;
    private Vector3 slideDirection;

    public bool IsSliding => isSliding;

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
        inputActions.Movement.Crouch.performed += OnCrouchPressed;
    }

    private void OnDisable()
    {
        inputActions.Movement.Jump.performed -= OnJump;
        inputActions.Movement.Crouch.performed -= OnCrouchPressed;
        inputActions.Movement.Disable();
    }

    private void Update()
    {
        if (isHooked)
        {
            HandleHookMovement();
            return;
        }

        if (isSliding)
        {
            CheckGround();
            HandleSlideMovement();
            ApplyGravity();
            return;
        }

        CheckGround();
        ReadInput();
        HandleStamina();
        MovePlayer();
        ApplyGravity();
    }

    private void CheckGround()
    {
        isGrounded = controller.isGrounded;

        if (isGrounded && velocity.y <= 0f)
        {
            velocity.y = -2f;
            velocity.x = 0f;
            velocity.z = 0f;
        }
    }

    private void ReadInput()
    {
        moveInput = inputActions.Movement.Moving.ReadValue<Vector2>();

        isCrouching = inputActions.Movement.Crouch.IsPressed();
        bool sprintInput = inputActions.Movement.Sprint.IsPressed();
        bool isMoving = moveInput.sqrMagnitude > 0f;

        isSprinting = sprintInput && isMoving && !isCrouching && !isExhausted && (currentStamina > 0f);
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
        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : moveSpeed);

        moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
        controller.Move(moveDirection * currentSpeed * Time.deltaTime);
    }
    private void OnJump(InputAction.CallbackContext context)
    {
        if (isHooked)
        {
            velocity.y = Mathf.Max(velocity.y, 0f) + releaseJumpBoost;
            StopHook();
            return;
        }

        if (isSliding && isGrounded)
        {
            StopSlide();
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            return;
        }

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

    public void StartHook(Vector3 point, float maxDistance)
    {
        isSliding = false;
        isHooked = true;
        hookPoint = point;
        float dist = Vector3.Distance(transform.position, hookPoint);
        ropeLength = dist;
        targetRopeLength = dist;
        maxRopeLength = maxDistance;

        Vector2 currentHorizVel = new Vector2(velocity.x, velocity.z);
        if (currentHorizVel.sqrMagnitude < 0.1f)
        {
            float currentSpeed = isSprinting ? sprintSpeed : moveSpeed;
            Vector3 horizontalVel = (transform.right * moveInput.x + transform.forward * moveInput.y) * currentSpeed;
            velocity.x = horizontalVel.x;
            velocity.z = horizontalVel.z;
        }

        if (isGrounded && hookPoint.y > transform.position.y + 1.5f)
        {
            targetRopeLength = Mathf.Max(pullStopDistance + 1f, dist * 0.78f);
            velocity.y = 7.5f;

            Vector3 flatToAnchor = new Vector3(hookPoint.x - transform.position.x, 0f, hookPoint.z - transform.position.z);
            if (flatToAnchor.sqrMagnitude > 0.01f && new Vector2(velocity.x, velocity.z).magnitude < sprintSpeed)
            {
                Vector3 boost = flatToAnchor.normalized * sprintSpeed;
                velocity.x = boost.x;
                velocity.z = boost.z;
            }
        }
        else if (!isGrounded)
        {
            if (velocity.y < 0f)
                velocity.y = 0f;

            if (hookPoint.y > transform.position.y + 1f)
                targetRopeLength = Mathf.Max(pullStopDistance + 1f, dist * 0.88f);
        }
    }

    public void StopHook()
    {
        if (!isHooked) return;

        isHooked = false;
        OnHookEnd?.Invoke();
    }

    private void HandleHookMovement()
    {
        moveInput = inputActions.Movement.Moving.ReadValue<Vector2>();

        Vector3 toAnchor = hookPoint - transform.position;
        float currentDist = toAnchor.magnitude;

        if (moveInput.y > 0.1f)
        {
            if (currentDist <= pullStopDistance)
            {
                Vector3 flatDir = new Vector3(toAnchor.x, 0f, toAnchor.z);
                if (flatDir.sqrMagnitude > 0.001f)
                {
                    flatDir.Normalize();
                    velocity.x = flatDir.x * moveSpeed;
                    velocity.z = flatDir.z * moveSpeed;
                }

                velocity.y = ledgeHopBoost;
                StopHook();
                return;
            }

            Vector3 dir = toAnchor / currentDist;
            velocity = dir * climbSpeed;

            if (Mathf.Abs(moveInput.x) > 0.01f && transform.position.y < hookPoint.y - 1f)
            {
                velocity += transform.right * (moveInput.x * swingSteerForce * 0.4f);
            }

            controller.Move(velocity * Time.deltaTime);
            ropeLength = Vector3.Distance(transform.position, hookPoint);
            targetRopeLength = ropeLength;
            return;
        }

        if (moveInput.y < -0.1f)
        {
            ropeLength = Mathf.Min(maxRopeLength, ropeLength + descendSpeed * Time.deltaTime);
            targetRopeLength = ropeLength;
        }
        else if (ropeLength > targetRopeLength)
        {
            ropeLength = Mathf.MoveTowards(ropeLength, targetRopeLength, climbSpeed * Time.deltaTime);
        }

        if (Mathf.Abs(moveInput.x) > 0.01f && transform.position.y < hookPoint.y - 1f)
        {
            velocity += transform.right * moveInput.x * swingSteerForce * Time.deltaTime;
        }

        velocity.y += gravity * Time.deltaTime;
        velocity *= 1f - (swingDrag * Time.deltaTime);

        if (velocity.magnitude > maxSwingSpeed)
        {
            velocity = velocity.normalized * maxSwingSpeed;
        }

        Vector3 nextPos = transform.position + velocity * Time.deltaTime;
        Vector3 fromAnchor = nextPos - hookPoint;
        float nextDist = fromAnchor.magnitude;

        CollisionFlags flags;

        if (nextDist > ropeLength && nextDist > 0.001f)
        {
            Vector3 ropeDir = fromAnchor / nextDist;

            float outwardSpeed = Vector3.Dot(velocity, ropeDir);
            if (outwardSpeed > 0f)
            {
                velocity -= ropeDir * outwardSpeed;
            }

            Vector3 clampedPos = hookPoint + ropeDir * ropeLength;
            flags = controller.Move(clampedPos - transform.position);
        }
        else
        {
            flags = controller.Move(velocity * Time.deltaTime);
        }

        if ((flags & CollisionFlags.Below) != 0)
        {
            if (velocity.y < 0f)
                velocity.y = 0f;

            velocity.x = Mathf.Lerp(velocity.x, 0f, 4f * Time.deltaTime);
            velocity.z = Mathf.Lerp(velocity.z, 0f, 4f * Time.deltaTime);
        }
        else if ((flags & CollisionFlags.Sides) != 0)
        {
            velocity *= 0.7f;
        }
    }

    private void OnCrouchPressed(InputAction.CallbackContext context)
    {
        if (!isSprinting || !isGrounded || isHooked || isSliding) return;
        if (Time.time < nextSlideTime) return;

        StartSlide();
    }

    private void StartSlide()
    {
        isSliding = true;
        slideTimer = slideDuration;
        slideDirection = moveDirection.sqrMagnitude > 0.01f ? moveDirection.normalized : transform.forward;
    }

    private void HandleSlideMovement()
    {
        slideTimer -= Time.deltaTime;

        if (slideTimer <= 0f)
        {
            StopSlide();
            return;
        }

        float progress = slideDuration > 0f ? 1f - (slideTimer / slideDuration) : 1f;
        float currentSlideSpeed = Mathf.Lerp(slideSpeed, slideEndSpeed, progress);
        controller.Move(slideDirection * currentSlideSpeed * Time.deltaTime);
    }

    private void StopSlide()
    {
        if (!isSliding) return;

        isSliding = false;
        nextSlideTime = Time.time + slideCooldown;
    }
}