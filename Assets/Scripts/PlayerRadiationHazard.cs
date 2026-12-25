using UnityEngine;

/// <summary>
/// Tracks UV and X-Ray radiation exposure when the player stands inside hazardous beams.
/// </summary>
public class PlayerRadiationHazard : MonoBehaviour
{
    [Header("Exposure Durations (Seconds to Lethal)")]
    [SerializeField] private float uvLethalSeconds = 2.8f;
    [SerializeField] private float xrLethalSeconds = 1.6f;
    [SerializeField] private float recoveryRatePerSecond = 0.35f;

    public float ExposureNormalized { get; private set; }
    public RadiationType CurrentHazardType { get; private set; } = RadiationType.None;
    public bool IsBeingExposedThisFrame => exposedThisFrame;

    private bool exposedThisFrame;
    private RadiationType frameHazardType = RadiationType.None;

    public void RegisterExposure(LightFrequency frequency)
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
            return;

        if (frequency == LightFrequency.UV)
        {
            exposedThisFrame = true;
            if (frameHazardType != RadiationType.XR)
                frameHazardType = RadiationType.UV;
        }
        else if (frequency == LightFrequency.XR)
        {
            exposedThisFrame = true;
            frameHazardType = RadiationType.XR;
        }
    }

    private void LateUpdate()
    {
        if (GameManager.Instance != null && !GameManager.Instance.IsGameplayActive)
        {
            GameAudioManager.Instance?.SetRadiationLoop(RadiationType.None);
            exposedThisFrame = false;
            return;
        }

        if (exposedThisFrame)
        {
            CurrentHazardType = frameHazardType;
            float duration = frameHazardType == RadiationType.XR ? xrLethalSeconds : uvLethalSeconds;
            ExposureNormalized = Mathf.Clamp01(ExposureNormalized + Time.deltaTime / Mathf.Max(0.2f, duration));
            GameAudioManager.Instance?.SetRadiationLoop(CurrentHazardType);

            if (ExposureNormalized >= 1f)
            {
                GameAudioManager.Instance?.SetRadiationLoop(RadiationType.None);
                GameManager.Instance?.TriggerRadiationDeath(CurrentHazardType);
            }
        }
        else
        {
            ExposureNormalized = Mathf.Clamp01(ExposureNormalized - recoveryRatePerSecond * Time.deltaTime);
            if (ExposureNormalized <= 0.001f)
            {
                ExposureNormalized = 0f;
                CurrentHazardType = RadiationType.None;
            }
            GameAudioManager.Instance?.SetRadiationLoop(RadiationType.None);
        }

        exposedThisFrame = false;
        frameHazardType = RadiationType.None;
    }
}
