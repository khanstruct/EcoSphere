using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // How a power-up works, and the setup tab it is listed under.
    // Ammo loads a sphere into the cannon (the Laser); Gear changes the cannon or its shots; Events change the level.
    public enum PowerupCategory { Ammo = 0, Gear = 1, Events = 2 }

    // A power-up the player can hold and spend: clicking it loads its sphere into the cannon (e.g. the Laser).
    [CreateAssetMenu(menuName = "EcoSphere/Powerup")]
    public sealed class PowerupDefinition : ScriptableObject
    {
        public string id, displayName;
        public PowerupCategory category = PowerupCategory.Ammo;
        [Tooltip("The sphere this power-up loads into the cannon when used (Ammo power-ups).")] public SphereDefinition ammo;
        [Tooltip("Shown in setup for power-ups without an ammo sphere (Gear and Events). 256 px at most.")] public Sprite icon;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(PowerupCategory), category))
                throw new InvalidOperationException("Invalid power-up: " + name);
            if (category == PowerupCategory.Ammo ? !ammo : !ammo && !icon)
                throw new InvalidOperationException("Power-up " + id + (category == PowerupCategory.Ammo ? " needs an ammo sphere" : " needs an icon or an ammo sphere"));
            if (icon && Mathf.Max(icon.texture.width, icon.texture.height) > 256) throw new InvalidOperationException("Power-up icon exceeds 256 px: " + id);
        }
    }
}
