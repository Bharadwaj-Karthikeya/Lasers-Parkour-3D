using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class Mirror : OpticalElement
{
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

        Vector3 outgoingDirection = Vector3.Reflect(pair.incoming.Direction, pair.incoming.HitNormal);
        Vector3 origin = pair.incoming.EndPosition + pair.incoming.HitNormal * 0.01f;

        pair.outgoing.Propagate(
            origin,
            outgoingDirection,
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
