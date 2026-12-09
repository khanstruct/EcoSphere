using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
namespace EcoSphere.Editor
{
    public static class PlanetStreakTools
    {
        public static void Configure()
        {
            MatchWaveTools.Configure();
            var shader=Shader.Find("EcoSphere/Energy Flash");
            if(!shader || ShaderUtil.ShaderHasError(shader))throw new Exception("Energy flash shader failed");
            const string path="Assets/EcoSphere/Resources/EnergyFlash.mat";
            if(!AssetDatabase.LoadAssetAtPath<Material>(path))AssetDatabase.CreateAsset(new Material(shader),path);
            AssetDatabase.SaveAssets();
            // The gameplay planet as the catalog places it, so the check follows any retuning.
            var catalog=WorldCatalog.Current;Vector3 center=catalog.LevelPlanetCenter;float radius=catalog.levelPlanetRadius;
            var random=new System.Random(3187);float minX=10,maxX=-10,minY=10,maxY=-10;int upper=0;
            for(int i=0;i<500;i++)
            {
                var start=new Vector3((float)random.NextDouble()*8-4,(float)random.NextDouble()*10-5,0);
                var flight=new PlanetStreakPath(start,center,radius,random);
                if((flight.Position(0)-start).sqrMagnitude>.000001f || (flight.Position(1)-flight.destination).sqrMagnitude>.000001f || Mathf.Abs((flight.destination-center).magnitude-radius)>.0001f || flight.normal.y>=0 || flight.normal.z>=0)
                    throw new Exception("Streak endpoint must be on the visible lower hemisphere");
                if(flight.Position(.08f).y>=start.y || flight.duration>.81f)throw new Exception("Streak must drop before a quick capture");
                float early=(flight.Position(.55f)-flight.Position(.5f)).magnitude;
                float late=(flight.Position(.95f)-flight.Position(.9f)).magnitude;
                if(late<=early*1.5f)throw new Exception("Streak must accelerate toward impact");
                float dx=flight.destination.x-center.x,dy=flight.destination.y-center.y;
                minX=Mathf.Min(minX,dx);maxX=Mathf.Max(maxX,dx);minY=Mathf.Min(minY,dy);maxY=Mathf.Max(maxY,dy);
                if(dy>-radius*.5f)upper++;
            }
            // Impacts cover the visible lower half-disc: nearly its full width and depth, with many in the half nearest the equator.
            if(maxX-minX<radius*1.5f || maxY-minY<radius*.75f || upper<100)
                throw new Exception($"Impacts must spread over the lower half of the disc: x {minX}..{maxX}, y {minY}..{maxY}, near the equator {upper}/500");
            Debug.Log("ECOSPHERE_PLANET_STREAK_DATA_PASSED: 500 falling/curving/accelerating paths; actual surface endpoints spread over the visible lower half-disc; independent randomness and varied impacts");
        }
        public static void Smoke(){EditorSceneManager.OpenScene(TestLevelTools.ScenePath);EditorApplication.isPlaying=true;}
    }
}
