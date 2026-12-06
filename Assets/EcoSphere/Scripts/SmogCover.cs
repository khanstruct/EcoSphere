using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The smog over one covered sphere: a dense soft disc with several cloud sprites on top, each offset, randomly turned and
    // drifting back and forth on its own heading so the cover churns. While covered, the sphere's own renderers (surface, icon,
    // glows) are hidden so its type can't be seen; aliens on it stay visible. Burst() reveals the sphere and throws the clouds
    // outward as they fade.
    public sealed class SmogCover : MonoBehaviour
    {
        sealed class Cloud { public SpriteRenderer renderer; public Vector2 offset, drift; public float period, phase, roll; }
        readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<Renderer> hidden = new List<Renderer>();
        SmogModifierDefinition definition;
        SpriteRenderer dense;
        Transform sphere;
        Camera view;
        float radius, opacity = 1, started;
        bool bursting;
        internal int CloudCount => clouds.Count;
        internal bool Opaque => opacity >= 1 && !bursting;
        internal bool Bursting => bursting;

        // On the sphere's root; thicken fades it in (spreading smog), otherwise it starts fully covering.
        public static SmogCover Create(Transform sphere, SmogModifierDefinition definition, float radius, Camera view, int order, bool thicken)
        {
            var go = new GameObject("Smog cover"); go.layer = sphere.gameObject.layer; go.transform.SetParent(sphere, false);
            go.transform.localPosition = new Vector3(0, 0, -radius * 1.3f);   // in front of every sphere surface
            var cover = go.AddComponent<SmogCover>();
            cover.definition = definition; cover.sphere = sphere; cover.view = view; cover.radius = radius; cover.started = Time.time;
            cover.dense = cover.Part("Dense smog", SoftDisc.Get(.85f),   // solid to 85% of its radius: at baseSize 1.22, just past the sphere's edge
                 radius * 2 * definition.baseSize, order);
            cover.dense.color = definition.baseColor;
            int count = Random.Range(definition.minimumClouds, definition.maximumClouds + 1);
            for (int i = 0; i < count; i++)
            {
                var cloud = new Cloud
                {
                    renderer = cover.Part("Smog cloud " + (i + 1), definition.cloud, radius * 2 * definition.cloudSize, order + 1 + i),
                    // Spread evenly around the centre (with jitter) so the clouds overlap into one mass.
                    offset = Quaternion.Euler(0, 0, i * 360f / count + Random.Range(-25f, 25f)) * Vector2.right * radius * definition.cloudOffset * Random.Range(.5f, 1f),
                    drift = Random.insideUnitCircle.normalized * radius * definition.driftDistance,
                    period = Random.Range(definition.minimumDriftPeriod, definition.maximumDriftPeriod),
                    phase = Random.value * Mathf.PI * 2, roll = Random.Range(0f, 360f),
                };
                cover.clouds.Add(cloud);
            }
            cover.opacity = thicken ? 0 : 1;
            cover.Apply();
            return cover;
        }

        SpriteRenderer Part(string name, Sprite sprite, float width, int order)
        {
            var go = new GameObject(name); go.layer = gameObject.layer; go.transform.SetParent(transform, false);
            var renderer = go.AddComponent<SpriteRenderer>(); renderer.sprite = sprite; renderer.sortingOrder = order;
            go.transform.localScale = Vector3.one * width / sprite.bounds.size.x;
            return renderer;
        }

        void LateUpdate()
        {
            if (bursting) return;
            if (opacity < 1) opacity = Mathf.Clamp01((Time.time - started) / definition.spreadSeconds);
            Apply();
        }

        void Apply()
        {
            transform.rotation = view ? view.transform.rotation : Quaternion.identity;
            float time = Time.time;
            foreach (var cloud in clouds)
            {
                float wave = Mathf.Sin(cloud.phase + time * Mathf.PI * 2 / cloud.period);
                cloud.renderer.transform.localPosition = cloud.offset + cloud.drift * wave;
                cloud.renderer.transform.localRotation = Quaternion.Euler(0, 0, cloud.roll + wave * definition.swayDegrees);
                SetAlpha(cloud.renderer, opacity);
            }
            SetAlpha(dense, definition.baseColor.a * opacity);
            // Hidden once the smog is thick enough to stand in for it; anything added to the sphere later (a freed glow) too.
            if (opacity >= .7f) HideSphere();
        }

        void HideSphere()
        {
            foreach (var renderer in sphere.GetComponentsInChildren<Renderer>())
            {
                if (renderer.transform.IsChildOf(transform) || renderer.GetComponentInParent<InfestedSphereVisual>() || renderer is LineRenderer) continue;
                if (renderer.enabled) { renderer.enabled = false; hidden.Add(renderer); }
            }
        }

        void Reveal()
        {
            foreach (var renderer in hidden) if (renderer) renderer.enabled = true;
            hidden.Clear();
        }

        // Cleared: the sphere shows again, and the clouds leave the sphere (under stage) to burst outward and fade.
        public void Burst(Transform stage)
        {
            if (bursting) return;
            bursting = true; Reveal();
            transform.SetParent(stage, true);
            StartCoroutine(BurstOut());
        }

        IEnumerator BurstOut()
        {
            float fromOpacity = opacity;
            var starts = new Vector3[clouds.Count]; var directions = new Vector3[clouds.Count]; var scales = new Vector3[clouds.Count];
            for (int i = 0; i < clouds.Count; i++)
            {
                var t = clouds[i].renderer.transform; starts[i] = t.localPosition; scales[i] = t.localScale;
                // Outward along each cloud's own side of the sphere, varied so they scatter in different directions.
                Vector2 away = clouds[i].offset.sqrMagnitude > .0001f ? clouds[i].offset.normalized : Random.insideUnitCircle.normalized;
                directions[i] = Quaternion.Euler(0, 0, Random.Range(-30f, 30f)) * away * radius * definition.burstDistance * Random.Range(.8f, 1.2f);
            }
            for (float time = 0; time < definition.burstSeconds; time += Time.deltaTime)
            {
                float p = time / definition.burstSeconds, eased = 1 - (1 - p) * (1 - p);
                for (int i = 0; i < clouds.Count; i++)
                {
                    var t = clouds[i].renderer.transform;
                    t.localPosition = starts[i] + directions[i] * eased; t.localScale = scales[i] * Mathf.Lerp(1, 1.25f, eased);
                    SetAlpha(clouds[i].renderer, fromOpacity * (1 - p));
                }
                SetAlpha(dense, definition.baseColor.a * fromOpacity * Mathf.Clamp01(1 - p * 2.5f));   // the dense core thins first
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy() { if (!bursting) Reveal(); }

        static void SetAlpha(SpriteRenderer renderer, float alpha) { var color = renderer.color; color.a = alpha; renderer.color = color; }
    }
}
