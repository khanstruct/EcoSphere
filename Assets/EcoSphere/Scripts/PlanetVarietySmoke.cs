using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace EcoSphere
{
    // Random full loadouts of element spheres, turned into element totals through the gameplay ledger. Shared by
    // PlanetVarietyTools.Validate (the spread of planet types) and PlanetVarietySmoke (Results previews of sample worlds).
    public static class PlanetVariety
    {
        public const int LoadoutSize=6;
        public static List<SphereDefinition> ElementSpheres()
        {
            var result=new List<SphereDefinition>();
            foreach(var sphere in SphereCatalog.Current.spheres)
                if(sphere && sphere.role==SphereRole.Element && sphere.Contributes && sphere.TotalContributionUnits>0)result.Add(sphere);
            return result;
        }
        // One world: LoadoutSize distinct spheres, each earning a share of a level total, through ElementLedger like gameplay.
        public static (List<SphereDefinition> loadout,double[] totals) Sample(System.Random random,List<SphereDefinition> spheres,double minimumTotal=800,double maximumTotal=3000)
        {
            var pool=new List<SphereDefinition>(spheres);var loadout=new List<SphereDefinition>();
            for(int i=0;i<LoadoutSize && pool.Count>0;i++){int pick=random.Next(pool.Count);loadout.Add(pool[pick]);pool.RemoveAt(pick);}
            double total=minimumTotal+random.NextDouble()*(maximumTotal-minimumTotal);
            var weights=new double[loadout.Count];double weightSum=0;
            for(int i=0;i<weights.Length;i++){weights[i]=.6+.8*random.NextDouble();weightSum+=weights[i];}
            var ledger=new ElementLedger(new double[ElementComposition.Capacity]);
            for(int i=0;i<loadout.Count;i++)ledger.Add(loadout[i],total*weights[i]/weightSum);
            return (loadout,ledger.Totals);
        }
        // A coarse planet type: climate plus water, and lush when vegetation shows.
        public static string Archetype(PlanetStats stats)
        {
            string climate=stats.IceCoverage>.5f ? "frozen" : stats.TemperatureFahrenheit>110 ? "hot" : stats.IceCoverage>.15f ? "cold" : stats.TemperatureFahrenheit>80 ? "warm" : "temperate";
            string water=stats.LiquidWater>.5f ? "ocean" : stats.LiquidWater>.15f || stats.SurfaceWater>.15f ? "wet" : "dry";
            if(stats.IceCoverage>.5f)water=stats.SurfaceWater>.15f ? "ice" : "dry";
            return climate+" "+water+(stats.VegetationPotential>.25f ? " lush" : "");
        }
        // Copies a preview's render (premultiplied, like UI/Planet Preview expects) into a grid cell over a dark sky; returns the raw capture.
        public static Texture2D Blit(SpherePreview preview,Texture2D grid,int x,int y,int cell)
        {
            var source=preview.PreviewCamera.targetTexture;var previous=RenderTexture.active;RenderTexture.active=source;
            var pixels=new Texture2D(source.width,source.height,TextureFormat.RGBA32,false);pixels.ReadPixels(new Rect(0,0,source.width,source.height),0,0);pixels.Apply();RenderTexture.active=previous;
            for(int py=0;py<cell;py++)for(int px=0;px<cell;px++)
            {
                var c=pixels.GetPixelBilinear((px+.5f)/cell,(py+.5f)/cell);
                grid.SetPixel(x+px,y+py,new Color(.04f,.05f,.09f,1)*(1-c.a)+new Color(c.r,c.g,c.b,0)+new Color(0,0,0,c.a));
            }
            return pixels;
        }
        public static string Describe(PlanetStats stats)
        {
            var parts=new List<string>{Mathf.RoundToInt(stats.TemperatureFahrenheit)+"F",Archetype(stats)};
            if(stats.Aurora>.05f)parts.Add("aurora");if(stats.RainbowPotential>.03f)parts.Add("rainbow");if(stats.Moons>=.1f)parts.Add("moon");
            if(stats[PlanetStat.Civilization]>.1f)parts.Add("lights");if(stats.Magma>.1f)parts.Add("lava");
            foreach(PlanetColorTrait trait in Enum.GetValues(typeof(PlanetColorTrait)))if(stats[trait].a>.12f)parts.Add(trait+" tint");
            return string.Join(", ",parts);
        }
    }

    // Run with PlanetVarietyTools.Smoke and -planetVarietySmoke [-varietyTag name]. Sixteen random six-sphere loadouts go through the
    // gameplay ledger, the live planet (sea level), completion (the first one through GameServices.Progress.Complete) and the
    // Results preview (SpherePreview.ConfigurePlanet). Writes a 4x4 grid to Logs/planet-variety-<tag>.png and logs each world.
    public sealed class PlanetVarietySmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-planetVarietySmoke"))new GameObject("Planet variety checks").AddComponent<PlanetVarietySmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Planet variety: "+message);}
        const int Columns=4, Count=16, Cell=256;
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();if(game)game.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var surface=FindAnyObjectByType<PlanetSurface>();Expect(surface,"the gameplay scene has no planet");
            var material=surface.GetComponent<Renderer>().sharedMaterial;
            var spheres=PlanetVariety.ElementSpheres();Expect(spheres.Count>=PlanetVariety.LoadoutSize,"too few element spheres");
            var random=new System.Random(20261208);
            var grid=new Texture2D(Columns*Cell,Count/Columns*Cell,TextureFormat.RGBA32,false);
            var types=new HashSet<string>();var log=new List<string>();
            for(int i=0;i<Count;i++)
            {
                var (loadout,totals)=PlanetVariety.Sample(random,spheres);
                surface.ApplyComposition(totals);   // the live planet's evaluation and sea level for this water amount
                CompletedWorld world;
                if(i==0)world=GameServices.Progress.Complete(8,0,surface.TargetSeaLevel,0,null,totals).world;   // the real completion path
                else{world=new CompletedWorld{seaLevel=surface.TargetSeaLevel,terrainSeed=1000+i*7919};world.SetStats(PlanetStatCalculator.Evaluate(totals));}
                var saved=JsonUtility.FromJson<CompletedWorld>(JsonUtility.ToJson(world));
                var ui=new GameObject("Variety preview "+i,typeof(RectTransform),typeof(UnityEngine.UI.RawImage));var preview=ui.AddComponent<SpherePreview>();
                preview.ConfigurePlanet(saved,material,0);
                yield return null;yield return null;preview.PreviewCamera.Render();
                var block=new MaterialPropertyBlock();preview.BodyRenderer.GetPropertyBlock(block);
                Expect(Mathf.Approximately(block.GetFloat("_Temperature"),saved.planetStats.Temperature),"the preview lost the saved temperature");
                var pixels=PlanetVariety.Blit(preview,grid,i%Columns*Cell,(Count/Columns-1-i/Columns)*Cell,Cell);
                if(LaunchFlags.Has("-varietyRaw"))File.WriteAllBytes(Path.Combine(Application.dataPath,$"../Logs/planet-variety-raw-{i+1}.png"),pixels.EncodeToPNG());
                Destroy(pixels);Destroy(ui);
                var names=new List<string>();foreach(var sphere in loadout)names.Add(sphere.displayName);
                types.Add(PlanetVariety.Archetype(saved.planetStats));
                var st=saved.planetStats;log.Add($"{i+1,2}. {string.Join(" + ",names)} -> {PlanetVariety.Describe(st)} [atmosphere {st.AtmosphereDensity:0.00} width {st.atmosphereWidth:0.000} color {st.atmosphereColor}; clouds {st[PlanetStat.CloudCover]:0.00}/{st[PlanetStat.CloudThickness]:0.00}/{st[PlanetStat.CloudDarkness]:0.00}]");
            }
            grid.Apply();string tag=LaunchFlags.Value("-varietyTag") ?? "after";
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/planet-variety-"+tag+".png"),grid.EncodeToPNG());Destroy(grid);
            Debug.Log("ECOSPHERE_PLANET_VARIETY_WORLDS ("+tag+")\n"+string.Join("\n",log));
            Debug.Log($"ECOSPHERE_PLANET_VARIETY_SMOKE_PASSED: {Count} loadouts through ledger, live planet, completion and Results preview; {types.Count} planet types");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }

    // Run with PlanetVarietyTools.Smoke and -iceStripSmoke. One world with seas and mountains (a real composition) rendered through
    // the Results preview at rising freezing amounts, two terrain seeds per row: Logs/planet-ice-strip.png.
    public sealed class IceStripSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-iceStripSmoke"))new GameObject("Ice strip").AddComponent<IceStripSmoke>();}
        static readonly float[] Amounts={0,.08f,.18f,.3f,.45f,.6f,.75f,.9f,1};
        const int Cell=256;
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();if(game)game.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var surface=FindAnyObjectByType<PlanetSurface>();var material=surface.GetComponent<Renderer>().sharedMaterial;
            var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Water]=140;totals[(int)ElementId.Stone]=460;totals[(int)ElementId.Life]=200;totals[(int)ElementId.Sound]=200;
            surface.ApplyComposition(totals);
            var basis=PlanetStatCalculator.Evaluate(totals);
            int[] seeds={11,4242};
            var grid=new Texture2D(Amounts.Length*Cell,seeds.Length*Cell,TextureFormat.RGBA32,false);
            for(int row=0;row<seeds.Length;row++)for(int i=0;i<Amounts.Length;i++)
            {
                var world=new CompletedWorld{seaLevel=surface.TargetSeaLevel,terrainSeed=seeds[row],rotation=row*140};
                var stats=basis.Copy();
                stats[PlanetStat.Temperature]=Amounts[i]<=0 ? 0 : stats.freezingStartsAt+Amounts[i]*(stats.fullyFrozenAt-stats.freezingStartsAt);
                world.SetStats(stats);
                var ui=new GameObject("Ice preview",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));var preview=ui.AddComponent<SpherePreview>();
                preview.ConfigurePlanet(world,material,0);
                yield return null;yield return null;preview.PreviewCamera.Render();
                Destroy(PlanetVariety.Blit(preview,grid,i*Cell,(seeds.Length-1-row)*Cell,Cell));Destroy(ui);
            }
            grid.Apply();File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/planet-ice-strip.png"),grid.EncodeToPNG());Destroy(grid);
            Debug.Log("ECOSPHERE_ICE_STRIP_PASSED: freezing amounts "+string.Join(", ",Amounts));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }

    // Run with PlanetTerrainTools.Smoke and -terrainSmoke. Each terrain style (one row) through the Results preview with the same
    // climates (columns), each with the sea level completion would save for that terrain: Logs/planet-terrains.png.
    public sealed class TerrainSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-terrainSmoke"))new GameObject("Terrain checks").AddComponent<TerrainSmoke>();}
        static void Expect(bool value,string message){if(!value)throw new Exception("Planet terrains: "+message);}
        const int Cell=256;
        static PlanetStats Climate((ElementId element,double amount)[] parts,float freezing)
        {
            var totals=new double[ElementComposition.Capacity];foreach(var part in parts)totals[(int)part.element]+=part.amount;
            var stats=PlanetStatCalculator.Evaluate(totals);
            if(freezing>0)stats[PlanetStat.Temperature]=stats.freezingStartsAt+freezing*(stats.fullyFrozenAt-stats.freezingStartsAt);
            return stats;
        }
        IEnumerator Start()
        {
            yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();if(game)game.enabled=false;
            foreach(var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))canvas.enabled=false;
            var fallback=FindAnyObjectByType<PlanetSurface>().GetComponent<Renderer>().sharedMaterial;
            var temperate=new[]{(ElementId.Water,140d),(ElementId.Stone,460d),(ElementId.Life,200d),(ElementId.Sound,200d)};
            var climates=new[]{
                Climate(new[]{(ElementId.Stone,600d),(ElementId.Sand,250d),(ElementId.Sound,150d)},0),
                Climate(temperate,0),
                Climate(new[]{(ElementId.Water,300d),(ElementId.Plant,250d),(ElementId.Stone,250d),(ElementId.Sound,200d)},0),
                Climate(temperate,.3f),
                Climate(temperate,.7f)};
            var style=PlanetVisualStyle.Current;var terrains=style.terrains;
            var grid=new Texture2D(climates.Length*Cell,terrains.Count*Cell,TextureFormat.RGBA32,false);var log=new List<string>();
            for(int row=0;row<terrains.Count;row++)
            {
                var terrain=terrains[row];var levels=new List<string>();
                for(int column=0;column<climates.Length;column++)
                {
                    var stats=climates[column];
                    var world=new CompletedWorld{terrainStyleId=terrain.id,terrainSeed=17,seaLevel=PlanetSurface.SeaLevelFor(terrain.material,stats.SurfaceWater)};
                    world.SetStats(stats);levels.Add(world.seaLevel.ToString("0.00"));
                    var ui=new GameObject("Terrain preview",typeof(RectTransform),typeof(UnityEngine.UI.RawImage));var preview=ui.AddComponent<SpherePreview>();
                    preview.ConfigurePlanet(world,fallback,0);
                    Expect(preview.surfaceMaterial==terrain.material,terrain.id+": the preview must draw the world's own terrain");
                    yield return null;yield return null;preview.PreviewCamera.Render();
                    Destroy(PlanetVariety.Blit(preview,grid,column*Cell,(terrains.Count-1-row)*Cell,Cell));Destroy(ui);
                }
                log.Add(terrain.id+" sea levels "+string.Join(" / ",levels));
            }
            grid.Apply();File.WriteAllBytes(Path.Combine(Application.dataPath,"../Logs/planet-terrains.png"),grid.EncodeToPNG());Destroy(grid);
            Debug.Log("ECOSPHERE_TERRAIN_SMOKE_PASSED: "+string.Join("; ",log));
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
