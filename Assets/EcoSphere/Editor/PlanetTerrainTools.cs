using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EcoSphere.Editor
{
    // Planet terrains (heightmaps). Every Art/Planets/<kind>-heightmap-<version>.png becomes terrain style "<kind>-<version>" with
    // material <kind>-planet-<version>.mat: a copy of the default terrain's material (the template, barren-planet-v1.mat) with that
    // heightmap, and <kind>-surface-<version>.png as its rock if one exists (else the template's rock). New worlds pick a terrain
    // by weight from their seed (PlanetVisualStyle.TerrainFor). Tune the template, then run Configure to copy the tuning to all.
    public static class PlanetTerrainTools
    {
        const string Folder="Assets/EcoSphere/Art/Planets/";
        static readonly Regex HeightmapName=new Regex(@"^(?<kind>[a-z]+)-heightmap-(?<version>v\d+)\.png$");
        static readonly string[] OwnTextures={"_HeightMap","_BaseMap"};
        static Material Template()
        {
            var style=PlanetVisualStyle.Current;var catalog=WorldCatalog.Current;
            var template=style.Terrain(catalog.defaultTerrainStyleId,null);
            return template ? template : throw new Exception("Planet terrains: the default terrain '"+catalog.defaultTerrainStyleId+"' has no material");
        }
        public static void Configure()
        {
            var style=PlanetVisualStyle.Current;var template=Template();
            foreach(var path in Directory.GetFiles(Folder,"*.png"))
            {
                var match=HeightmapName.Match(Path.GetFileName(path));if(!match.Success)continue;
                string kind=match.Groups["kind"].Value, version=match.Groups["version"].Value, id=kind+"-"+version;
                var heightmap=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+Path.GetFileName(path));
                var entry=style.terrains.Find(t=>t.id==id);
                var material=entry?.material ? entry.material : AssetDatabase.LoadAssetAtPath<Material>(Folder+kind+"-planet-"+version+".mat");
                if(material!=template)
                {
                    if(!material){material=new Material(template);AssetDatabase.CreateAsset(material,Folder+kind+"-planet-"+version+".mat");}
                    material.shader=template.shader;material.CopyPropertiesFromMaterial(template);
                    material.SetTexture("_HeightMap",heightmap);
                    var surface=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+kind+"-surface-"+version+".png");
                    material.SetTexture("_BaseMap",surface ? surface : template.GetTexture("_BaseMap"));
                    EditorUtility.SetDirty(material);
                }
                if(entry==null)style.terrains.Add(new PlanetTerrainStyle{id=id,material=material,weight=1});
                else entry.material=material;
            }
            EditorUtility.SetDirty(style);AssetDatabase.SaveAssets();
            Validate();
        }
        public static void Validate()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Planet terrains: "+message);}
            var style=PlanetVisualStyle.Current;var template=Template();var ids=new HashSet<string>();
            Expect(style.terrains.Exists(t=>t.weight>0),"no terrain can be picked for new worlds");
            foreach(var terrain in style.terrains)
            {
                Expect(!string.IsNullOrEmpty(terrain.id) && ids.Add(terrain.id),"terrain ids must be unique: "+terrain.id);
                var material=terrain.material;Expect(material && material.shader==template.shader,terrain.id+" needs a material with the planet shader");
                var height=material.GetTexture("_HeightMap");
                Expect(height && height.width==256 && height.height==128,terrain.id+" heightmap must be 256x128 (the shader's 1/256 slope step and the 256px rule)");
                Expect(height.wrapModeU==TextureWrapMode.Repeat && height.wrapModeV==TextureWrapMode.Clamp,terrain.id+" heightmap must wrap around and clamp at the poles");
                var importer=(TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(height));
                Expect(importer && !importer.sRGBTexture,terrain.id+" heightmap must be linear");
                ExpectSeamless(height,terrain.id+" heightmap");
                if(material.GetTexture("_BaseMap") is Texture2D rock)ExpectSeamless(rock,terrain.id+" rock");
                // Everything but the terrain's own textures must match the template, so tuning stays in one place.
                var shader=template.shader;
                for(int i=0;i<shader.GetPropertyCount();i++)
                {
                    string name=shader.GetPropertyName(i);
                    switch(shader.GetPropertyType(i))
                    {
                        case UnityEngine.Rendering.ShaderPropertyType.Texture:
                            if(Array.IndexOf(OwnTextures,name)<0)Expect(material.GetTexture(name)==template.GetTexture(name),terrain.id+" "+name+" differs from the template: run Configure");break;
                        case UnityEngine.Rendering.ShaderPropertyType.Color:
                        case UnityEngine.Rendering.ShaderPropertyType.Vector:
                            Expect(material.GetVector(name)==template.GetVector(name),terrain.id+" "+name+" differs from the template: run Configure");break;
                        default:
                            Expect(Mathf.Approximately(material.GetFloat(name),template.GetFloat(name)),terrain.id+" "+name+" differs from the template: run Configure");break;
                    }
                }
                // Sea level follows area: every terrain floods about the requested share of its surface.
                Expect(PlanetSurface.SeaLevelFor(material,.5f)>PlanetSurface.SeaLevelFor(material,.2f),terrain.id+" sea level must rise with water");
            }
            // New worlds pick by weight, deterministically from their seed.
            var counts=new Dictionary<string,int>();float total=0;foreach(var terrain in style.terrains)total+=terrain.weight;
            var random=new System.Random(7);const int Samples=6000;
            for(int i=0;i<Samples;i++)
            {
                int seed=random.Next();string id=style.TerrainFor(seed,"none");
                Expect(id==style.TerrainFor(seed,"none"),"the same seed must pick the same terrain");
                counts[id]=counts.TryGetValue(id,out int n) ? n+1 : 1;
            }
            var summary=new List<string>();
            foreach(var terrain in style.terrains)
            {
                counts.TryGetValue(terrain.id,out int n);float expected=terrain.weight/total;
                Expect(Mathf.Abs(n/(float)Samples-expected)<.03f,terrain.id+" picked "+n+" of "+Samples+", expected about "+expected.ToString("P0"));
                summary.Add(terrain.id+" "+(n/(float)Samples).ToString("P0"));
            }
            // Through real generation: new worlds record a listed terrain, and with several terrains the galaxy uses each of them.
            var profile=new PlayerProfile{universeSeed=4321};var used=new HashSet<string>();
            for(int number=1;number<=30;number++)
                foreach(var world in WorldGeneration.GetOrCreate(profile,WorldCatalog.Current,number).worlds)
                {
                    if(world==null)continue;
                    Expect(style.terrains.Exists(t=>t.id==world.terrainStyleId),"generated world "+world.id+" has unknown terrain "+world.terrainStyleId);
                    used.Add(world.terrainStyleId);
                }
            foreach(var terrain in style.terrains)if(terrain.weight>0)Expect(used.Contains(terrain.id),terrain.id+" never appears in 30 generated systems");
            Debug.Log("ECOSPHERE_PLANET_TERRAINS_PASSED: "+style.terrains.Count+" terrains match the template; picks "+string.Join(", ",summary));
        }
        // No column may stand out from its two neighbours (wrapping around) by more than SeamLimit levels of 255, averaged down
        // the column: the shader lights slopes, so a bright or dark column, or a step where the map wraps, shows as a line from
        // pole to pole. Natural cliffs stay under it; the zig-zag the source art carried at its wrap did not. Read from the file.
        const float SeamLimit=3;
        static void ExpectSeamless(Texture texture,string name)
        {
            var image=new Texture2D(2,2);
            try
            {
                if(!image.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(texture))))throw new Exception("Planet terrains: cannot read "+name);
                int w=image.width,h=image.height;var pixels=image.GetPixels32();
                float Value(int x,int y){var c=pixels[y*w+(x+w)%w];return (c.r+c.g+c.b)/3f;}
                for(int x=0;x<w;x++)
                {
                    float sum=0;for(int y=0;y<h;y++)sum+=Value(x,y)-(Value(x-1,y)+Value(x+1,y))*.5f;
                    float deviation=Mathf.Abs(sum/h);
                    if(deviation>SeamLimit)throw new Exception("Planet terrains: "+name+" column "+x+" stands out from its neighbours by "+deviation.ToString("0.0")+
                        " (more than "+SeamLimit+"), which draws a pole-to-pole line; rebuild the columns around it");
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(image);}
        }
        // -terrainSmoke: every terrain through the Results preview at several climates (Logs/planet-terrains.png).
        public static void Smoke(){Configure();EditorSceneManager.OpenScene(TestLevelTools.ScenePath);EditorApplication.isPlaying=true;}
    }
}
