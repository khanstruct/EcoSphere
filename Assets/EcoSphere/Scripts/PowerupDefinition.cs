using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // How a power-up works, and the setup tab it is listed under.
    // Ammo loads a sphere into the cannon (the Laser); Gear changes the cannon or its shots; Events change the level.
    public enum PowerupCategory { Ammo = 0, Gear = 1, Events = 2 }

    // A power-up the player can hold and spend: clicking it loads its sphere into the cannon (e.g. the Laser), or, for an Ammo power-up
    // without a sphere of its own (CopiesAmmo: the Mirror Shot), loads beside the cannon's ammo as more copies of it.
    [CreateAssetMenu(menuName = "EcoSphere/Powerup")]
    public sealed class PowerupDefinition : ScriptableObject
    {
        public string id, displayName;
        public PowerupCategory category = PowerupCategory.Ammo;
        [Tooltip("The sphere this power-up loads into the cannon when used (Ammo power-ups).")] public SphereDefinition ammo;
        [Tooltip("Shown in setup and in its level slot for power-ups without an ammo sphere. 256 px at most.")] public Sprite icon;
        [Header("Copying the cannon's ammo (an Ammo power-up without a sphere of its own: the Mirror Shot)")]
        [Min(1), Tooltip("Conjoined copies of the loaded ammo the shot fires, side by side (the Mirror Shot: 2). On limited-ammo worlds they are one shot.")]
        public int shotCopies = 1;
        [Range(.2f, 1), Tooltip("Each copy's size in the cannon, so they fit side by side; they fire at full size.")] public float cannonCopyScale = .5f;
        // Loads beside the cannon's ammo as more copies of it, instead of loading a sphere of its own.
        public bool CopiesAmmo => category == PowerupCategory.Ammo && !ammo && shotCopies > 1;
        public void Validate()
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || !Enum.IsDefined(typeof(PowerupCategory), category))
                throw new InvalidOperationException("Invalid power-up: " + name);
            if (category == PowerupCategory.Ammo ? !ammo && !CopiesAmmo : !ammo && !icon)
                throw new InvalidOperationException("Power-up " + id + (category == PowerupCategory.Ammo ? " needs an ammo sphere or shot copies" : " needs an icon or an ammo sphere"));
            if (!ammo && !icon) throw new InvalidOperationException("Power-up " + id + " needs an icon (it has no sphere to show)");
            if (shotCopies != 1 && !CopiesAmmo) throw new InvalidOperationException("Only an Ammo power-up without a sphere of its own copies shots: " + id);
            if (icon && Mathf.Max(icon.texture.width, icon.texture.height) > 256) throw new InvalidOperationException("Power-up icon exceeds 256 px: " + id);
        }
    }
}
