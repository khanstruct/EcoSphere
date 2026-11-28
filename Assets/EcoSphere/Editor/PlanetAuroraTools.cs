using System;
using UnityEditor;
using UnityEngine;
namespace EcoSphere.Editor
{
    // The aurora material (additive polar rings) and checks on it and the Magnet profile that drives it.
    public static class PlanetAuroraTools
    {
        const string MaterialPath="Assets/EcoSphere/Art/Planets/planet-aurora.mat";
        const string CurtainMaskPath="Assets/EcoSphere/Art/Planets/aurora-curtain-mask-v1.png";
        const string DistortionMaskPath="Assets/EcoSphere/Art/Planets/aurora-distortion-mask-v1.png";
        // Grayscale data masks: linear, 256px max, with the wrap each one needs (curtains repeat around the ring only).
        static Texture2D ImportMask(string path,TextureWrapMode u,TextureWrapMode v)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing aurora mask "+path);
            importer.textureType=TextureImporterType.Default;importer.sRGBTexture=false;importer.alphaIsTransparency=false;
            importer.maxTextureSize=256;importer.mipmapEnabled=true;importer.wrapModeU=u;importer.wrapModeV=v;
            importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        public static void Configure()
        {
            var shader=Shader.Find("EcoSphere/Planet Aurora");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Planet aurora shader failed");
            var material=AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if(!material){material=new Material(shader){name="Planet aurora"};AssetDatabase.CreateAsset(material,MaterialPath);}
            material.shader=shader;
            material.SetTexture("_CurtainMask",ImportMask(CurtainMaskPath,TextureWrapMode.Repeat,TextureWrapMode.Clamp));
            material.SetTexture("_DistortionMask",ImportMask(DistortionMaskPath,TextureWrapMode.Repeat,TextureWrapMode.Repeat));
            EditorUtility.SetDirty(material);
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
            Expect(style.auroraMaterial.GetTexture("_CurtainMask") && style.auroraMaterial.GetTexture("_DistortionMask"),"the aurora material needs its curtain and distortion masks");
            foreach(var mask in new[]{style.auroraMaterial.GetTexture("_CurtainMask"),style.auroraMaterial.GetTexture("_DistortionMask")})Expect(mask.width<=256 && mask.height<=256,"aurora masks stay within 256px");
            var profile=PlanetStatCatalog.Current.elements.Find(x=>x.element==ElementId.Magnet);
            Expect(profile!=null && profile.effects.Exists(e=>e.stat==PlanetStat.Aurora && e.amount>0),"the Magnet element must raise the Aurora stat");
            Debug.Log("ECOSPHERE_PLANET_AURORA_DATA_PASSED: aurora shader material, shell, Magnet profile");
        }
    }
}
