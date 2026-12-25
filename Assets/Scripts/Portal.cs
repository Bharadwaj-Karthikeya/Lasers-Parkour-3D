using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class Portal : OpticalElement
{
    public Transform Target;

    private readonly List<LaserBeamPair> laserBeamPairs = new List<LaserBeamPair>();
    private BoxCollider _boxCollider;

    private void Awake()
    {
        _boxCollider = GetComponent<BoxCollider>();
    }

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
        if (Target == null)
            return;

        LaserBeamPair pair = GetPairFromIncomingBeam(laserBeam);
        if (pair == null || pair.outgoing == null)
            return;

        Vector3 localHitPosition = transform.InverseTransformPoint(pair.incoming.EndPosition);
        Vector3 targetPosition = Target.TransformPoint(localHitPosition);

        Vector3 localDirection = transform.InverseTransformDirection(pair.incoming.Direction);
        Vector3 targetDirection = Target.TransformDirection(localDirection).normalized;

        float offset = _boxCollider != null ? Mathf.Max(0.15f, _boxCollider.size.z) : 0.25f;
        targetPosition += targetDirection * offset;

        pair.outgoing.Propagate(
            targetPosition,
            targetDirection,
            pair.incoming.frequency,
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
