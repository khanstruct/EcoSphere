using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Aurora curtains around the planet's magnetic poles, driven by the Aurora stat (Magnet): more Aurora makes them brighter
    // and lets the oval reach further toward the equator. Two shells (a lower one and a fainter, taller one) give the
    // curtains some height. Shared by the live gameplay planet (PlanetSurface) and completed-world previews (SpherePreview),
    // like PlanetClouds. The shells turn with the globe, since auroras follow the poles.
    public sealed class PlanetAurora : MonoBehaviour
    {
        static readonly int IntensityId=Shader.PropertyToID("_Intensity"),TimeId=Shader.PropertyToID("_AuroraTime"),
            ReachId=Shader.PropertyToID("_Reach"),LayerId=Shader.PropertyToID("_Layer");
        readonly List<Renderer> shells=new List<Renderer>();
        MaterialPropertyBlock properties;
        float time,reach;
        internal float Intensity {get;private set;}
        internal float Reach=>reach;
        internal int ShellCount=>shells.Count;

        public static PlanetAurora Create(Transform globe)
        {
            var style=PlanetVisualStyle.Current;
            if(!style || !style.auroraMaterial)return null;
            var root=new GameObject("Planet aurora");root.layer=globe.gameObject.layer;root.transform.SetParent(globe,false);
            var aurora=root.AddComponent<PlanetAurora>();aurora.properties=new MaterialPropertyBlock();
            float[] scales={style.auroraShellScale,style.auroraUpperShellScale};
            for(int layer=0;layer<scales.Length;layer++)
            {
                if(layer>0 && scales[layer]<=scales[0])continue;   // the upper shell is optional
                var go=GameObject.CreatePrimitive(PrimitiveType.Sphere);go.name=layer==0 ? "Aurora (lower)" : "Aurora (upper)";go.layer=root.layer;
                go.transform.SetParent(root.transform,false);go.transform.localScale=Vector3.one*scales[layer];
                Destroy(go.GetComponent<Collider>());
                var shell=go.GetComponent<Renderer>();shell.sharedMaterial=style.auroraMaterial;
                shell.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;shell.receiveShadows=false;shell.enabled=false;
                aurora.shells.Add(shell);
            }
            return aurora;
        }
        public void SetAppearance(PlanetStats stats)
        {
            var style=PlanetVisualStyle.Current;
            float aurora=Mathf.Clamp01(stats.Aurora);
            Intensity=aurora*style.auroraBrightness;reach=aurora;
            Apply();
        }
        void Update(){time+=Time.deltaTime;Apply();}   // scaled time: the curtains hold while paused
        void Apply()
        {
            for(int layer=0;layer<shells.Count;layer++)
            {
                var shell=shells[layer];shell.enabled=Intensity>.001f;
                properties.SetFloat(IntensityId,Intensity);properties.SetFloat(ReachId,reach);
                properties.SetFloat(LayerId,layer);properties.SetFloat(TimeId,time+layer*1.7f);
                shell.SetPropertyBlock(properties);
            }
        }
    }
}
