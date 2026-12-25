using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Selective wavelength filter: extracts passFrequency from White light,
/// transmits matching frequency, and absorbs non-matching frequencies.
/// </summary>
[RequireComponent(typeof(Collider))]
public class OpticalFilter : OpticalElement
{
    [SerializeField] private LightFrequency passFrequency = LightFrequency.Red;
    [SerializeField] private float exitOffset = 0.22f;

    public LightFrequency PassFrequency
    {
        get => passFrequency;
        set => passFrequency = value;
    }

    private readonly List<LaserBeamPair> laserBeamPairs = new List<LaserBeamPair>();

    public override void RegisterLaserBeam(LaserBeam laserBeam)
    {
        if (laserBeam == null || GetPairFromIncomingBeam(laserBeam) != null)
            return;

        LaserBeam outgoingLaserBeam = laserBeam.SpawnChildBeam(transform);
        laserBeamPairs.Add(new LaserBeamPair(laserBeam, outgoingLaserBeam));
    }

    public override void UnregisterLaserBeam(LaserBeam laserBeam)
    {
        LaserBeamPair pair = GetPairFromIncomingBeam(laserBeam);
        if (pair == null)
            return;

        if (pair.outgoing != null)
        {
            if (pair.outgoing.OpticalElementThatTheBeamHit != null)
                pair.outgoing.OpticalElementThatTheBeamHit.UnregisterLaserBeam(pair.outgoing);

            Destroy(pair.outgoing.gameObject);
        }

        laserBeamPairs.Remove(pair);
    }

    public override void Propagate(LaserBeam laserBeam)
    {
        LaserBeamPair pair = GetPairFromIncomingBeam(laserBeam);
        if (pair == null || pair.outgoing == null)
            return;

        bool transmits = pair.incoming.frequency == LightFrequency.White ||
                         pair.incoming.frequency == passFrequency;

        if (!transmits)
        {
            if (pair.outgoing.OpticalElementThatTheBeamHit != null)
                pair.outgoing.OpticalElementThatTheBeamHit.UnregisterLaserBeam(pair.outgoing);
            pair.outgoing.gameObject.SetActive(false);
            return;
        }

        if (!pair.outgoing.gameObject.activeSelf)
            pair.outgoing.gameObject.SetActive(true);

        Vector3 outDir = pair.incoming.Direction;
        Vector3 origin = pair.incoming.EndPosition + outDir * exitOffset;

        pair.outgoing.Propagate(
            origin,
            outDir,
            passFrequency,
            pair.incoming.isFocused,
            pair.incoming.bounceDepth + 1
        );
    }

    private LaserBeamPair GetPairFromIncomingBeam(LaserBeam laserBeam) =>
        laserBeamPairs.Find(x => x.incoming == laserBeam);

    private void OnDestroy()
    {
        for (int i = laserBeamPairs.Count - 1; i >= 0; i--)
        {
            LaserBeamPair pair = laserBeamPairs[i];
            if (pair.outgoing != null && pair.outgoing.OpticalElementThatTheBeamHit != null)
                pair.outgoing.OpticalElementThatTheBeamHit.UnregisterLaserBeam(pair.outgoing);
        }
        laserBeamPairs.Clear();
    }
}
