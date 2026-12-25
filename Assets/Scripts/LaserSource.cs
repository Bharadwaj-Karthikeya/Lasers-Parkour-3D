using UnityEngine;

public class LaserSource : MonoBehaviour
{
    public Transform sourceTransform;
    public LaserBeam laserBeam;
    public LightFrequency beamFrequency = LightFrequency.White;
    public bool startsFocused = false;

    private void Awake()
    {
        if (sourceTransform == null)
            sourceTransform = transform;

        if (laserBeam == null)
            laserBeam = GetComponentInChildren<LaserBeam>();
    }

    private void Update()
    {
        if (laserBeam == null || sourceTransform == null)
            return;

        laserBeam.Propagate(
            sourceTransform.position,
            sourceTransform.forward,
            beamFrequency,
            startsFocused,
            0
        );
    }
}
