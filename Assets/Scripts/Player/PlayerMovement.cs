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
    [SerializeField] private float climbAcceleration = 35f;
    [SerializeField] private float descendSpeed = 10f;
    [SerializeField] private float swingSteerForce = 18f;
    [SerializeField] private float maxSwingSpeed = 22f;
    [SerializeField] private float swingDrag = 0.06f;
    [SerializeField] private float pullStopDistance = 2f;
    [SerializeField] private float ledgeHopBoost = 8f;
    [SerializeField] private float releaseJumpBoost = 5f;
    [SerializeField] private float minHookTimeForJumpBoost = 0.35f;
    [SerializeField] private float groundHorizontalDrag = 10f;

    [Header("Slide Settings")]
    [SerializeField] private float slideSpeed = 15f;
    [SerializeField] private float slideEndSpeed = 4f;
    [SerializeField] private float slideDuration = 0.7f;
    [SerializeField] private float slideCooldown = 0.8f;

    [Header("Fall Damage Settings")]
    [SerializeField] private bool enableFallDamage = true;
    [SerializeField, Min(1f)] private float minFallDamageHeight = 6f;
    [SerializeField, Min(0f)] private float fallDamagePerMeter = 8f;
    [SerializeField, Min(1f)] private float maxFallDamage = 100f;
    
    private bool isExhausted = false;

    private CharacterController controller;
    private MovementSystem inputActions;
    private StaminaUI staminaUI;
    private PlayerHealth playerHealth;
    private bool wasGrounded = true;
    private float fallPeakY;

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
    public float CurrentStamina => currentStamina;
    public float MaxStamina => maxStamina;
    public bool IsExhausted => isExhausted;
    public bool AdminInfiniteStamina { get; set; }
    public bool HasInfiniteStamina => AdminInfiniteStamina || infiniteStaminaTimer > 0f;
    public float InfiniteStaminaRemaining => AdminInfiniteStamina ? 999f : infiniteStaminaTimer;

    private float infiniteStaminaTimer;

    public void ActivateInfiniteStamina(float duration)
    {
        if (duration <= 0f) return;
        infiniteStaminaTimer = Mathf.Max(infiniteStaminaTimer, duration);
        currentStamina = maxStamina;
        isExhausted = false;
    }

    private bool isSliding;
    private float slideTimer;
    private float nextSlideTime;
    private Vector3 slideDirection;
    private bool isHookClimbing;
    private bool inputLocked;

    public void SetInputLocked(bool locked)
    {
        inputLocked = locked;
        if (locked)
        {
            moveInput = Vector2.zero;
            isSprinting = false;
            if (isHooked) StopHook();
        }
    }
    private float hookElapsedTime;

    public bool IsSliding => isSliding;
    public bool IsGrounded => controller != null ? controller.isGrounded : isGrounded;
    public bool IsHooked => isHooked;
    public float CurrentSpeed => velocity.magnitude;

    public void ResetFallTracking()
    {
        wasGrounded = true;
        fallPeakY = transform.position.y;
    }

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        staminaUI = GetComponent<StaminaUI>();
        playerHealth = GetComponent<PlayerHealth>();
        inputActions = new MovementSystem();
        
        currentStamina = maxStamina;
        fallPeakY = transform.position.y;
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
            fallPeakY = transform.position.y;
            wasGrounded = false;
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

        if (!isGrounded)
        {
            if (wasGrounded)
                fallPeakY = transform.position.y;
            else if (transform.position.y > fallPeakY)
                fallPeakY = transform.position.y;
        }
        else if (!wasGrounded)
        {
            if (enableFallDamage && playerHealth != null)
            {
                float fallDistance = fallPeakY - transform.position.y;
                if (fallDistance > minFallDamageHeight)
                {
                    float damage = Mathf.Min(maxFallDamage, (fallDistance - minFallDamageHeight) * fallDamagePerMeter);
                    playerHealth.TakeDamage(Mathf.Round(damage));
                }
            }
            fallPeakY = transform.position.y;
        }

        wasGrounded = isGrounded;

        if (isGrounded && velocity.y <= 0f)
        {
            velocity.y = -2f;
            velocity.x = Mathf.Lerp(velocity.x, 0f, groundHorizontalDrag * Time.deltaTime);
            velocity.z = Mathf.Lerp(velocity.z, 0f, groundHorizontalDrag * Time.deltaTime);

            if (new Vector2(velocity.x, velocity.z).sqrMagnitude < 0.01f)
            {
                velocity.x = 0f;
                velocity.z = 0f;
            }
        }
    }

    private void ReadInput()
    {
        if (inputLocked)
        {
            moveInput = Vector2.zero;
            isSprinting = false;
            return;
        }

        moveInput = inputActions.Movement.Moving.ReadValue<Vector2>();

        isCrouching = inputActions.Movement.Crouch.IsPressed();
        bool sprintInput = inputActions.Movement.Sprint.IsPressed();
        bool isMoving = moveInput.sqrMagnitude > 0f;

        isSprinting = sprintInput && isMoving && !isCrouching && !isExhausted && (currentStamina > 0f);
    }

    private void HandleStamina()
    {
        if (AdminInfiniteStamina || infiniteStaminaTimer > 0f)
        {
            if (infiniteStaminaTimer > 0f)
                infiniteStaminaTimer = Mathf.Max(0f, infiniteStaminaTimer - Time.deltaTime);
            currentStamina = maxStamina;
            isExhausted = false;
            return;
        }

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

    public bool CanSpendStamina(float amount)
    {
        if (AdminInfiniteStamina || infiniteStaminaTimer > 0f) return true;
        return !isExhausted && currentStamina >= amount;
    }

    public bool TrySpendStamina(float amount)
    {
        if (AdminInfiniteStamina || infiniteStaminaTimer > 0f) return true;
        if (!CanSpendStamina(amount)) return false;

        currentStamina = Mathf.Max(0f, currentStamina - amount);

        if (currentStamina <= 0f)
        {
            isExhausted = true;
        }

        if (staminaUI != null)
        {
            staminaUI.UpdateStaminaText(currentStamina);
        }

        return true;
    }

    private void MovePlayer()
    {
        float currentSpeed = isCrouching ? crouchSpeed : (isSprinting ? sprintSpeed : moveSpeed);

        moveDirection = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
        controller.Move(moveDirection * currentSpeed * Time.deltaTime);
    }
    private void OnJump(InputAction.CallbackContext context)
    {
        if (inputLocked) return;

        if (isHooked)
        {
            if (hookElapsedTime >= minHookTimeForJumpBoost)
            {
                velocity.y = Mathf.Max(velocity.y, 0f) + releaseJumpBoost;
            }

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

    public void SetHookClimbInput(bool climbing)
    {
        isHookClimbing = climbing;
    }

    public void StartHook(Vector3 point, float maxDistance)
    {
        isSliding = false;
        isHooked = true;
        isHookClimbing = false;
        hookElapsedTime = 0f;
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
            targetRopeLength = Mathf.Max(pullStopDistance + 1f, dist * 0.82f);
            velocity.y = 5.5f;
        }
        else if (!isGrounded)
        {
            // Soften extreme fall speed without granting free upward lift
            if (velocity.y < -8f)
                velocity.y = -8f;
        }
    }

    public void StopHook()
    {
        if (!isHooked) return;

        isHooked = false;
        isHookClimbing = false;
        OnHookEnd?.Invoke();
    }

    private void HandleHookMovement()
    {
        hookElapsedTime += Time.deltaTime;
        moveInput = inputActions.Movement.Moving.ReadValue<Vector2>();
        bool isDescending = inputActions.Movement.Crouch.IsPressed();

        Vector3 toAnchor = hookPoint - transform.position;
        float currentDist = toAnchor.magnitude;

        // Left Mouse Hold -> Smooth accelerated climb toward anchor
        if (isHookClimbing)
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
            Vector3 desiredVelocity = dir * climbSpeed;
            velocity = Vector3.MoveTowards(velocity, desiredVelocity, climbAcceleration * Time.deltaTime);

            // Allow slight WASD air steering while climbing
            Vector3 steerDir = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
            if (steerDir.sqrMagnitude > 0.01f && transform.position.y < hookPoint.y - 1f)
            {
                velocity += steerDir.normalized * (swingSteerForce * 0.35f * Time.deltaTime);
            }

            controller.Move(velocity * Time.deltaTime);
            ropeLength = Vector3.Distance(transform.position, hookPoint);
            targetRopeLength = ropeLength;
            return;
        }

        // Left Ctrl Hold -> Descend (extend rope length)
        if (isDescending)
        {
            ropeLength = Mathf.Min(maxRopeLength, ropeLength + descendSpeed * Time.deltaTime);
            targetRopeLength = ropeLength;
        }
        else if (ropeLength > targetRopeLength)
        {
            ropeLength = Mathf.MoveTowards(ropeLength, targetRopeLength, climbSpeed * Time.deltaTime);
        }

        // WASD -> 4-directional swing steering
        Vector3 swingInput = (transform.right * moveInput.x) + (transform.forward * moveInput.y);
        if (swingInput.sqrMagnitude > 0.01f && transform.position.y < hookPoint.y - 0.5f)
        {
            velocity += swingInput.normalized * (swingSteerForce * Time.deltaTime);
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
        if (inputLocked) return;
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