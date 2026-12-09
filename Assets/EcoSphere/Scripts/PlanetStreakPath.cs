using System;
using UnityEngine;
namespace EcoSphere
{
    // Visual-only randomness is independent of the board and ammo generators.
    public readonly struct PlanetStreakPath
    {
        // Impacts land anywhere on the lower half of the disc as the camera sees it, spread evenly by screen area, and are
        // lifted onto the camera-facing side of the globe. They keep off the rim, where a flash would sit edge-on, and just
        // below the equator, which is the top wall.
        public const float RimLimit=.9f,EquatorClearance=.06f;
        public readonly Vector3 start,firstControl,secondControl,destination,normal;
        public readonly float duration;
        public PlanetStreakPath(Vector3 start,Vector3 center,float radius,System.Random random)
        {
            float Between(float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
            this.start=start;
            float x,y;
            do{x=Between(-RimLimit,RimLimit);y=Between(-RimLimit,-EquatorClearance);}while(x*x+y*y>RimLimit*RimLimit);
            normal=new Vector3(x,y,-Mathf.Sqrt(1-x*x-y*y));
            destination=center+normal*radius;
            float side=Between(-.8f,.8f),drop=Between(.85f,1.35f);
            firstControl=start+new Vector3(side,-drop,0);
            secondControl=start+new Vector3(side*1.8f,-drop*1.4f,0);
            duration=Between(.68f,.8f);
        }
        public Vector3 Position(float progress)
        {
            float t=Mathf.Clamp01(progress),s=1-t;
            return s*s*s*start+3*s*s*t*firstControl+3*s*t*t*secondControl+t*t*t*destination;
        }
    }
}
