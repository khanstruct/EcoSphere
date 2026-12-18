using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // Shows a sun type on a UI Image: the shared animated material tinted by the type's appearance,
    // or the type's static sprite when no animated material is configured.
    [RequireComponent(typeof(Image))]
    public sealed class SunView : MonoBehaviour
    {
        Material instance;
        public SunTypeDefinition Current { get; private set; }
        // A structure built around the star (a Dyson Sphere), drawn as bands by SunBands; null for none.
        public SunStructureDefinition Structure { get; private set; }

        public void Show(SunTypeDefinition sun, Material template, SunStructureDefinition structure = null)
        {
            if (sun == null) return;
            Current = sun; Structure = structure;
            var bands = GetComponent<SunBands>();
            if (structure != null) { if (!bands) bands = gameObject.AddComponent<SunBands>(); bands.Show(structure, sun); }
            else if (bands) Destroy(bands);
            var image = GetComponent<Image>();
            if (sun.sprite) image.sprite = sun.sprite;
            // Scaling keeps the layout's slot size; a scaled-up sun may overlap planets, so it never takes clicks.
            transform.localScale = Vector3.one * sun.displayScale;
            image.raycastTarget = false;
            if (!template) { image.material = null; return; }
            if (!instance || instance.shader != template.shader)
            {
                if (instance) Destroy(instance);
                instance = new Material(template) { name = template.name + " (" + sun.id + ")" };
            }
            sun.appearance.Apply(instance);
            image.material = instance;
            // Raised shapes that turn with the surface (the Brood World's spires), drawn around the image like a structure's bands.
            var shapes = GetComponent<SunSurfaceShapes>();
            if (sun.surfaceFeatures.HasShapes) { if (!shapes) shapes = gameObject.AddComponent<SunSurfaceShapes>(); shapes.Show(sun, instance); }
            else if (shapes) Destroy(shapes);
        }

        void OnDestroy() { if (instance) Destroy(instance); }
    }
}
