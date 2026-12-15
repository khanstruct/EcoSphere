using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    // Pale dots appearing around a sphere and drawn into its centre, fading in as they start and out as they arrive.
    public sealed class MagneticMotes : MonoBehaviour
    {
        sealed class Mote { public SpriteRenderer renderer; public Vector2 from; public float age; }
        readonly List<Mote> live = new List<Mote>(), spare = new List<Mote>();
        public PowerupDefinition Source { get; private set; }
        float radius, due; int order;
        public int Count => live.Count;
        // For the checks: each live dot's distance from the centre, as a share of where it started.
        public IEnumerable<float> Progress { get { foreach (var mote in live) yield return mote.age / Source.moteSeconds; } }

        public static MagneticMotes Create(Transform sphere, PowerupDefinition source, float sphereRadius, int order)
        {
            var go = new GameObject("Magnetic motes"); go.layer = sphere.gameObject.layer;
            go.transform.SetParent(sphere, false); go.transform.localPosition = new Vector3(0, 0, -sphereRadius * 1.1f);   // in front of the sphere
            var dots = go.AddComponent<MagneticMotes>();
            dots.Source = source; dots.radius = sphereRadius; dots.order = order;
            return dots;
        }

        void Update()
        {
            float seconds = Source.moteSeconds;
            for (due += Time.deltaTime * Source.motesPerSecond; due >= 1; due--) Spawn();
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var mote = live[i];
                mote.age += Time.deltaTime;
                float t = mote.age / seconds;
                if (t >= 1) { mote.renderer.enabled = false; live.RemoveAt(i); spare.Add(mote); continue; }
                float pulled = t * t;   // drawn in faster as it nears the centre
                mote.renderer.transform.localPosition = mote.from * (1 - pulled);
                mote.renderer.transform.localScale = Vector3.one * Mathf.Lerp(1, .4f, pulled) * radius * 2 * Source.moteDiameters / mote.renderer.sprite.bounds.size.x;
                var color = Source.moteColor; color.a *= Mathf.Clamp01(t * 5) * Mathf.Clamp01((1 - t) * 4);
                mote.renderer.color = color;
            }
        }

        void Spawn()
        {
            Mote mote;
            if (spare.Count > 0) { mote = spare[spare.Count - 1]; spare.RemoveAt(spare.Count - 1); }
            else
            {
                var go = new GameObject("Mote"); go.layer = gameObject.layer; go.transform.SetParent(transform, false);
                var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = SoftDisc.Get(.35f); renderer.sortingOrder = order;
                mote = new Mote { renderer = renderer };
            }
            float angle = Random.value * Mathf.PI * 2, distance = radius * Source.moteStartRadii * Random.Range(.85f, 1.1f);
            mote.from = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance; mote.age = 0;
            mote.renderer.transform.localPosition = mote.from; mote.renderer.color = Color.clear; mote.renderer.enabled = true;
            live.Add(mote);
        }
    }
}
