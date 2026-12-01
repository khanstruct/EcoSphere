using UnityEngine;
namespace EcoSphere
{
    // One source for sphere size, grid spacing and the bounds used by gameplay and validation.
    public static class GameplayGeometry
    {
        public const float SphereScale=.96f; // 1.6 times the original .6 scale.
        public const float SphereRadius=.44f*SphereScale;
        public const float CellSpacing=.9f*SphereScale;
        public const int DefaultClusterRings=3;
        // Width of the playfield rectangle the camera fits to the safe area. The side walls sit on its edges, so on screens
        // whose width is the limit (most phones) the walls are the screen edges.
        public const float PlayfieldWidth=9.3f;
        public const float Left=-PlayfieldWidth*.5f,Right=PlayfieldWidth*.5f,Top=6.5f,Bottom=-5.9f;
        // The rectangle's vertical extent: the band above Top holds the title and status; the band below Bottom just the
        // cannon row (ammo chamber and power-up slots). Its shape follows from these, so trimming a band widens the fit.
        public const float FieldTop=8.2667f,FieldBottom=-6.6f;
        public const float PlayfieldHeight=FieldTop-FieldBottom;
        public const float PlayfieldAspect=PlayfieldWidth/PlayfieldHeight;
        public const float FieldCenterY=(FieldTop+FieldBottom)*.5f;
        // Mouse clicks above this (over the title band) never fire.
        public const float FireCeiling=7.8f;
        public static readonly Vector2 ClusterCenter=new Vector2(0,1.6f);
        // The cannon artwork's origin sits at CannonBase; the loaded sphere rests CannonBodyLift above it (at full scale).
        // Its pivot, size and aim limit are authored on AmmoChamberStyle.
        public static readonly Vector2 CannonBase=new Vector2(0,-5.45f);
        public const float CannonBodyLift=.57f*SphereScale;
        public static Vector2 ShotOrigin(Vector2 direction)=>AmmoChamberStyle.Current.ShotOrigin(direction);
        public static float MaxAimAngle=>AmmoChamberStyle.Current.maxAimAngle;
        // Horizontal clearance includes the entire fired sphere alongside the outermost sphere.
        public static int MaximumSafeRings=>Mathf.FloorToInt(Mathf.Min((Right-Left)*.5f-SphereRadius*3-.15f,
            Top-ClusterCenter.y-SphereRadius-.15f,ClusterCenter.y-Bottom-SphereRadius-.15f)/CellSpacing);
        public static int CellCount(int rings)=>3*rings*(rings+1);
    }
}
