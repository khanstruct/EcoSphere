using UnityEngine;

namespace EcoSphere
{
    // The Laser's aim (its countdown is the sphere's TurnCountdown).
    public sealed class LaserSphere : MonoBehaviour
    {
        public Transform mechanism;
        public int directionIndex;
        public Vector2 LocalDirection => Quaternion.Euler(0, 0, -60 * directionIndex) * Vector2.right;

        public const int Directions = 6;
        public Quaternion MechanismRotation => Quaternion.Euler(0, 0, -90 - 60 * directionIndex);

        // Points the beam along one of the six hex directions (0 = right, then clockwise in 60-degree steps).
        public void Face(int index)
        {
            directionIndex = ((index % Directions) + Directions) % Directions;
            mechanism.localRotation = MechanismRotation;
        }

        // A newly attached laser faces a random hex direction.
        public void FaceRandomly() => Face(Random.Range(0, Directions));

        public void RotateClockwise() => Face(directionIndex + 1);
    }
}
