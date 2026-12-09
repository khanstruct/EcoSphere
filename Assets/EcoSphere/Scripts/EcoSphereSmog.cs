using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Smog modifier in play (rules: SmogRules; look: SmogCover).
    public sealed partial class EcoSpherePrototype
    {
        SmogModifierDefinition smog;
        readonly Dictionary<Vector2Int,SmogCover> smogCovers=new Dictionary<Vector2Int,SmogCover>();
        System.Random smogRandom;
        const int SmogOrder=60;   // above sphere icons and overlays, below aliens
        internal (Vector2Int from,Vector2Int to)? LastSmogSpread {get;private set;}
        internal int SmogBursts {get;private set;}

        void ApplySmog()
        {
            if(preparedWorld==null)return;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is SmogModifierDefinition definition)smog=definition;
            if(!smog)return;
            smog.Validate();smogRandom=new System.Random(preparedWorld.seed^0x50c);
            // Natural spheres stay clear: the level opens by showing them.
            SmogRules.Populate(board,smog.minimumCovered,smog.maximumCovered,preparedWorld.seed,cell=>IsNaturalPlacement(cell,board.Cells[cell]));
            foreach(var cell in board.Smogged)CoverWithSmog(cell,false);
        }
        void CoverWithSmog(Vector2Int cell,bool thicken)=>smogCovers[cell]=SmogCover.Create(visuals[cell].transform,smog,Radius,view,SmogOrder,thicken);
        // Every frame: while a lasting Event reveals smog (Illuminate) each covered sphere shows, its smog drawn behind it.
        internal bool SmogRevealed=>LastingWith(powerup=>powerup.revealsSmog);
        void SyncSmogLight()
        {
            if(smogCovers.Count==0)return;
            bool lit=SmogRevealed;
            foreach(var cover in smogCovers.Values)if(cover)cover.Lit=lit;
        }

        // A shot settling beside covered spheres clears them; true when it cleared any (then the smog doesn't spread this shot).
        bool ClearAdjacentSmog(Vector2Int attached)
        {
            bool cleared=false;
            foreach(var direction in BoardRules.Directions)if(board.Smogged.Contains(attached+direction)){ReleaseSmog(attached+direction);cleared=true;}
            return cleared;
        }
        // The cell's smog bursts away (cleared, or its sphere is leaving the board).
        void ReleaseSmog(Vector2Int cell)
        {
            if(!board.Smogged.Remove(cell))return;
            if(smogCovers.TryGetValue(cell,out var cover)){smogCovers.Remove(cell);if(cover){cover.Burst(transform);SmogBursts++;}}
        }
        void SpreadSmog(bool matched,bool cleared)
        {
            LastSmogSpread=null;
            if(!smog || LevelFrozen || !SmogRules.TrySpread(board,smogRandom,matched,cleared,out var from,out var to))return;
            CoverWithSmog(to,true);LastSmogSpread=(from,to);
            if(levelAudio)levelAudio.PlayEffect(smog.spreadSound);
        }
        void ClearSmogForTest()
        {
            foreach(var cover in smogCovers.Values)if(cover)Destroy(cover.gameObject);
            smogCovers.Clear();board.Smogged.Clear();
        }
    }
}
