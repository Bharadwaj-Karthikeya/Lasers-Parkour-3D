using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Double-sided convex lens that concentrates an incoming beam into a focused beam.
/// </summary>
[RequireComponent(typeof(Collider))]
public class Lens : OpticalElement
{
    [SerializeField] private float exitOffset = 0.28f;
    [SerializeField] private float minAlignmentDot = 0.25f;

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

        Vector3 inDir = pair.incoming.Direction;
        float alignment = Mathf.Abs(Vector3.Dot(inDir, transform.forward));

        if (alignment < minAlignmentDot)
        {
            // Hit edge-on; turn off outgoing segment.
            pair.outgoing.gameObject.SetActive(false);
            if (pair.outgoing.OpticalElementThatTheBeamHit != null)
                pair.outgoing.OpticalElementThatTheBeamHit.UnregisterLaserBeam(pair.outgoing);
            return;
        }

        if (!pair.outgoing.gameObject.activeSelf)
            pair.outgoing.gameObject.SetActive(true);

        // Collimates gently toward the lens optical axis at the incoming strike height.
        Vector3 opticalAxis = Vector3.Dot(inDir, transform.forward) >= 0f ? transform.forward : -transform.forward;
        Vector3 outDir = Vector3.Slerp(inDir, opticalAxis, 0.35f).normalized;
        Vector3 hitAxisOrigin = transform.position + transform.up * Vector3.Dot(pair.incoming.EndPosition - transform.position, transform.up);
        Vector3 origin = hitAxisOrigin + outDir * exitOffset;

        pair.outgoing.Propagate(
            origin,
            outDir,
            pair.incoming.frequency,
            true,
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
