using System.Collections;
using UnityEngine;
namespace EcoSphere
{
    // Continuous Rotation in play (definition: ContinuousRotationModifierDefinition). The world's rules already drop the per-round
    // turn; here the cluster turns at a steady rate every frame, shots in flight and all. A sphere it swings into an edge or the
    // cannon loses the level, as after a turn. Stasis (LevelFrozen) holds it still; a Time Warp spins it backwards while the shot
    // rewinds. It also waits while a natural sphere is being shown and once the level is over. A round passed without a shot
    // (Orbit) speeds it up for a moment instead of the turn it would otherwise take (PassedRoundSpin).
    public sealed partial class EcoSpherePrototype
    {
        ContinuousRotationModifierDefinition continuousRotation;
        float rewindSpinFrom, spinBoost = 1;   // spinBoost: how many times its usual speed it is turning right now
        // For the checks: degrees turned by the steady spin so far.
        internal float ContinuousSpin { get; private set; }
        internal bool ContinuouslyRotating => continuousRotation;

        void ApplyContinuousRotation()
        {
            if (preparedWorld == null) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions) if (modifier is ContinuousRotationModifierDefinition definition) continuousRotation = definition;
            if (continuousRotation) continuousRotation.Validate();
        }

        // Update: the steady turn, then whether it has swung the cluster into an edge.
        void SpinContinuously()
        {
            if (!continuousRotation || starfall || failed || complete || LevelFrozen || Rewinding || NaturalIntroPlaying) return;
            float step = continuousRotation.degreesPerSecond * spinBoost * Time.deltaTime;
            spinAngle += step; ContinuousSpin += Mathf.Abs(step);
            cluster.rotation = Quaternion.Euler(0, 0, spinAngle);
            if (ready && !projectile) CheckGameOver();
        }

        // Time Warp: as the shot rewinds, the cluster spins backwards from where it was (rewindTurns of a turn), easing in and out,
        // and stays where that leaves it. `progress` runs 0..1; BeginRewindSpin first, before the board is restored.
        // LevelTurn, on a round passed without a shot: the spin eases up to passedRoundSpeedup times its speed and back down over
        // passedRoundSeconds. The round's check that the cluster hasn't swung into an edge follows it.
        IEnumerator PassedRoundSpin()
        {
            if (!continuousRotation || continuousRotation.passedRoundSeconds <= 0) yield break;
            status.text = "CLUSTER ROTATING";
            float seconds = continuousRotation.passedRoundSeconds;
            try
            {
                for (float t = 0; t < seconds && !failed; t += Time.deltaTime)
                {
                    spinBoost = 1 + (continuousRotation.passedRoundSpeedup - 1) * Mathf.Sin(Mathf.PI * t / seconds);
                    yield return null;
                }
            }
            finally { spinBoost = 1; }
        }

        void BeginRewindSpin() => rewindSpinFrom = spinAngle;
        // A cluster sphere's filmed pose, filmed with the cluster as it was then (`clusterThen`), moved onto the cluster as it is
        // now in the rewind spin: turned about the cluster by the difference. So the spheres sweep the whole backwards spin, and
        // end exactly in their cells.
        void SpinRewoundPose(ref Vector3 position, ref Quaternion rotation, ShotRecording.Pose clusterThen)
        {
            if (!continuousRotation || !clusterThen.present) return;
            var turn = cluster.rotation * Quaternion.Inverse(clusterThen.rotation);
            position = cluster.position + turn * (position - clusterThen.position);
            rotation = turn * rotation;
        }
        void RewindSpin(float progress)
        {
            if (!continuousRotation) return;
            float back = Mathf.Sign(continuousRotation.degreesPerSecond) * 360 * continuousRotation.rewindTurns;
            spinAngle = rewindSpinFrom - back * Mathf.SmoothStep(0, 1, progress);
            cluster.rotation = Quaternion.Euler(0, 0, spinAngle);
        }
    }
}
