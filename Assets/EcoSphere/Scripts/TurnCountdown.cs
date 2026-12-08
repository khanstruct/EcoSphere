using TMPro;
using UnityEngine;

namespace EcoSphere
{
    // A board sphere that counts down the turns after it attaches (SphereDefinition.HasCountdown: the Laser fires, the Time Bomb
    // explodes), with its digits drawn upright on its face. The turn it attached on doesn't count.
    public sealed class TurnCountdown : MonoBehaviour
    {
        public TextMeshPro digits;
        public int turns = 3;
        public int placedTurn = -1;

        // One turn passes; true when it has run out. The turn it was placed on is skipped.
        public bool Tick(int turn)
        {
            if (placedTurn == turn) return false;
            turns--;
            return turns <= 0;
        }

        void LateUpdate()
        {
            if (!digits) return;
            digits.text = turns.ToString();
            digits.transform.rotation = Quaternion.identity;
        }
    }
}
