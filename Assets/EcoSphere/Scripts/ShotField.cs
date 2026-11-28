using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Board spheres that bend shots in flight (SphereDefinition.fieldStrength: positive pulls like Gravity, negative pushes
    // like Magnet). Every source adds its own pull, so larger groups bend harder. Shared by the live projectile and the aim
    // guide so the guide shows the path the shot will actually take. Shots keep their speed; only their direction turns.
    public sealed class ShotField
    {
        // Fine enough that a curve looks smooth and a fast shot can't skip a field.
        public const float StepLength=.1f;
        readonly struct Source
        {
            public readonly Vector2 Position;public readonly float Turn,Range;
            public Source(Vector2 position,float turn,float range){Position=position;Turn=turn;Range=range;}
        }
        readonly List<Source> sources=new List<Source>();
        public bool IsEmpty=>sources.Count==0;
        public int Count=>sources.Count;

        public void Clear()=>sources.Clear();
        // strength: SphereDefinition.fieldStrength, the turn rate (1/radius of the curve, in sphere diameters) at the source's surface.
        // range: in sphere diameters. diameter: the board's sphere diameter in world units.
        public void Add(Vector2 position,float strength,float range,float diameter)
        {
            if(strength==0 || range<=0)return;
            sources.Add(new Source(position,strength/diameter,range*diameter));
        }

        // Turn rate (radians per world unit travelled) toward (+) or away from (-) the sources, as a vector.
        public Vector2 Curvature(Vector2 at)
        {
            Vector2 total=Vector2.zero;
            foreach(var source in sources)
            {
                Vector2 offset=source.Position-at;float distance=offset.magnitude;
                if(distance<.0001f || distance>=source.Range)continue;
                float falloff=1-distance/source.Range;
                total+=offset/distance*(source.Turn*falloff*falloff);
            }
            return total;
        }

        // Turns `direction` for a step of `length`: only the part of the pull across the path bends it.
        public Vector2 Bend(Vector2 direction,Vector2 position,float length)
        {
            if(IsEmpty)return direction;
            var pull=Curvature(position);
            var across=pull-Vector2.Dot(pull,direction)*direction;
            var bent=(direction+across*length).normalized;
            return bent.sqrMagnitude>.5f ? bent : direction;
        }
    }
}
