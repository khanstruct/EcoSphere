using UnityEngine;
namespace EcoSphere
{
    // Starfall: the rotating cluster is replaced by rows hanging from a ceiling (StarfallLayout). Rows waiting above fall in one
    // at a time every few shots; once none are left the ceiling itself descends. Clearing every sphere on screen brings all
    // waiting rows down at once. A sphere crossing the fail line ends the level. Implemented by EcoSphereStarfall.
    [CreateAssetMenu(menuName="EcoSphere/Starfall Modifier")]
    public sealed class StarfallModifierDefinition : WorldModifierDefinition
    {
        public override bool HasGameplay => true;
        public override int BoardSpheres => Columns * (visibleRows + waitingRows);
        [Header("Rows")]
        [Min(1),Tooltip("Rows on screen at the start.")] public int visibleRows=5;
        [Min(0),Tooltip("Rows waiting above, falling in one per descent.")] public int waitingRows=4;
        [Min(1),Tooltip("Shots between descents (lost shots count).")] public int shotsPerDescent=5;
        [Tooltip("A round passed without a shot (Orbit) brings everything down a row at once, and the countdown starts over.")]
        public bool descendsOnPassedRound=true;
        [Header("Placement (world units)")]
        [Tooltip("The ceiling's line while rows are still waiting above (under the temperature readout).")] public float ceilingTop=5.75f;
        [Tooltip("A sphere whose lower edge crosses this line ends the level.")] public float failLine=-4.1f;
        [Header("Motion")]
        [Min(.05f)] public float descendSeconds=.45f;
        [Min(.05f),Tooltip("Seconds for a falling row's spheres to streak into place.")] public float arrivalSeconds=.55f;
        [Min(0),Tooltip("How far above its slot each arriving sphere starts.")] public float arrivalHeight=3.5f;
        [Min(0),Tooltip("Random delay spread between a row's arriving spheres.")] public float arrivalStagger=.2f;
        [Header("Sound")]
        [Tooltip("Played each time everything moves down a row (a row falling in, or the ceiling itself descending).")] public AudioClip descendSound;
        [Header("Look")]
        public Color trailColor=new Color(1,.93f,.7f,.9f);
        public Color ceilingColor=new Color(1,.82f,.42f,.85f);
        public Color failLineColor=new Color(1,.3f,.25f,.35f);
        public Color countdownLit=new Color(1,.93f,.65f,1), countdownSpent=new Color(1,1,1,.18f);

        // As many columns as fit the playfield, with every other row shifted half a cell.
        public static int Columns => Mathf.FloorToInt((GameplayGeometry.PlayfieldWidth - GameplayGeometry.SphereRadius * 2 - GameplayGeometry.CellSpacing * .5f) / GameplayGeometry.CellSpacing) + 1;
        public static float RowHeight => GameplayGeometry.CellSpacing * .8660254f;

        public override void Validate()
        {
            base.Validate();
            if(!descendSound || visibleRows<1 || waitingRows<0 || shotsPerDescent<1 || failLine>=ceilingTop-RowHeight*(visibleRows+1) || descendSeconds<.05f || arrivalSeconds<.05f)
                throw new System.InvalidOperationException("Invalid Starfall configuration: "+name);
        }
    }
}
