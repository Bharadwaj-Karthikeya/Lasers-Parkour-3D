using UnityEngine;
using UnityEngine.Rendering;

public class FirstPersonCamera : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Transform playerBody;
    [SerializeField] private Transform cameraPivot;

    [Header("Mouse Settings")]
    [SerializeField] private float mouseSensitivity = 180f;

    [Header("Vertical Look Limits")]
    [SerializeField] private float minLookAngle = -65f;
    [SerializeField] private float maxLookAngle = 75f;

    [Header("Over-The-Shoulder Third-Person")]
    [SerializeField] private bool thirdPersonMode = true;
    [SerializeField] private KeyCode toggleViewKey = KeyCode.V;
    [SerializeField] private Vector3 shoulderOffset = new Vector3(0.55f, 0.24f, -2.30f);
    [SerializeField] private float collisionRadius = 0.22f;
    [SerializeField] private float minPullInDistance = 0.45f;
    [SerializeField] private float positionSmoothSpeed = 18f;

    private float verticalRotation;
    private Renderer[] characterRenderers;
    private RaycastHit[] hitBuffer = new RaycastHit[16];
    private Vector3 firstPersonLocalPos = new Vector3(0f, 0.16f, 0.18f);

    public bool IsThirdPerson => thirdPersonMode;

    private void Start()
    {
        if (cameraPivot == null)
            cameraPivot = transform.parent;

        if (playerBody == null && cameraPivot != null)
            playerBody = cameraPivot.parent;

        if (playerBody != null)
        {
            Transform modelRoot = playerBody.Find("DreyarModel");
            if (modelRoot != null)
                characterRenderers = modelRoot.GetComponentsInChildren<Renderer>(true);
        }

        ApplyCharacterVisibility();
        SnapCameraTransform();
        LockCursor();
    }

    private void Update()
    {
        bool gameplayActive = GameManager.Instance == null || GameManager.Instance.IsGameplayActive;

        if (!gameplayActive)
        {
            UnlockCursor();
            return;
        }

        if (Input.GetKeyDown(toggleViewKey))
        {
            thirdPersonMode = !thirdPersonMode;
            ApplyCharacterVisibility();
        }

        if (Cursor.lockState != CursorLockMode.Locked && Input.GetMouseButtonDown(0))
            LockCursor();

        if (Cursor.lockState == CursorLockMode.Locked)
            HandleMouseLook();
    }

    private void LateUpdate()
    {
        UpdateCameraPlacement();
    }

    private void HandleMouseLook()
    {
        if (playerBody == null)
            return;

        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity * Time.deltaTime;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity * Time.deltaTime;

        playerBody.Rotate(Vector3.up * mouseX);

        verticalRotation -= mouseY;
        verticalRotation = Mathf.Clamp(verticalRotation, minLookAngle, maxLookAngle);
    }

    private void UpdateCameraPlacement()
    {
        if (cameraPivot == null)
            return;

        Quaternion pitchRot = Quaternion.Euler(verticalRotation, 0f, 0f);
        if (!thirdPersonMode)
        {
            transform.localPosition = firstPersonLocalPos;
            transform.localRotation = pitchRot;
            return;
        }

        Vector3 pivotWorldPos = cameraPivot.position;
        Vector3 worldOffset = cameraPivot.rotation * (pitchRot * shoulderOffset);
        Vector3 desiredWorldPos = ResolveCameraCollision(pivotWorldPos, worldOffset);

        float t = 1f - Mathf.Exp(-positionSmoothSpeed * Time.unscaledDeltaTime);
        transform.position = Vector3.Lerp(transform.position, desiredWorldPos, t);
        transform.rotation = cameraPivot.rotation * pitchRot;
    }

    private void SnapCameraTransform()
    {
        if (cameraPivot == null)
            return;

        Quaternion pitchRot = Quaternion.Euler(verticalRotation, 0f, 0f);
        if (!thirdPersonMode)
        {
            transform.localPosition = firstPersonLocalPos;
            transform.localRotation = pitchRot;
            return;
        }

        Vector3 worldOffset = cameraPivot.rotation * (pitchRot * shoulderOffset);
        transform.position = ResolveCameraCollision(cameraPivot.position, worldOffset);
        transform.rotation = cameraPivot.rotation * pitchRot;
    }

    private Vector3 ResolveCameraCollision(Vector3 pivotPos, Vector3 offset)
    {
        float targetDist = offset.magnitude;
        if (targetDist <= 0.001f)
            return pivotPos;

        Vector3 dir = offset / targetDist;
        int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
        int mask = ignoreRaycast >= 0 ? ~(1 << ignoreRaycast) : ~0;

        int hitCount = Physics.SphereCastNonAlloc(
            pivotPos,
            collisionRadius,
            dir,
            hitBuffer,
            targetDist,
            mask,
            QueryTriggerInteraction.Ignore
        );

        float closestDist = targetDist;
        for (int i = 0; i < hitCount; i++)
        {
            Collider col = hitBuffer[i].collider;
            if (col == null)
                continue;
            if (playerBody != null && col.transform.IsChildOf(playerBody))
                continue;

            if (hitBuffer[i].distance < closestDist)
                closestDist = hitBuffer[i].distance;
        }

        float safeDist = Mathf.Max(minPullInDistance, closestDist - 0.08f);
        return pivotPos + dir * Mathf.Min(safeDist, targetDist);
    }

    private void ApplyCharacterVisibility()
    {
        if (characterRenderers == null)
            return;

        ShadowCastingMode mode = thirdPersonMode ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly;
        for (int i = 0; i < characterRenderers.Length; i++)
        {
            if (characterRenderers[i] != null)
                characterRenderers[i].shadowCastingMode = mode;
        }
    }

    public static void LockCursor()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public static void UnlockCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
