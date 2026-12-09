using UnityEngine;
namespace EcoSphere
{
    // Smog: some spheres start hidden under churning cloud (SmogCover). A shot settling beside a covered sphere clears it;
    // covered spheres still match. A shot that makes no match and clears no smog lets one cloud spread to a neighbor (SmogRules).
    [CreateAssetMenu(menuName="EcoSphere/Smog Modifier")]
    public sealed class SmogModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;   // implemented by EcoSphereSmog
        [Min(1),Tooltip("Spheres covered at the start.")] public int minimumCovered=6,maximumCovered=9;
        [Header("Cloud cover")]
        public Sprite cloud;
        [Min(1),Tooltip("Cloud sprites stacked on each covered sphere.")] public int minimumClouds=4,maximumClouds=5;
        [Min(.5f),Tooltip("Each cloud's canvas width as a multiple of the sphere's diameter.")] public float cloudSize=1.5f;
        [Range(0,.6f),Tooltip("How far each cloud sits from the sphere's centre, as a fraction of its radius.")] public float cloudOffset=.18f;
        [Tooltip("The dense smog under the clouds, so the sphere is never seen through them.")] public Color baseColor=new Color(.5f,.58f,.33f,1);
        [Min(1),Tooltip("The dense smog's diameter as a multiple of the sphere's (its edge is soft beyond the sphere).")] public float baseSize=1.22f;
        [Header("Churning")]
        [Range(0,.5f),Tooltip("How far each cloud drifts back and forth, as a fraction of the sphere's radius.")] public float driftDistance=.14f;
        [Min(.5f),Tooltip("Seconds for one drift back and forth (each cloud picks its own within this range).")] public float minimumDriftPeriod=3,maximumDriftPeriod=5.5f;
        [Range(0,45),Tooltip("Degrees each cloud sways as it drifts.")] public float swayDegrees=10;
        [Header("Clearing and spreading")]
        [Range(0,3),Tooltip("How far the clouds burst outward when cleared, as a fraction of the sphere's radius.")] public float burstDistance=1.1f;
        [Min(.05f)] public float burstSeconds=.35f;
        [Min(.05f),Tooltip("Seconds for spreading smog to thicken over a sphere.")] public float spreadSeconds=.6f;
        [Tooltip("Played as smog spreads to a neighboring sphere.")] public AudioClip spreadSound;
        [Header("Revealed (Illuminate)")]
        [Min(1),Tooltip("While a covered sphere is revealed its clouds move behind it, grown by this much so they billow out around the sphere.")] public float revealedScale=1.3f;
        [Range(0,1),Tooltip("While revealed the sphere shows through a haze: its colours drawn this far toward the smog's, with the dense smog over it at this share of its opacity.")] public float revealedDensity=.35f;
        [Min(.05f),Tooltip("Seconds for the smog to move behind its sphere, or back in front.")] public float revealSeconds=.4f;

        public override void Validate()
        {
            base.Validate();
            if(!spreadSound || minimumCovered<1 || maximumCovered<minimumCovered || !cloud || minimumClouds<1 || maximumClouds<minimumClouds || cloudSize<.5f ||
                baseSize<1 || baseColor.a<1 || minimumDriftPeriod<.5f || maximumDriftPeriod<minimumDriftPeriod || burstSeconds<.05f || spreadSeconds<.05f)
                throw new System.InvalidOperationException("Invalid smog configuration: "+name);
        }
    }
}
