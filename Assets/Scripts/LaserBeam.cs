using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class LaserBeam : MonoBehaviour
{
    public float width = 0.06f;
    public LightFrequency frequency = LightFrequency.White;
    public bool isFocused = false;
    public int maxBounceDepth = 16;
    [HideInInspector] public int bounceDepth = 0;

    public Vector3 StartPosition;
    public Vector3 EndPosition;
    public Vector3 HitNormal;
    public Vector3 Direction => (EndPosition - StartPosition).sqrMagnitude > 0.000001f
        ? (EndPosition - StartPosition).normalized
        : transform.forward;

    public LaserBeam Prefab;

    private const float LongestBeamDistance = 100f;
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");
    private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

    private OpticalElement _opticalElementThatTheBeamHit;
    private LineRenderer _lineRenderer;
    private MaterialPropertyBlock _mpb;

    public OpticalElement OpticalElementThatTheBeamHit
    {
        get => _opticalElementThatTheBeamHit;
        set
        {
            if (_opticalElementThatTheBeamHit == value)
                return;

            if (_opticalElementThatTheBeamHit != null)
                _opticalElementThatTheBeamHit.UnregisterLaserBeam(this);

            _opticalElementThatTheBeamHit = value;

            if (_opticalElementThatTheBeamHit != null)
                _opticalElementThatTheBeamHit.RegisterLaserBeam(this);
        }
    }

    private void Awake()
    {
        EnsureLineRenderer();
    }

    private void EnsureLineRenderer()
    {
        if (_lineRenderer == null)
            _lineRenderer = GetComponent<LineRenderer>();

        if (_mpb == null)
            _mpb = new MaterialPropertyBlock();

        _lineRenderer.useWorldSpace = true;
        _lineRenderer.positionCount = 2;
        ApplyVisualStyle();
    }

    public void Propagate(Vector3 startPosition, Vector3 direction)
    {
        Propagate(startPosition, direction, frequency, isFocused, bounceDepth);
    }

    public void Propagate(
        Vector3 startPosition,
        Vector3 direction,
        LightFrequency beamFrequency,
        bool focused,
        int depth)
    {
        EnsureLineRenderer();

        frequency = beamFrequency;
        isFocused = focused;
        bounceDepth = depth;
        ApplyVisualStyle();

        if (direction.sqrMagnitude < 0.00001f)
            direction = Vector3.forward;
        direction.Normalize();

        Vector3 endPosition = startPosition + direction * LongestBeamDistance;
        Vector3 hitNormal = Vector3.zero;

        int ignoreRaycastLayer = LayerMask.NameToLayer("Ignore Raycast");
        int rayMask = ignoreRaycastLayer >= 0 ? ~(1 << ignoreRaycastLayer) : ~0;

        if (Physics.Raycast(startPosition, direction, out RaycastHit hit, LongestBeamDistance, rayMask, QueryTriggerInteraction.Ignore))
        {
            endPosition = hit.point;
            hitNormal = hit.normal;

            PlayerRadiationHazard hazard = hit.collider.GetComponentInParent<PlayerRadiationHazard>();
            if (hazard != null)
            {
                hazard.RegisterExposure(frequency);
                OpticalElementThatTheBeamHit = null;
            }
            else if (hit.collider.TryGetComponent(out OpticalElement directElement))
            {
                OpticalElementThatTheBeamHit = IsValidTargetCollider(directElement, hit.collider) ? directElement : null;
            }
            else
            {
                OpticalElement parentElement = hit.collider.GetComponentInParent<OpticalElement>();
                OpticalElementThatTheBeamHit = IsValidTargetCollider(parentElement, hit.collider) ? parentElement : null;
            }
        }
        else
        {
            OpticalElementThatTheBeamHit = null;
        }

        StartPosition = startPosition;
        EndPosition = endPosition;
        HitNormal = hitNormal;
        UpdateLinePositions();

        if (OpticalElementThatTheBeamHit != null && depth < maxBounceDepth)
        {
            OpticalElementThatTheBeamHit.Propagate(this);
        }
    }

    public LaserBeam SpawnChildBeam(Transform parent)
    {
        LaserBeam template = Prefab != null ? Prefab : this;
        LaserBeam child = Instantiate(template, parent);
        child.Prefab = template;
        child.frequency = frequency;
        child.isFocused = isFocused;
        child.bounceDepth = bounceDepth + 1;
        return child;
    }

    private void ApplyVisualStyle()
    {
        float effectiveWidth = Mathf.Max(0.035f, width) * (isFocused ? 1.55f : 1.0f);
        _lineRenderer.widthMultiplier = 1f;
        _lineRenderer.startWidth = effectiveWidth;
        _lineRenderer.endWidth = effectiveWidth;

        Color c = Palette.GetBeamColor(frequency);
        _lineRenderer.startColor = c;
        _lineRenderer.endColor = c;

        _lineRenderer.GetPropertyBlock(_mpb);
        _mpb.SetColor(BaseColorId, c);
        _mpb.SetColor(ColorId, c);
        float intensity = isFocused ? 1.4f : 1.0f;
        _mpb.SetColor(EmissionColorId, c * intensity);
        _lineRenderer.SetPropertyBlock(_mpb);
    }

    private void UpdateLinePositions()
    {
        _lineRenderer.SetPosition(0, StartPosition);
        _lineRenderer.SetPosition(1, EndPosition);
    }

    private static bool IsValidTargetCollider(OpticalElement element, Collider hitCollider)
    {
        if (element == null)
            return false;

        if (element is ReactivePlant plant)
            return plant.IsBulbCollider(hitCollider);

        return true;
    }

    private void OnDestroy()
    {
        if (_opticalElementThatTheBeamHit != null)
        {
            _opticalElementThatTheBeamHit.UnregisterLaserBeam(this);
            _opticalElementThatTheBeamHit = null;
        }
    }
}
