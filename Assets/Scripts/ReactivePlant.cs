using System.Collections.Generic;
using UnityEngine;

public class ReactivePlant : OpticalElement
{
    [Header("Visuals & Bulb Colliders")]
    [SerializeField] private Renderer targetRenderer;
    [SerializeField] private Renderer[] bulbRenderers;
    [SerializeField] private Collider[] bulbColliders;
    [SerializeField] private Renderer indicatorRenderer;

    [Header("Target Requirements")]
    [SerializeField] private bool acceptAnyFrequency = true;
    [SerializeField] private LightFrequency requiredFrequency = LightFrequency.White;
    [SerializeField] private bool requiresFocused = false;

    public bool AcceptAnyFrequency
    {
        get => acceptAnyFrequency;
        set { acceptAnyFrequency = value; UpdateIndicatorColor(); }
    }

    public LightFrequency RequiredFrequency
    {
        get => requiredFrequency;
        set { requiredFrequency = value; UpdateIndicatorColor(); }
    }

    public bool RequiresFocused
    {
        get => requiresFocused;
        set { requiresFocused = value; UpdateIndicatorColor(); }
    }

    public bool IsSatisfied { get; private set; }

    private Material[] bulbMaterials;
    private Material indicatorMaterial;
    private readonly HashSet<LaserBeam> activeBeams = new HashSet<LaserBeam>();

    private static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
    private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

    private void Awake()
    {
        ResolveBulbTargets();
        CacheAndDisableBulbEmission();

        if (indicatorRenderer != null)
        {
            indicatorMaterial = indicatorRenderer.material;
            UpdateIndicatorColor();
        }
    }

    private void ResolveBulbTargets()
    {
        if (bulbRenderers == null || bulbRenderers.Length == 0)
        {
            if (targetRenderer != null)
            {
                bulbRenderers = new[] { targetRenderer };
            }
            else
            {
                List<Renderer> foundRenderers = new List<Renderer>();
                foreach (Renderer r in GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name.ToLowerInvariant().Contains("bl"))
                        foundRenderers.Add(r);
                }
                bulbRenderers = foundRenderers.Count > 0 ? foundRenderers.ToArray() : GetComponentsInChildren<Renderer>(true);
            }
        }

        if (bulbColliders == null || bulbColliders.Length == 0)
        {
            List<Collider> foundCols = new List<Collider>();
            for (int i = 0; i < bulbRenderers.Length; i++)
            {
                if (bulbRenderers[i] == null) continue;
                Collider col = bulbRenderers[i].GetComponent<Collider>();
                if (col != null)
                    foundCols.Add(col);
            }
            bulbColliders = foundCols.ToArray();
        }
    }

    private void CacheAndDisableBulbEmission()
    {
        if (bulbRenderers == null || bulbRenderers.Length == 0)
        {
            bulbMaterials = new Material[0];
            return;
        }

        bulbMaterials = new Material[bulbRenderers.Length];

        for (int i = 0; i < bulbRenderers.Length; i++)
        {
            if (bulbRenderers[i] == null)
                continue;

            Material mat = bulbRenderers[i].material;
            bulbMaterials[i] = mat;
            mat.DisableKeyword("_EMISSION");
        }
    }

    public bool IsBulbCollider(Collider hitCollider)
    {
        if (hitCollider == null)
            return false;

        if (bulbColliders == null || bulbColliders.Length == 0)
            return true;

        for (int i = 0; i < bulbColliders.Length; i++)
        {
            if (bulbColliders[i] == hitCollider)
                return true;
        }

        return false;
    }

    private void Start()
    {
        GameManager.Instance?.RegisterPlant(this);
        UpdateIndicatorColor();
    }

    public override void RegisterLaserBeam(LaserBeam laserBeam)
    {
        if (laserBeam != null)
            activeBeams.Add(laserBeam);
        EvaluateSatisfaction();
    }

    public override void UnregisterLaserBeam(LaserBeam laserBeam)
    {
        if (laserBeam != null)
            activeBeams.Remove(laserBeam);
        EvaluateSatisfaction();
    }

    public override void Propagate(LaserBeam laserBeam)
    {
        if (laserBeam != null)
            activeBeams.Add(laserBeam);
        EvaluateSatisfaction();
    }

    public void SetIlluminated(bool illuminated)
    {
        ApplySatisfiedState(illuminated);
    }

    public string GetRequirementDescription()
    {
        string freqText = acceptAnyFrequency ? "Any Light" : requiredFrequency.GetFrequencyDisplayName();
        return requiresFocused ? $"Focused {freqText}" : freqText;
    }

    private void EvaluateSatisfaction()
    {
        activeBeams.RemoveWhere(b => b == null);

        bool satisfied = false;
        foreach (LaserBeam beam in activeBeams)
        {
            if (DoesBeamSatisfy(beam))
            {
                satisfied = true;
                break;
            }
        }

        ApplySatisfiedState(satisfied);
    }

    private bool DoesBeamSatisfy(LaserBeam beam)
    {
        if (beam == null)
            return false;

        if (!acceptAnyFrequency && beam.frequency != requiredFrequency)
            return false;

        if (requiresFocused && !beam.isFocused)
            return false;

        return true;
    }

    private void ApplySatisfiedState(bool satisfied)
    {
        if (IsSatisfied == satisfied)
            return;

        IsSatisfied = satisfied;

        if (IsSatisfied)
            GameAudioManager.Instance?.PlayPlantActivated();

        if (bulbMaterials != null)
        {
            for (int i = 0; i < bulbMaterials.Length; i++)
            {
                Material mat = bulbMaterials[i];
                if (mat == null)
                    continue;

                if (satisfied)
                    mat.EnableKeyword("_EMISSION");
                else
                    mat.DisableKeyword("_EMISSION");
            }
        }

        UpdateIndicatorColor();
        GameManager.Instance?.NotifyPlantStateChanged();
    }

    private void UpdateIndicatorColor()
    {
        if (indicatorMaterial == null)
            return;

        Color reqColor = acceptAnyFrequency ? Palette.AccentCyan : Palette.GetBeamColor(requiredFrequency);
        Color finalColor = IsSatisfied ? Palette.SuccessEmerald : reqColor;

        if (indicatorMaterial.HasProperty(BaseColor))
            indicatorMaterial.SetColor(BaseColor, finalColor);
        if (indicatorMaterial.HasProperty(EmissionColor))
        {
            indicatorMaterial.EnableKeyword("_EMISSION");
            indicatorMaterial.SetColor(EmissionColor, finalColor * (IsSatisfied ? 2.4f : 0.9f));
        }
    }

    private void OnDestroy()
    {
        GameManager.Instance?.UnregisterPlant(this);
        if (bulbMaterials != null)
        {
            for (int i = 0; i < bulbMaterials.Length; i++)
            {
                if (bulbMaterials[i] != null)
                    Destroy(bulbMaterials[i]);
            }
        }
        if (indicatorMaterial != null)
            Destroy(indicatorMaterial);
    }
}
