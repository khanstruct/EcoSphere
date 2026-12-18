using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // A receiving planet that still does its work (streaks land on it, its surface takes the level's composition, the result
    // world is read from it) but is not drawn: something else stands in its place, e.g. a boss (BossDefinition.replacesLevelPlanet).
    // Its own renderer and every part the surface adds or re-enables later (atmosphere, clouds, rings, moons) stay hidden;
    // renderers passed to Show (a streak's impact flash) are left visible.
    public sealed class ConcealedPlanet : MonoBehaviour
    {
        readonly List<Renderer> renderers = new List<Renderer>();
        readonly HashSet<Renderer> shown = new HashSet<Renderer>();

        public void Show(Renderer renderer) { if (renderer) shown.Add(renderer); }

        void LateUpdate()
        {
            GetComponentsInChildren(true, renderers);
            foreach (var renderer in renderers) if (renderer.enabled && !shown.Contains(renderer)) renderer.enabled = false;
            shown.RemoveWhere(renderer => !renderer);
        }
    }
}
