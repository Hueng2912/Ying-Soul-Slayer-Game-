using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
[RequireComponent(typeof(Animator))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    public float walkSpeed = 3.5f;
    public float sprintSpeed = 6.5f;
    public float acceleration = 20f;
    public float deceleration = 25f;
    public float rotationSpeed = 18f;

    [Header("Jump")]
    public float jumpHeight = 1.8f;
    public float gravity = -25f;
    public float jumpBufferTime = 0.15f;
    public float coyoteTime = 0.12f;

    [Header("Camera")]
    public Transform cameraTransform;
    public PlayerCamera playerCamera;

    [Header("Fall Recovery")]
    [Tooltip("Optional safe location. If empty, the player's starting position is used.")]
    public Transform respawnPoint;
    public float fallThreshold = -10f;

    [Header("Level 5 Dash")]
    public float dashSpeed = 14f;
    public float dashDuration = 0.2f;
    public float dashCooldown = 1.25f;

    private CharacterController controller;
    private Animator animator;
    private PlayerProgression playerProgression;

    private Vector3 horizontalVelocity;
    private Vector3 knockbackVelocity;
    private float verticalVelocity;
    private float jumpBufferCounter;
    private float coyoteCounter;
    private Vector3 dashDirection;
    private float dashTimeRemaining;
    private float dashCooldownTimer;
    public bool IsGrounded => controller != null && controller.isGrounded;
    public bool IsDescending => verticalVelocity < 0f;

    private Vector3 startingPosition;
    private Quaternion startingRotation;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        animator = GetComponent<Animator>();
        playerProgression = GetComponent<PlayerProgression>();

        startingPosition = transform.position;
        startingRotation = transform.rotation;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (playerCamera == null && cameraTransform != null)
            playerCamera = cameraTransform.GetComponent<PlayerCamera>();
    }

    void Update()
    {
        if (transform.position.y < fallThreshold)
        {
            Respawn();
            return;
        }

        if (cameraTransform == null)
            return;

        dashCooldownTimer = Mathf.Max(0f, dashCooldownTimer - Time.deltaTime);

        ReadInput();
        TryStartDash();

        // Read this before moving the controller this frame.
        bool groundedAtFrameStart = controller.isGrounded;

        MovePlayer();
        ApplyGravityAndJump(groundedAtFrameStart);
        UpdateAnimation();
    }

    void Respawn()
    {
        Vector3 destination = respawnPoint != null
            ? respawnPoint.position
            : startingPosition;

        Quaternion rotation = respawnPoint != null
            ? respawnPoint.rotation
            : startingRotation;

        controller.enabled = false;
        transform.SetPositionAndRotation(destination, rotation);
        controller.enabled = true;

        horizontalVelocity = Vector3.zero;
        knockbackVelocity = Vector3.zero;
        verticalVelocity = -2f;
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        dashTimeRemaining = 0f;
        dashCooldownTimer = 0f;
    }

    void ReadInput()
    {
        if (Keyboard.current != null &&
            Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            jumpBufferCounter = jumpBufferTime;
        }
    }

    void MovePlayer()
    {
        if (dashTimeRemaining > 0f)
        {
            controller.Move(
                (dashDirection * dashSpeed + knockbackVelocity) * Time.deltaTime
            );
            dashTimeRemaining -= Time.deltaTime;
            knockbackVelocity = Vector3.MoveTowards(
                knockbackVelocity,
                Vector3.zero,
                14f * Time.deltaTime
            );
            UpdateFacing();
            return;
        }

        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y += 1f;
            if (Keyboard.current.sKey.isPressed) input.y -= 1f;
            if (Keyboard.current.dKey.isPressed) input.x += 1f;
            if (Keyboard.current.aKey.isPressed) input.x -= 1f;
        }

        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = cameraTransform.right;
        right.y = 0f;
        right.Normalize();

        Vector3 moveDirection = forward * input.y + right * input.x;

        bool leftShiftSprints = playerProgression == null ||
                                playerProgression.CurrentLevel < 5;
        bool sprinting = Keyboard.current != null &&
                         (Keyboard.current.rightShiftKey.isPressed ||
                          (leftShiftSprints && Keyboard.current.leftShiftKey.isPressed));

        float targetSpeed = sprinting ? sprintSpeed : walkSpeed;
        Vector3 targetVelocity = moveDirection * targetSpeed;

        float rate = input.sqrMagnitude > 0.01f
            ? acceleration
            : deceleration;

        horizontalVelocity = Vector3.MoveTowards(
            horizontalVelocity,
            targetVelocity,
            rate * Time.deltaTime
        );

        controller.Move((horizontalVelocity + knockbackVelocity) * Time.deltaTime);
        knockbackVelocity = Vector3.MoveTowards(
            knockbackVelocity,
            Vector3.zero,
            14f * Time.deltaTime
        );

        UpdateFacing();
    }

    void TryStartDash()
    {
        if (playerProgression == null || playerProgression.CurrentLevel < 5 ||
            Keyboard.current == null ||
            !Keyboard.current.leftShiftKey.wasPressedThisFrame ||
            dashCooldownTimer > 0f)
        {
            return;
        }

        Vector2 input = Vector2.zero;
        if (Keyboard.current.wKey.isPressed) input.y += 1f;
        if (Keyboard.current.sKey.isPressed) input.y -= 1f;
        if (Keyboard.current.dKey.isPressed) input.x += 1f;
        if (Keyboard.current.aKey.isPressed) input.x -= 1f;
        input = Vector2.ClampMagnitude(input, 1f);

        Vector3 forward = cameraTransform.forward;
        forward.y = 0f;
        forward.Normalize();

        Vector3 right = cameraTransform.right;
        right.y = 0f;
        right.Normalize();

        dashDirection = forward * input.y + right * input.x;
        if (dashDirection.sqrMagnitude < 0.001f)
            dashDirection = forward;

        dashDirection.Normalize();
        dashTimeRemaining = dashDuration;
        dashCooldownTimer = dashCooldown;
        horizontalVelocity = Vector3.zero;
    }

    void UpdateFacing()
    {
        if (playerCamera == null)
            return;

        Quaternion targetRotation = Quaternion.Euler(
            0f,
            playerCamera.GetYaw(),
            0f
        );

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            rotationSpeed * 100f * Time.deltaTime
        );
    }

    void ApplyGravityAndJump(bool grounded)
    {
        jumpBufferCounter -= Time.deltaTime;

        if (grounded)
            coyoteCounter = coyoteTime;
        else
            coyoteCounter -= Time.deltaTime;

        if (grounded && verticalVelocity < 0f)
            verticalVelocity = -2f;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            verticalVelocity = Mathf.Sqrt(
                jumpHeight * -2f * gravity
            );

            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }

        verticalVelocity += gravity * Time.deltaTime;

        controller.Move(
            Vector3.up * verticalVelocity * Time.deltaTime
        );
    }

    public void LaunchUltimateJump(float height)
    {
        jumpBufferCounter = 0f;
        coyoteCounter = 0f;
        verticalVelocity = Mathf.Sqrt(Mathf.Max(0.1f, height) * -2f * gravity);
    }

    public void BeginUltimateDive(float downwardSpeed)
    {
        verticalVelocity = -Mathf.Abs(downwardSpeed);
    }

    void UpdateAnimation()
    {
        if (animator == null)
            return;

        float speedRatio = horizontalVelocity.magnitude / sprintSpeed;

        animator.SetFloat("Speed", speedRatio, 0.08f, Time.deltaTime);
        animator.SetBool("Jump", !controller.isGrounded);
    }

    public void ApplyKnockback(Vector3 sourcePosition, float force)
    {
        Vector3 direction = transform.position - sourcePosition;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.001f)
            direction = -transform.forward;

        knockbackVelocity = direction.normalized * force;
    }
}
