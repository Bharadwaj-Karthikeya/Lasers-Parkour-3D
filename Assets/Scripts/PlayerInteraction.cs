using UnityEngine;

public class PlayerInteraction : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;

    [Header("Interaction Settings")]
    [SerializeField] private float interactionDistance = 3.6f;
    [SerializeField] private LayerMask interactionLayers = ~0;

    private IInteractable currentInteractable;

    public bool HasInteractable => currentInteractable != null;

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
        {
            currentInteractable = null;
            return;
        }

        DetectInteractable();

        if (Input.GetKeyDown(KeyCode.E) && currentInteractable != null)
        {
            currentInteractable.Interact();
            currentInteractable = null;
        }
    }

    private void DetectInteractable()
    {
        currentInteractable = null;

        if (playerCamera == null)
            return;

        int ignoreRaycast = LayerMask.NameToLayer("Ignore Raycast");
        int mask = interactionLayers;
        if (ignoreRaycast >= 0)
            mask &= ~(1 << ignoreRaycast);

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        float camToPlayer = Mathf.Max(
            0f,
            Vector3.Dot(transform.position + Vector3.up * 1.5f - playerCamera.transform.position, playerCamera.transform.forward)
        );
        float totalRange = interactionDistance + camToPlayer;
        float minHitDistance = Mathf.Max(0f, camToPlayer - 0.35f);

        RaycastHit[] hits = Physics.RaycastAll(ray, totalRange, mask, QueryTriggerInteraction.Ignore);
        float bestDist = float.MaxValue;
        RaycastHit bestHit = default;
        bool found = false;

        for (int i = 0; i < hits.Length; i++)
        {
            RaycastHit h = hits[i];
            if (h.collider == null || h.collider.transform.IsChildOf(transform))
                continue;
            if (h.distance < minHitDistance)
                continue;

            if (h.distance < bestDist)
            {
                bestDist = h.distance;
                bestHit = h;
                found = true;
            }
        }

        if (found)
        {
            currentInteractable = bestHit.collider.GetComponent<IInteractable>();
            if (currentInteractable == null)
                currentInteractable = bestHit.collider.GetComponentInParent<IInteractable>();
        }
    }

    public string GetCurrentPrompt()
    {
        return currentInteractable != null ? currentInteractable.InteractionPrompt : string.Empty;
    }
}
