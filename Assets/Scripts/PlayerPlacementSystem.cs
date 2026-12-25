using System.Collections.Generic;
using UnityEngine;

public class PlayerPlacementSystem : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private PlayerInventory inventory;

    [Header("Placement")]
    [SerializeField] private LayerMask placementSurfaceMask;
    [SerializeField] private float placementDistance = 6f;
    [SerializeField] private float surfaceOffset = 0.02f;
    [SerializeField] private float minWalkableNormalY = 0.75f;
    [SerializeField] private Material previewMaterial;

    [Header("Rotation")]
    [SerializeField] private float rotationStep = 5f;
    [SerializeField] private float maxPitchTilt = 45f;

    public bool IsReadyToPlace => hasValidSurface && previewObject != null && previewObject.activeSelf;

    private readonly Dictionary<OpticalComponentType, GameObject> prefabCache = new Dictionary<OpticalComponentType, GameObject>();

    private GameObject previewObject;
    private OpticalComponentType previewType;
    private Quaternion baseRotation;
    private Quaternion prefabRotation;

    private float rotationPitch;
    private float rotationYaw;
    private bool hasValidSurface;
    private readonly RaycastHit[] placementHits = new RaycastHit[16];

    private void Awake()
    {
        if (playerCamera == null)
            playerCamera = GetComponentInChildren<Camera>();

        if (inventory == null)
            inventory = GetComponent<PlayerInventory>();

        if (placementSurfaceMask.value == 0)
        {
            int surfaceLayer = LayerMask.NameToLayer("Placement Surface");
            if (surfaceLayer >= 0)
                placementSurfaceMask = 1 << surfaceLayer;
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
        {
            if (previewObject != null)
                previewObject.SetActive(false);
            hasValidSurface = false;
            return;
        }

        HandlePlacement();
    }

    private void HandlePlacement()
    {
        if (inventory == null || playerCamera == null || !inventory.HasSelectedItem)
        {
            DestroyPreview();
            return;
        }

        OpticalComponentType selectedItem = inventory.SelectedItem;

        if (inventory.GetItemCount(selectedItem) <= 0)
        {
            DestroyPreview();
            return;
        }

        if (previewObject == null || previewType != selectedItem)
            CreatePreview(selectedItem);

        if (previewObject == null)
            return;

        UpdatePreviewPosition();

        if (!hasValidSurface)
            return;

        HandleRotation();

        bool placePressed = Input.GetKeyDown(KeyCode.F) ||
                            (Cursor.lockState == CursorLockMode.Locked && Input.GetMouseButtonDown(0));

        if (placePressed)
            PlaceComponent();
    }

    private GameObject ResolvePrefab(OpticalComponentType type)
    {
        if (prefabCache.TryGetValue(type, out GameObject cached) && cached != null)
            return cached;

        GameObject loaded = Resources.Load<GameObject>(type.GetPrefabResourceName());
        if (loaded != null)
            prefabCache[type] = loaded;

        return loaded;
    }

    private void CreatePreview(OpticalComponentType type)
    {
        DestroyPreview();

        GameObject prefab = ResolvePrefab(type);
        if (prefab == null)
            return;

        previewObject = Instantiate(prefab);
        previewObject.name = type.GetDisplayName() + " (Preview)";
        previewType = type;
        prefabRotation = previewObject.transform.rotation;

        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        if (ignoreRaycastLayer >= 0)
            SetLayerRecursively(previewObject, ignoreRaycastLayer);

        foreach (MonoBehaviour script in previewObject.GetComponentsInChildren<MonoBehaviour>())
            script.enabled = false;

        foreach (Collider col in previewObject.GetComponentsInChildren<Collider>())
            col.enabled = false;

        Rigidbody rb = previewObject.GetComponent<Rigidbody>();
        if (rb != null)
            rb.isKinematic = true;

        Material mat = GetOrCreatePreviewMaterial();
        if (mat != null)
        {
            foreach (Renderer rend in previewObject.GetComponentsInChildren<Renderer>())
                rend.material = mat;
        }

        rotationPitch = 0f;
        rotationYaw = 0f;
    }

    private Material GetOrCreatePreviewMaterial()
    {
        if (previewMaterial != null)
            return previewMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");

        if (shader == null)
            return null;

        previewMaterial = new Material(shader);
        previewMaterial.SetFloat("_Surface", 1f);
        previewMaterial.SetFloat("_Blend", 0f);
        previewMaterial.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        previewMaterial.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        previewMaterial.SetInt("_ZWrite", 0);
        previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        previewMaterial.renderQueue = 3000;

        Color c = Palette.AccentCyan;
        c.a = 0.42f;
        previewMaterial.SetColor("_BaseColor", c);
        previewMaterial.EnableKeyword("_EMISSION");
        previewMaterial.SetColor("_EmissionColor", Palette.AccentCyan * 0.45f);
        return previewMaterial;
    }

    private void UpdatePreviewPosition()
    {
        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        float camToPlayer = Mathf.Max(
            0f,
            Vector3.Dot(transform.position + Vector3.up * 1.5f - playerCamera.transform.position, playerCamera.transform.forward)
        );
        float totalRange = placementDistance + camToPlayer;
        float minHitDistance = Mathf.Max(0f, camToPlayer - 0.5f);

        // Raycast against all solid non-trigger layers so walls and WorldBoundary block cursor placement
        int ignoreLayer = LayerMask.NameToLayer("Ignore Raycast");
        int rayMask = ignoreLayer >= 0 ? ~(1 << ignoreLayer) : Physics.DefaultRaycastLayers;

        int hitCount = Physics.RaycastNonAlloc(ray, placementHits, totalRange, rayMask, QueryTriggerInteraction.Ignore);
        RaycastHit closestHit = default;
        float closestDist = float.MaxValue;
        bool foundHit = false;

        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit candidate = placementHits[i];
            if (candidate.collider == null || candidate.collider.transform.IsChildOf(transform))
                continue;
            if (candidate.distance < minHitDistance)
                continue;

            if (candidate.distance < closestDist)
            {
                closestDist = candidate.distance;
                closestHit = candidate;
                foundHit = true;
            }
        }

        if (foundHit)
        {
            bool isOnSurfaceLayer = ((1 << closestHit.collider.gameObject.layer) & placementSurfaceMask.value) != 0;
            PlacementSurface surface = isOnSurfaceLayer
                ? closestHit.collider.GetComponentInParent<PlacementSurface>()
                : null;
            if (surface == null || closestHit.normal.y < minWalkableNormalY)
            {
                hasValidSurface = false;
                previewObject.SetActive(false);
                return;
            }

            RaycastHit hit = closestHit;
            hasValidSurface = true;
            previewObject.SetActive(true);

            Vector3 prefabUp = prefabRotation * Vector3.up;
            baseRotation = Quaternion.FromToRotation(prefabUp, hit.normal) * prefabRotation;

            // Orient toward player yaw initially, then add user rotation adjustments.
            float playerYaw = transform.eulerAngles.y;
            previewObject.transform.rotation =
                baseRotation * Quaternion.Euler(rotationPitch, playerYaw + rotationYaw, 0f);

            previewObject.transform.position = hit.point;

            Renderer[] renderers = previewObject.GetComponentsInChildren<Renderer>();
            float requiredOffset = 0f;

            foreach (Renderer rend in renderers)
            {
                Bounds bounds = rend.bounds;
                float centerDistance = Vector3.Dot(bounds.center - hit.point, hit.normal);
                float projectedRadius = Vector3.Dot(
                    new Vector3(Mathf.Abs(hit.normal.x), Mathf.Abs(hit.normal.y), Mathf.Abs(hit.normal.z)),
                    bounds.extents
                );
                float lowestPoint = centerDistance - projectedRadius;
                requiredOffset = Mathf.Max(requiredOffset, -lowestPoint);
            }

            previewObject.transform.position = hit.point + hit.normal * (requiredOffset + surfaceOffset);
        }
        else
        {
            hasValidSurface = false;
            previewObject.SetActive(false);
        }
    }

    private void HandleRotation()
    {
        bool rotated = false;

        if (Input.GetKeyDown(KeyCode.Q))
        {
            rotationYaw -= rotationStep;
            rotated = true;
        }
        if (Input.GetKeyDown(KeyCode.R))
        {
            rotationYaw += rotationStep;
            rotated = true;
        }
        if (Input.GetKeyDown(KeyCode.Z))
        {
            rotationPitch = Mathf.Clamp(rotationPitch - rotationStep, -maxPitchTilt, maxPitchTilt);
            rotated = true;
        }
        if (Input.GetKeyDown(KeyCode.X))
        {
            rotationPitch = Mathf.Clamp(rotationPitch + rotationStep, -maxPitchTilt, maxPitchTilt);
            rotated = true;
        }

        if (rotated)
            GameAudioManager.Instance?.PlayRotate();

        float playerYaw = transform.eulerAngles.y;
        previewObject.transform.rotation =
            baseRotation * Quaternion.Euler(rotationPitch, playerYaw + rotationYaw, 0f);
    }

    private void PlaceComponent()
    {
        GameObject prefab = ResolvePrefab(previewType);
        if (prefab == null)
            return;

        if (!inventory.RemoveItem(previewType))
            return;

        Instantiate(prefab, previewObject.transform.position, previewObject.transform.rotation);
        GameAudioManager.Instance?.PlayPlace();
        DestroyPreview();
    }

    private void DestroyPreview()
    {
        if (previewObject != null)
        {
            Destroy(previewObject);
            previewObject = null;
        }

        hasValidSurface = false;
    }

    private static void SetLayerRecursively(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
            SetLayerRecursively(child.gameObject, layer);
    }
}
