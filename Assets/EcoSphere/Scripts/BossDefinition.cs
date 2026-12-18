using System;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A boss: the enemy that takes a boss system's place on the Galaxy map (WorldCatalog.bossSystemInterval). Its system has
    // one world, the boss level, drawn and played from this data: the art stands where a sun would (Galaxy map, System screen,
    // the level's low arch), the level takes the boss's rules (its modifiers, e.g. the Alien Hive) and its sphere count, and
    // a win plays the boss's victory voice. Which boss a player meets follows the Catalogue's recipe count (WorldCatalog.BossFor).
    [CreateAssetMenu(menuName = "EcoSphere/Boss")]
    public sealed class BossDefinition : ScriptableObject
    {
        public string id, displayName;
        [Min(0),Tooltip("This boss is met while the player has found fewer than this many Catalogue recipes (Total Recipes); 0 has no limit. " +
            "Bosses are checked in catalog order, and once every limit is passed the last boss repeats.")]
        public int maximumRecipesFound;
        [Tooltip("The boss's art and info, drawn wherever a system's sun is (its id is the boss system's sun type). Never rolled as a sun.")]
        public SunTypeDefinition sun = new SunTypeDefinition { isStar = false, systemChance = 0, colorWeight = 0 };
        [Header("The boss level")]
        [Tooltip("The level's rules: modifiers that make up the fight (each must be in the catalog's reserved or procedural modifiers).")]
        public List<WorldModifierDefinition> modifiers = new List<WorldModifierDefinition>();
        [Min(1),Tooltip("The most spheres the boss level asks for. It asks for this many, or every owned sphere when the player owns fewer.")]
        public int maximumSpheres = 6;
        [Tooltip("Whether procedural level modifiers may roll on the boss level as on any world. Off: only the boss's own modifiers.")]
        public bool levelModifiers;
        [Tooltip("Whether a naturally occurring sphere may appear on the boss level as on any world.")]
        public bool naturalSpheres;
        [Header("Presentation")]
        [Tooltip("System screen: the art stands at the centre, enlarged, with the boss level at its heart and no orbit lines, " +
            "instead of rising from the bottom as a sun does.")]
        public bool centredOnSystemScreen = true;
        [Tooltip("Level: the art stands at the top in the receiving planet's place (the planet is hidden), and nothing rises at the bottom.")]
        public bool replacesLevelPlanet = true;
        [Header("Voice")]
        [Tooltip("Played in place of World Complete when the boss level is won.")] public AudioClip victoryVoice;
        [Tooltip("Played in place of Creation Failed when the boss level is lost; empty keeps Creation Failed.")] public AudioClip defeatVoice;

        // The sphere count the boss level asks for when its system is offered: maximumSpheres, or every owned sphere when the player
        // owns fewer, so a small collection is never shut out of the boss. `floor` is the smallest count any procedural world asks for.
        public int RequiredSpheres(PlayerProfile profile, int floor) => Mathf.Max(floor, Mathf.Min(maximumSpheres, ProfileService.OwnedSphereCount(profile)));
        public AudioClip ResultVoice(bool won) => won ? victoryVoice : defeatVoice;

        public void Validate(WorldCatalog catalog)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(displayName) || sun == null || string.IsNullOrWhiteSpace(sun.id))
                throw new InvalidOperationException("A boss needs an id, a name and its sun art: " + name);
            if (!sun.sprite) throw new InvalidOperationException(id + " has no art");
            if (sun.systemChance > 0 || sun.colorWeight > 0 || sun.unlockedBy) throw new InvalidOperationException(id + "'s art must never roll as a sun");
            if (catalog.sunTypes.Exists(other => other != null && other.id == sun.id)) throw new InvalidOperationException(id + " shares its sun id with a sun type");
            if (modifiers.Count > catalog.maximumModifiersPerWorld) throw new InvalidOperationException(id + " has more than " + catalog.maximumModifiersPerWorld + " modifiers");
            foreach (var modifier in modifiers)
            {
                if (!modifier || !modifier.HasGameplay) throw new InvalidOperationException(id + " names a missing or unimplemented modifier");
                if (catalog.Modifier(modifier.id) != modifier) throw new InvalidOperationException(id + "'s " + modifier.id + " must be in the catalog's modifiers");
            }
        }
    }
}
