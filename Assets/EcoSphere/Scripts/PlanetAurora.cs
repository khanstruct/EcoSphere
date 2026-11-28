using UnityEngine;
namespace EcoSphere
{
    // Glowing polar rings driven by the Aurora stat (Magnet). Shared by the live gameplay planet (PlanetSurface) and
    // completed-world previews (SpherePreview), like PlanetClouds. Turns with the globe, since auroras follow the poles.
    public sealed class PlanetAurora : MonoBehaviour
    {
        static readonly int IntensityId=Shader.PropertyToID("_Intensity"),TimeId=Shader.PropertyToID("_AuroraTime");
        Renderer shell;
        MaterialPropertyBlock properties;
        float time;
        internal float Intensity {get;private set;}
        public static PlanetAurora Create(Transform globe)
        {
            var style=PlanetVisualStyle.Current;
            if(!style || !style.auroraMaterial)return null;
            var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name="Planet aurora";go.layer=globe.gameObject.layer;
            go.transform.SetParent(globe,false);go.transform.localScale=Vector3.one*style.auroraShellScale;
            Destroy(go.GetComponent<Collider>());
            var aurora=go.AddComponent<PlanetAurora>();aurora.shell=go.GetComponent<Renderer>();
            aurora.shell.sharedMaterial=style.auroraMaterial;aurora.shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            aurora.shell.receiveShadows=false;aurora.properties=new MaterialPropertyBlock();aurora.shell.enabled=false;
            return aurora;
        }
        public void SetAppearance(PlanetStats stats)
        {
            Intensity=stats.Aurora*PlanetVisualStyle.Current.auroraBrightness;
            shell.enabled=Intensity>.001f;
            properties.SetFloat(IntensityId,Intensity);shell.SetPropertyBlock(properties);
        }
        void Update()
        {
            time+=Time.deltaTime;   // scaled time: the shimmer holds while paused
            properties.SetFloat(TimeId,time);shell.SetPropertyBlock(properties);
        }
    }
}
