using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Disperses White light into Red, Green, Blue, and Violet beams.
/// Single-frequency beams are refracted by a predictable bend angle.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Prism : OpticalElement
{
    [SerializeField] private float exitRadiusOffset = 0.65f;
    [SerializeField] private float singleColorBendDegrees = 22f;

    private static readonly LightFrequency[] SpectrumFrequencies =
    {
        LightFrequency.Red,
        LightFrequency.Green,
        LightFrequency.Blue,
        LightFrequency.Violet
    };

    private static readonly float[] SpectrumAngles =
    {
        -18f,
        -6f,
        6f,
        18f
    };

    private class PrismBeamGroup
    {
        public LaserBeam incoming;
        public List<LaserBeam> outgoing = new List<LaserBeam>();
    }

    private readonly List<PrismBeamGroup> beamGroups = new List<PrismBeamGroup>();

    public override void RegisterLaserBeam(LaserBeam laserBeam)
    {
        if (laserBeam == null || FindGroup(laserBeam) != null)
            return;

        PrismBeamGroup group = new PrismBeamGroup { incoming = laserBeam };
        int count = laserBeam.frequency == LightFrequency.White ? SpectrumFrequencies.Length : 1;
        for (int i = 0; i < count; i++)
        {
            group.outgoing.Add(laserBeam.SpawnChildBeam(transform));
        }

        beamGroups.Add(group);
    }

    public override void UnregisterLaserBeam(LaserBeam laserBeam)
    {
        PrismBeamGroup group = FindGroup(laserBeam);
        if (group == null)
            return;

        ClearGroupOutgoing(group);
        beamGroups.Remove(group);
    }

    public override void Propagate(LaserBeam laserBeam)
    {
        PrismBeamGroup group = FindGroup(laserBeam);
        if (group == null)
            return;

        int requiredCount = laserBeam.frequency == LightFrequency.White ? SpectrumFrequencies.Length : 1;
        if (group.outgoing.Count != requiredCount)
        {
            ClearGroupOutgoing(group);
            for (int i = 0; i < requiredCount; i++)
                group.outgoing.Add(laserBeam.SpawnChildBeam(transform));
        }

        Vector3 inDir = laserBeam.Direction;
        Vector3 upAxis = transform.up;
        // Anchor emission along the prism central axis at the exact incoming beam strike height
        Vector3 hitAxisOrigin = transform.position + upAxis * Vector3.Dot(laserBeam.EndPosition - transform.position, upAxis);

        if (laserBeam.frequency == LightFrequency.White)
        {
            // Bend slightly toward the prism's local forward/right orientation while dispersing cleanly.
            Vector3 baseDir = Vector3.Slerp(inDir, transform.forward, 0.25f).normalized;
            for (int i = 0; i < SpectrumFrequencies.Length; i++)
            {
                Vector3 outDir = Quaternion.AngleAxis(SpectrumAngles[i], upAxis) * baseDir;
                Vector3 origin = hitAxisOrigin + outDir * exitRadiusOffset;
                group.outgoing[i].Propagate(
                    origin,
                    outDir,
                    SpectrumFrequencies[i],
                    laserBeam.isFocused,
                    laserBeam.bounceDepth + 1
                );
            }
        }
        else
        {
            Vector3 outDir = Quaternion.AngleAxis(singleColorBendDegrees, upAxis) * inDir;
            Vector3 origin = hitAxisOrigin + outDir * exitRadiusOffset;
            group.outgoing[0].Propagate(
                origin,
                outDir,
                laserBeam.frequency,
                laserBeam.isFocused,
                laserBeam.bounceDepth + 1
            );
        }
    }

    private void ClearGroupOutgoing(PrismBeamGroup group)
    {
        for (int i = 0; i < group.outgoing.Count; i++)
        {
            LaserBeam b = group.outgoing[i];
            if (b != null)
            {
                if (b.OpticalElementThatTheBeamHit != null)
                    b.OpticalElementThatTheBeamHit.UnregisterLaserBeam(b);
                Destroy(b.gameObject);
            }
        }
        group.outgoing.Clear();
    }

    private PrismBeamGroup FindGroup(LaserBeam incoming) =>
        beamGroups.Find(g => g.incoming == incoming);

    private void OnDestroy()
    {
        for (int i = beamGroups.Count - 1; i >= 0; i--)
        {
            PrismBeamGroup g = beamGroups[i];
            for (int j = 0; j < g.outgoing.Count; j++)
            {
                LaserBeam b = g.outgoing[j];
                if (b != null && b.OpticalElementThatTheBeamHit != null)
                    b.OpticalElementThatTheBeamHit.UnregisterLaserBeam(b);
            }
        }
        beamGroups.Clear();
    }
}
