using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bridges PlayerMovement state to the Animator on the character model (Dreyar),
/// ready for any Humanoid animation pack dropped into DreyarAnimator.controller.
/// </summary>
[DefaultExecutionOrder(50)]
public class PlayerAnimationController : MonoBehaviour
{
    [SerializeField] private Animator characterAnimator;
    [SerializeField] private PlayerMovement playerMovement;
    [SerializeField] private float dampTime = 0.03f;

    private static readonly int SpeedHash = Animator.StringToHash("Speed");
    private static readonly int SpeedNormHash = Animator.StringToHash("SpeedNormalized");
    private static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    private static readonly int IsSprintingHash = Animator.StringToHash("IsSprinting");
    private static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    private static readonly int JumpHash = Animator.StringToHash("Jump");
    private static readonly int DieHash = Animator.StringToHash("Die");

    private readonly HashSet<int> availableParams = new HashSet<int>();

    private void Awake()
    {
        if (playerMovement == null)
            playerMovement = GetComponent<PlayerMovement>();

        if (characterAnimator == null)
            characterAnimator = GetComponentInChildren<Animator>();

        if (characterAnimator != null)
        {
            characterAnimator.applyRootMotion = false;
            CacheAnimatorParameters();
        }
    }

    private void OnEnable()
    {
        if (playerMovement != null)
            playerMovement.OnJumped += HandleJump;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged += HandleGameStateChanged;
    }

    private void Start()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnStateChanged += HandleGameStateChanged;
        }
    }

    private void OnDisable()
    {
        if (playerMovement != null)
            playerMovement.OnJumped -= HandleJump;
        if (GameManager.Instance != null)
            GameManager.Instance.OnStateChanged -= HandleGameStateChanged;
    }

    private void CacheAnimatorParameters()
    {
        availableParams.Clear();
        if (characterAnimator == null || characterAnimator.runtimeAnimatorController == null)
            return;

        foreach (AnimatorControllerParameter param in characterAnimator.parameters)
            availableParams.Add(param.nameHash);
    }

    private void Update()
    {
        if (characterAnimator == null || playerMovement == null || characterAnimator.runtimeAnimatorController == null)
            return;

        if (availableParams.Count == 0)
            CacheAnimatorParameters();

        float speed = playerMovement.CurrentHorizontalSpeed;
        float normSpeed = playerMovement.SprintSpeed > 0.01f
            ? Mathf.Clamp01(speed / playerMovement.SprintSpeed)
            : 0f;

        // Snap directly to zero on key release so walk/run stops synchronously with movement
        if (speed < 0.05f)
        {
            if (availableParams.Contains(SpeedHash))
                characterAnimator.SetFloat(SpeedHash, 0f);
            if (availableParams.Contains(SpeedNormHash))
                characterAnimator.SetFloat(SpeedNormHash, 0f);
        }
        else
        {
            if (availableParams.Contains(SpeedHash))
                characterAnimator.SetFloat(SpeedHash, speed, dampTime, Time.deltaTime);
            if (availableParams.Contains(SpeedNormHash))
                characterAnimator.SetFloat(SpeedNormHash, normSpeed, dampTime, Time.deltaTime);
        }

        if (availableParams.Contains(IsGroundedHash))
            characterAnimator.SetBool(IsGroundedHash, playerMovement.IsGrounded);

        if (availableParams.Contains(IsSprintingHash))
            characterAnimator.SetBool(IsSprintingHash, playerMovement.IsSprinting);

        if (availableParams.Contains(VerticalVelocityHash))
            characterAnimator.SetFloat(VerticalVelocityHash, playerMovement.VerticalVelocity);
    }

    private void HandleJump()
    {
        if (characterAnimator != null &&
            characterAnimator.runtimeAnimatorController != null &&
            availableParams.Contains(JumpHash))
        {
            characterAnimator.SetTrigger(JumpHash);
        }
    }

    private void HandleGameStateChanged(LevelState state)
    {
        if (state == LevelState.Failed &&
            characterAnimator != null &&
            characterAnimator.runtimeAnimatorController != null &&
            availableParams.Contains(DieHash))
        {
            characterAnimator.SetTrigger(DieHash);
        }
    }
}
