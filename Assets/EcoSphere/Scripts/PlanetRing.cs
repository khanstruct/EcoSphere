using UnityEngine;
namespace EcoSphere
{
    // A planetary ring around a globe, driven by the Ring stat (Dust), made more visible by RingVisibility (Gravity), and tinted by the Ring color trait (Dust, Ice, Fire, Plasma,
    // Sunlight). Shared by the live gameplay planet (PlanetSurface) and completed-world previews (SpherePreview), like PlanetMoons.
    // The ring is a flat quad wearing the grayscale ring art, tilted at a random angle from the world's seed (the same seed gives
    // the same ring in gameplay and previews). The tilt stays short of edge-on and the ring keeps that orientation to the viewer
    // while the globe spins underneath it, so it is always visible. It fades in slowly as the Ring stat grows.
    [DefaultExecutionOrder(100)]   // after PlanetSurface spins the globe, so the ring frame is reset last each frame
    public sealed class PlanetRing : MonoBehaviour
    {
        static readonly int ColorId=Shader.PropertyToID("_Color"),GlobeCenterId=Shader.PropertyToID("_GlobeCenter"),GlobeRadiusId=Shader.PropertyToID("_GlobeRadius");
        Renderer band;
        MaterialPropertyBlock properties;
        float target,shown;
        Color tint=Color.white;
        int? seed;
        internal Quaternion Orientation {get;set;}=Quaternion.identity;   // set directly only by smokes that need a known tilt
        internal float Opacity=>shown;
        internal float TargetOpacity=>target;
        internal Color Tint=>tint;
        internal Renderer Band=>band;

        public static PlanetRing Create(Transform globe)
        {
            var style=PlanetVisualStyle.Current;
            if(!style || !style.ringMaterial)return null;
            var root=new GameObject("Planet ring");root.layer=globe.gameObject.layer;root.transform.SetParent(globe,false);
            var ring=root.AddComponent<PlanetRing>();ring.properties=new MaterialPropertyBlock();
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);quad.name="Ring band";quad.layer=root.layer;
            Destroy(quad.GetComponent<Collider>());quad.transform.SetParent(root.transform,false);
            quad.transform.localScale=Vector3.one*style.ringSize;
            ring.band=quad.GetComponent<Renderer>();ring.band.sharedMaterial=style.ringMaterial;
            ring.band.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;ring.band.receiveShadows=false;ring.band.enabled=false;
            ring.Place();
            return ring;
        }
        // The ring's tilt and roll for a world seed: tilted ringTiltDegrees away from facing the camera (never edge-on), either
        // way up, and rolled within ringRollDegrees.
        public static Quaternion OrientationFor(int seed,PlanetVisualStyle style)
        {
            var random=new System.Random(seed^0x51a6c3);
            float tilt=Mathf.Lerp(style.ringTiltDegrees.x,style.ringTiltDegrees.y,(float)random.NextDouble())*(random.Next(2)==0 ? 1 : -1);
            float roll=Mathf.Lerp(style.ringRollDegrees.x,style.ringRollDegrees.y,(float)random.NextDouble());
            return Quaternion.Euler(0,0,roll)*Quaternion.Euler(tilt,0,0);
        }
        public void SetAppearance(PlanetStats stats,int featureSeed)
        {
            var style=PlanetVisualStyle.Current;if(!style)return;
            // Ring draws it; RingVisibility (Gravity) only strengthens a ring that is already there.
            target=Mathf.Clamp01(stats.Ring*(1+Mathf.Max(0,stats.RingVisibility)*style.ringVisibilityBoost)/style.ringFullAt)*style.ringOpacity;
            var applied=stats.AppliedTint(PlanetColorTrait.Ring);
            tint=Color.Lerp(Color.white,new Color(applied.r,applied.g,applied.b,1),applied.a);
            if(seed!=featureSeed){seed=featureSeed;Orientation=OrientationFor(featureSeed,style);}
        }
        // Completed-world previews show their ring fully faded in at once.
        public void Settle(){shown=target;Place();}
        // Outermost reach of the ring when it shows, in globe-local units (the globe's own radius is .5).
        internal float Extent
        {
            get
            {
                var style=PlanetVisualStyle.Current;
                return style && target>.001f ? Mathf.Max(.5f,.5f*style.ringSize*style.ringOuterFraction) : .5f;
            }
        }
        void LateUpdate()
        {
            var style=PlanetVisualStyle.Current;
            if(style)shown=Mathf.MoveTowards(shown,target,Time.deltaTime*style.ringOpacity/Mathf.Max(.01f,style.ringAppearSeconds));
            Place();
        }
        void Place()
        {
            transform.rotation=Orientation;   // held still in world space; the parent globe keeps spinning
            if(!band)return;
            band.enabled=shown>.001f;
            properties.SetColor(ColorId,new Color(tint.r,tint.g,tint.b,shown));
            // The globe's place and size, so the shader keeps the ring's depth no nearer than the globe's front (see Planet Ring):
            // whatever covers the planet (the cluster, an Eclipse) covers its ring too.
            var globe=transform.parent;
            if(globe){properties.SetVector(GlobeCenterId,globe.position);properties.SetFloat(GlobeRadiusId,.5f*globe.lossyScale.x);}
            band.SetPropertyBlock(properties);
        }
    }
}
