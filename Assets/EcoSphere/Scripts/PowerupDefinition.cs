using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // A power-up the player can hold and spend: clicking it loads its sphere into the cannon (e.g. the Laser).
    [CreateAssetMenu(menuName = "EcoSphere/Powerup")]
    public sealed class PowerupDefinition : ScriptableObject
    {
        public string id, displayName;
        [Tooltip("The sphere this power-up loads into the cannon when used.")] public SphereDefinition ammo;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !ammo)
                throw new InvalidOperationException("Invalid power-up: " + name);
        }
    }
}
