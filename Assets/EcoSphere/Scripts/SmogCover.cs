using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The smog over one covered sphere: a dense soft disc with several cloud sprites on top, each offset, randomly turned and
    // drifting back and forth on its own heading so the cover churns. While covered, the sphere's own renderers (surface, icon,
    // glows) are hidden so its type can't be seen; aliens on it stay visible. Burst() reveals the sphere and throws the clouds
    // outward as they fade. While Lit (Illuminate) the sphere shows: its clouds move behind it, grown so they billow out around it,
    // and it shows through a haze: its own colours drawn toward the smog's and the dense smog over it, both by revealedDensity.
    // (The tint does the work: the spheres render brighter than white, so a thin sprite over them barely shows.)
    public sealed class SmogCover : MonoBehaviour
    {
        sealed class Cloud { public SpriteRenderer renderer; public Vector2 offset, drift; public float period, phase, roll; }
        readonly List<Cloud> clouds = new List<Cloud>();
        readonly List<Renderer> hidden = new List<Renderer>();
        readonly Dictionary<Renderer, Color> tinted = new Dictionary<Renderer, Color>();   // each hazed renderer's own colour
        static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        MaterialPropertyBlock block;
        SmogModifierDefinition definition;
        SpriteRenderer dense;
        Transform sphere;
        Camera view;
        float radius, opacity = 1, started, lit;
        bool bursting;
        int[] orders;
        Vector3[] cloudScales;
        // While set the sphere shows, its smog behind it.
        public bool Lit { get; set; }
        internal bool Revealing => lit >= 1;
        // For the checks: the dense smog over the sphere.
        internal SpriteRenderer Dense => dense;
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
            cover.cloudScales = cover.clouds.ConvertAll(cloud => cloud.renderer.transform.localScale).ToArray();
            cover.orders = new int[cover.clouds.Count + 1];
            cover.orders[0] = cover.dense.sortingOrder;
            for (int i = 0; i < cover.clouds.Count; i++) cover.orders[i + 1] = cover.clouds[i].renderer.sortingOrder;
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
            ApplyLight();
            // Hidden once the smog is thick enough to stand in for it; anything added to the sphere later (a freed glow) too.
            if (Lit) Reveal();
            else if (opacity >= .7f && lit <= 0) HideSphere();
            Haze(Mathf.SmoothStep(0, 1, lit) * definition.revealedDensity);
        }

        // Lit, the clouds slide from in front of the sphere to behind it (and grow), sorted under the sphere's own parts, while the
        // dense smog stays in front, thinning to revealedDensity.
        void ApplyLight()
        {
            lit = Mathf.MoveTowards(lit, Lit ? 1 : 0, Time.deltaTime / definition.revealSeconds);
            float k = Mathf.SmoothStep(0, 1, lit);
            SetAlpha(dense, definition.baseColor.a * opacity * Mathf.Lerp(1, definition.revealedDensity, k));
            bool behind = k > .5f;
            for (int i = 0; i < clouds.Count; i++)
            {
                var t = clouds[i].renderer.transform;
                t.localPosition = new Vector3(t.localPosition.x, t.localPosition.y, k * radius * 2.6f);   // from in front of the sphere to behind it
                t.localScale = cloudScales[i] * Mathf.Lerp(1, definition.revealedScale, k);
                clouds[i].renderer.sortingOrder = behind ? i - clouds.Count : orders[i + 1];
            }
        }

        // The sphere's own renderers (not the smog, aliens on it or lines).
        IEnumerable<Renderer> SphereParts()
        {
            foreach (var renderer in sphere.GetComponentsInChildren<Renderer>())
                if (!renderer.transform.IsChildOf(transform) && !renderer.GetComponentInParent<InfestedSphereVisual>() && !(renderer is LineRenderer)) yield return renderer;
        }

        void HideSphere()
        {
            foreach (var renderer in SphereParts()) if (renderer.enabled) { renderer.enabled = false; hidden.Add(renderer); }
        }

        // Draws the sphere's colours this far toward the smog's (0 restores them): sprites by their colour, surfaces by _BaseColor.
        void Haze(float amount)
        {
            if (amount <= 0 && tinted.Count == 0) return;
            block ??= new MaterialPropertyBlock();
            if (amount > 0) foreach (var renderer in SphereParts())
                if (!tinted.ContainsKey(renderer)) tinted[renderer] = Color(renderer);
            foreach (var pair in tinted)
            {
                if (!pair.Key) continue;
                var hazed = UnityEngine.Color.Lerp(pair.Value, definition.baseColor, amount);
                hazed.a = Color(pair.Key).a;   // its alpha is its own (a matched sphere fading out)
                SetColor(pair.Key, hazed);
            }
            if (amount <= 0) tinted.Clear();
        }
        Color Color(Renderer renderer)
        {
            if (renderer is SpriteRenderer sprite) return sprite.color;
            renderer.GetPropertyBlock(block);
            return block.HasColor(BaseColorId) ? block.GetColor(BaseColorId) : UnityEngine.Color.white;
        }
        void SetColor(Renderer renderer, Color color)
        {
            if (renderer is SpriteRenderer sprite) { sprite.color = color; return; }
            renderer.GetPropertyBlock(block); block.SetColor(BaseColorId, color); renderer.SetPropertyBlock(block);
        }
        // For the checks: how far the sphere's colours are drawn toward the smog's.
        internal float HazeOf(Renderer renderer)
        {
            if (!tinted.TryGetValue(renderer, out var own)) return 0;
            var now = Color(renderer); float span = Mathf.Abs(definition.baseColor.r - own.r) + Mathf.Abs(definition.baseColor.g - own.g) + Mathf.Abs(definition.baseColor.b - own.b);
            return span < .001f ? 0 : (Mathf.Abs(now.r - own.r) + Mathf.Abs(now.g - own.g) + Mathf.Abs(now.b - own.b)) / span;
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
            bursting = true; Reveal(); Haze(0);
            transform.SetParent(stage, true);
            StartCoroutine(BurstOut());
        }

        IEnumerator BurstOut()
        {
            float fromOpacity = opacity, denseFrom = dense.color.a;   // the dense smog may be thinned (lit)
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
                SetAlpha(dense, denseFrom * Mathf.Clamp01(1 - p * 2.5f));   // the dense core thins first
                yield return null;
            }
            Destroy(gameObject);
        }

        void OnDestroy() { if (!bursting) { Reveal(); Haze(0); } }

        static void SetAlpha(SpriteRenderer renderer, float alpha) { var color = renderer.color; color.a = alpha; renderer.color = color; }
    }
}
