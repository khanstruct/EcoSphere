using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // A circle of a drone's body that shots bounce off, in fractions of the drone's width from its centre (it turns with the drone).
    [Serializable]
    public struct DroneHitCircle
    {
        public Vector2 offset;
        [Min(.01f)] public float radius;
        public DroneHitCircle(Vector2 offset,float radius){this.offset=offset;this.radius=radius;}
    }

    // Defense Grid: indestructible drones patrol the space between the cannon and the cluster. Each moves erratically (a random
    // distance, speed and direction), pauses for a random time, and now and then spins rapidly. Every shot bounces off a drone,
    // and a drone blocks beams (the Laser; later the Plasma Beam). In an Eclipse a red glow shows where each drone's eye is.
    // Drone: DefenseDrone. In play: EcoSphereDefenseGrid.
    [CreateAssetMenu(menuName="EcoSphere/Defense Grid Modifier")]
    public sealed class DefenseGridModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        [Min(1)] public int drones=1;
        [Header("Look")]
        public Sprite droneSprite;
        [Min(.5f),Tooltip("The drone's width in sphere diameters.")] public float widthInSpheres=2.4f;
        [Tooltip("The drone's body as circles shots bounce off (fractions of its width; turns with the drone).")]
        public List<DroneHitCircle> hitCircles=new List<DroneHitCircle>
        {
            new DroneHitCircle(Vector2.zero,.21f),new DroneHitCircle(new Vector2(-.385f,0),.1f),new DroneHitCircle(new Vector2(.385f,0),.1f),
        };
        [Header("Patrol area (world units)")]
        [Tooltip("The lowest the drone's centre goes: clear of the cannon.")] public float lowestY=-3.3f;
        [Tooltip("The highest the drone's centre goes when the cluster is small.")] public float highestY=.2f;
        [Min(0),Tooltip("Room kept between the drone and the cluster's lowest sphere.")] public float clusterGap=.35f;
        [Min(0),Tooltip("Room kept between the drone and the side walls.")] public float wallGap=.1f;
        [Header("Movement")]
        [Tooltip("Seconds paused between moves.")] public Vector2 pauseSeconds=new Vector2(.1f,2);
        [Tooltip("How far one move goes.")] public Vector2 moveDistance=new Vector2(.6f,3.5f);
        [Tooltip("How fast one move goes (units per second).")] public Vector2 moveSpeed=new Vector2(1.5f,7);
        [Range(0,1),Tooltip("Chance a pause starts with a rapid spin.")] public float spinChance=.25f;
        [Tooltip("Full turns in a spin.")] public Vector2Int spinTurns=new Vector2Int(2,4);
        [Tooltip("Seconds a spin lasts (under a second).")] public Vector2 spinSeconds=new Vector2(.45f,.85f);
        [Header("Hits")]
        [Min(0),Tooltip("How far a hit nudges the drone, away from the impact.")] public float nudgeDistance=.16f;
        [Min(.01f)] public float nudgeSeconds=.12f;
        [Header("Knocked aside by a beam (the Plasma Beam)")]
        [Min(0),Tooltip("How much farther than just clear of the beam the drone is knocked, as a multiple of the sphere's diameter.")] public float knockExtra=.75f;
        [Min(.05f),Tooltip("Seconds the drone slides aside, spinning as it goes.")] public float knockSeconds=.5f;
        [Min(1),Tooltip("Full turns it spins as it is knocked aside (fewer than a patrol spin's, and silent).")] public int knockTurns=1;
        [Header("Eclipse")]
        public Color eclipseGlow=new Color(1,.12f,.08f,.95f);
        [Min(.1f),Tooltip("The glow's width as a fraction of the drone's width.")] public float eclipseGlowSize=.55f;
        [Header("Sounds")]
        [Tooltip("Played as a drone sets off on a move.")] public AudioClip moveSound;
        [Tooltip("Played as a shot bounces off a drone.")] public AudioClip hitSound;
        [Tooltip("Played as a drone starts a spin.")] public AudioClip spinSound;

        public float Width=>widthInSpheres*GameplayGeometry.SphereRadius*2;

        public override void Validate()
        {
            base.Validate();
            if(drones<1 || !droneSprite || !moveSound || !hitSound || !spinSound || hitCircles.Count==0 || lowestY>=highestY || pauseSeconds.x<0 || pauseSeconds.y<pauseSeconds.x ||
               moveDistance.x<=0 || moveDistance.y<moveDistance.x || moveSpeed.x<=0 || moveSpeed.y<moveSpeed.x || spinTurns.x<1 || spinTurns.y<spinTurns.x ||
               spinSeconds.x<=0 || spinSeconds.y<spinSeconds.x || spinSeconds.y>=1 || knockTurns<1 || knockTurns>=spinTurns.x)
                throw new InvalidOperationException("Invalid Defense Grid configuration: "+name);
        }
    }
}
