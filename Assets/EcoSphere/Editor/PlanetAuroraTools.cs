using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The aurora material (additive polar rings) and checks on it and the Magnet profile that drives it.
    public static class PlanetAuroraTools
    {
        const string MaterialPath="Assets/EcoSphere/Art/Planets/planet-aurora.mat";
        public static void Configure()
        {
            var shader=Shader.Find("EcoSphere/Planet Aurora");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Planet aurora shader failed");
            var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(!material){material=new Material(shader){name="Planet aurora"};AssetDatabase.CreateAsset(material,MaterialPath);}
            material.shader=shader;EditorUtility.SetDirty(material);
            var style=PlanetVisualStyle.Current;style.auroraMaterial=material;EditorUtility.SetDirty(style);
            AssetDatabase.SaveAssets();
            Validate();
        }
        public static void Validate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Planet aurora: "+message);}
            var style=PlanetVisualStyle.Current;
            Expect(style.auroraMaterial && style.auroraMaterial.shader.name=="EcoSphere/Planet Aurora","the aurora material must use the aurora shader");
            Expect(style.auroraShellScale>1 && style.auroraBrightness>0,"the aurora must sit just above the planet and glow");
            var profile=PlanetStatCatalog.Current.elements.Find(x=>x.element==ElementId.Magnet);
            Expect(profile!=null && profile.effects.Exists(e=>e.stat==PlanetStat.Aurora && e.amount>0),"the Magnet element must raise the Aurora stat");
            Debug.Log("ECOSPHERE_PLANET_AURORA_DATA_PASSED: aurora shader material, shell, Magnet profile");
        }
    }
}
