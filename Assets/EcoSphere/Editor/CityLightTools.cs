using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Imports the city light masks onto the planet terrain materials and seeds the city light stats, then checks the data path.
    public static class CityLightTools
    {
        public const string ScatteredMask="Assets/EcoSphere/Art/Planets/city-lights-mask-v1.png";
        public const string DenseMask="Assets/EcoSphere/Art/Planets/city-lights-dense-mask-v1.png";
        // The user authorized the city light masks above the 256 px limit, at full resolution (1774 x 887 art, 1080 at least).
        public const string MaskMarker="/city-lights-";
        public const int MaskMaxSize=2048;
        // How often the masks repeat around the globe (x) and pole to pole (y), on every terrain material. 2 x 2 keeps the cities large
        // while spreading them across the land; once (1 x 1) makes a few large clusters and shows the scattered mask's dot grid.
        public static readonly Vector4 MaskTiling=new Vector4(2,2,0,0);

        public static void Configure()
        {
            AssetDatabase.Refresh();
            foreach(var path in new[]{ScatteredMask,DenseMask})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(path) ?? throw new Exception("Missing city light mask "+path);
                // Linear grayscale data mask, tiled around the globe by the planet material.
                importer.textureType=TextureImporterType.Default;importer.sRGBTexture=false;importer.alphaSource=TextureImporterAlphaSource.None;
                importer.maxTextureSize=GameArtImportRules.MaxSize(path);importer.npotScale=TextureImporterNPOTScale.None;importer.mipmapEnabled=true;importer.wrapModeU=TextureWrapMode.Repeat;importer.wrapModeV=TextureWrapMode.Repeat;
                importer.textureCompression=TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach(var terrain in PlanetVisualStyle.Current.terrains)
            {
                // Load each mask right before assigning it and confirm the material kept it.
                foreach(var (property,path) in new[]{("_CityLightsDenseMask",DenseMask),("_CityLightsMask",ScatteredMask)})
                {
                    var mask=AssetDatabase.LoadAssetAtPath<Texture2D>(path);terrain.material.SetTexture(property,mask);
                    // The first assignment after a planet shader reimport can be dropped while the material reloads; assign again.
                    if(terrain.material.GetTexture(property)!=mask)terrain.material.SetTexture(property,mask);
                    if(terrain.material.GetTexture(property)!=mask)throw new Exception(terrain.id+": could not assign "+path);
                }
                terrain.material.SetVector("_CityLightsTiling",MaskTiling);
                EditorUtility.SetDirty(terrain.material);
            }
            var catalog=PlanetStatCatalog.Current;
            if(!catalog.responses.Exists(x=>x.stat==PlanetStat.CityLightIntensity))
                catalog.responses.Add(PlanetStatCatalog.DefaultResponses().Find(x=>x.stat==PlanetStat.CityLightIntensity));
            catalog.SeedCityLights();
            EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();
            PlanetColorTools.Configure();   // adds the CityLights color response and its Technology/Magic tints
            Validate();
        }

        public static void Validate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("City lights: "+message);}
            PlanetStats Sample(params (ElementId element,double points)[] parts)
            {
                var totals=new double[ElementComposition.Capacity];foreach(var part in parts)totals[(int)part.element]=part.points;
                return PlanetStatCalculator.Evaluate(totals);
            }
            foreach(var path in new[]{ScatteredMask,DenseMask})
            {
                var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Expect(texture && Mathf.Max(texture.width,texture.height)>=1080 && Mathf.Max(texture.width,texture.height)<=MaskMaxSize,path+" missing, or not at full resolution (1080 to "+MaskMaxSize+" px)");
                Expect(texture.wrapModeU==TextureWrapMode.Repeat && texture.wrapModeV==TextureWrapMode.Repeat,path+" must repeat on both axes (the material tiles it)");
            }
            foreach(var terrain in PlanetVisualStyle.Current.terrains)
                Expect(terrain.material.GetTexture("_CityLightsMask") && terrain.material.GetTexture("_CityLightsDenseMask") && terrain.material.GetVector("_CityLightsTiling")==MaskTiling,
                    terrain.id+" material lacks its city light masks or their tiling");
            var wild=Sample((ElementId.Water,500),(ElementId.Plant,500));
            Expect(wild[PlanetStat.Civilization]==0 && wild[PlanetStat.CityLightIntensity]==0,"a world without civilization must have no lights");
            var human=Sample((ElementId.Water,500),(ElementId.Human,500));var city=Sample((ElementId.Water,500),(ElementId.City,500));
            var tech=Sample((ElementId.Water,500),(ElementId.City,250),(ElementId.Technology,250));
            Expect(human[PlanetStat.Civilization]>0 && city[PlanetStat.Civilization]>human[PlanetStat.Civilization],"City must spread settlements further than Human");
            Expect(tech[PlanetStat.CityLightIntensity]>city[PlanetStat.CityLightIntensity],"Technology must brighten the lights");
            Expect(city[PlanetColorTrait.CityLights].a==0,"plain cities must keep the default warm light color");
            var sprawl=Sample((ElementId.Water,500),(ElementId.Civilization,500));var advanced=Sample((ElementId.Water,500),(ElementId.Civilization,250),(ElementId.Technology,250));
            Expect(sprawl[PlanetStat.Civilization]>human[PlanetStat.Civilization] && sprawl[PlanetStat.CityLightIntensity]==0 && human[PlanetStat.CityLightIntensity]==0,"Civilization must spread lights without brightening them");
            Expect(advanced[PlanetStat.CityLightIntensity]>0,"Technology must brighten a civilization's lights");
            var magic=Sample((ElementId.City,500),(ElementId.Magic,500));
            Expect(magic[PlanetColorTrait.CityLights].a>0 && magic[PlanetColorTrait.CityLights].b>magic[PlanetColorTrait.CityLights].g,"Magic must tint the lights violet");
            var restored=JsonUtility.FromJson<PlanetStats>(JsonUtility.ToJson(magic));
            Expect(restored[PlanetStat.CityLightIntensity]==magic[PlanetStat.CityLightIntensity] && restored[PlanetColorTrait.CityLights]==magic[PlanetColorTrait.CityLights],"snapshot lost city light settings");
            Expect(!ShaderUtil.ShaderHasError(Shader.Find("EcoSphere/Barren Planet")),"planet shader failed to compile");
            Debug.Log("ECOSPHERE_CITY_LIGHT_DATA_PASSED: full-resolution masks on every terrain material, none without civilization, Human < City coverage, Technology brightness, default warm color, Magic violet, snapshots, shader");
        }

        public static void Smoke(){Configure();EditorSceneManager.OpenScene(TestLevelTools.ScenePath);EditorApplication.isPlaying=true;}
    }
}
