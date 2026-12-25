using System;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4.0f;
    [SerializeField] private float sprintSpeed = 6.8f;
    [SerializeField] private float stepIntervalWalk = 0.46f;
    [SerializeField] private float stepIntervalSprint = 0.32f;

    [Header("Jump & Parkour Feel")]
    [SerializeField] private float jumpHeight = 1.75f;
    [SerializeField] private float gravity = -22f;
    [SerializeField] private float coyoteTime = 0.14f;
    [SerializeField] private float jumpBufferTime = 0.12f;

    public float CurrentHorizontalSpeed { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsSprinting { get; private set; }
    public float VerticalVelocity => velocity.y;
    public float WalkSpeed => walkSpeed;
    public float SprintSpeed => sprintSpeed;

    public event Action OnJumped;

    private CharacterController controller;
    private Vector3 velocity;
    private float coyoteTimer;
    private float jumpBufferTimer;
    private float stepTimer;
    private bool wasGrounded;

    private Vector3 desiredHorizontalMove;

    private void Awake()
    {
        controller = GetComponent<CharacterController>();
        IsGrounded = true;
        wasGrounded = true;
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
        {
            CurrentHorizontalSpeed = 0f;
            IsSprinting = false;
            return;
        }

        UpdateHorizontalInput();
        HandleJumpAndGravity();
        controller.Move((desiredHorizontalMove + Vector3.up * velocity.y) * Time.deltaTime);
        HandleFootsteps();
    }

    private void UpdateHorizontalInput()
    {
        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

        Vector3 moveDirection =
            transform.right * horizontal +
            transform.forward * vertical;

        moveDirection = Vector3.ClampMagnitude(moveDirection, 1f);

        bool hasMoveInput = moveDirection.sqrMagnitude > 0.01f;
        IsSprinting = hasMoveInput && Input.GetKey(KeyCode.LeftShift);
        float targetSpeed = IsSprinting ? sprintSpeed : walkSpeed;

        desiredHorizontalMove = moveDirection * targetSpeed;
        CurrentHorizontalSpeed = desiredHorizontalMove.magnitude;
    }

    private void HandleJumpAndGravity()
    {
        bool groundedNow = controller.isGrounded;

        if (groundedNow && !wasGrounded && velocity.y < -4f)
        {
            GameAudioManager.Instance?.PlayLand();
        }
        wasGrounded = groundedNow;
        IsGrounded = groundedNow;

        if (groundedNow)
        {
            coyoteTimer = coyoteTime;
            if (velocity.y < 0f)
                velocity.y = -2f;
        }
        else
        {
            coyoteTimer -= Time.deltaTime;
        }

        if (Input.GetKeyDown(KeyCode.Space))
            jumpBufferTimer = jumpBufferTime;
        else
            jumpBufferTimer -= Time.deltaTime;

        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            IsGrounded = false;
            OnJumped?.Invoke();
            GameAudioManager.Instance?.PlayJump();
        }

        velocity.y += gravity * Time.deltaTime;
    }

    private void HandleFootsteps()
    {
        if (!IsGrounded || CurrentHorizontalSpeed < 0.5f)
        {
            stepTimer = 0.1f;
            return;
        }

        stepTimer -= Time.deltaTime;
        if (stepTimer <= 0f)
        {
            GameAudioManager.Instance?.PlayFootstep();
            stepTimer = IsSprinting ? stepIntervalSprint : stepIntervalWalk;
        }
    }
}
