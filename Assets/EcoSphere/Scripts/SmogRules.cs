using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Smog modifier's board rules (BoardRules.Smogged), independent of visuals.
    public static class SmogRules
    {
        // Smog can settle on any sphere except the core, an infested sphere or one already covered.
        public static bool CanCover(BoardRules board,Vector2Int cell)=>
            cell!=Vector2Int.zero && board.Cells.TryGetValue(cell,out int type) && SphereCatalog.Current.Get(type).role!=SphereRole.Core &&
            !board.Infested.Contains(cell) && !board.Smogged.Contains(cell);

        // The starting cover: a seeded count of eligible spheres, skipping any the caller keeps clear (e.g. natural spheres).
        public static void Populate(BoardRules board,int minimum,int maximum,int seed,Predicate<Vector2Int> keepClear=null)
        {
            board.Smogged.Clear();var candidates=new List<Vector2Int>();
            foreach(var cell in board.Cells.Keys)if(CanCover(board,cell) && (keepClear==null || !keepClear(cell)))candidates.Add(cell);
            candidates.Sort((a,b)=>a.x!=b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            var random=new System.Random(seed^0x5304);
            int count=Mathf.Min(candidates.Count,random.Next(minimum,maximum+1));
            for(int i=0;i<count;i++)
            {
                int index=random.Next(i,candidates.Count);var cell=candidates[index];candidates[index]=candidates[i];candidates[i]=cell;
                board.Smogged.Add(cell);
            }
        }

        // After a shot: no spread when it made a match or cleared smog. Otherwise one random cloud that has an uncovered
        // neighbor spreads to one random such neighbor. Returns false when nothing spreads.
        public static bool TrySpread(BoardRules board,System.Random random,bool matched,bool cleared,out Vector2Int from,out Vector2Int to)
        {
            from=to=default;
            if(matched || cleared)return false;
            var sources=new List<Vector2Int>();
            foreach(var cell in board.Smogged)if(Targets(board,cell).Count>0)sources.Add(cell);
            if(sources.Count==0)return false;
            sources.Sort((a,b)=>a.x!=b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            from=sources[random.Next(sources.Count)];
            var targets=Targets(board,from);to=targets[random.Next(targets.Count)];
            board.Smogged.Add(to);
            return true;
        }
        static List<Vector2Int> Targets(BoardRules board,Vector2Int cell)
        {
            var targets=new List<Vector2Int>();
            foreach(var direction in BoardRules.Directions)if(CanCover(board,cell+direction))targets.Add(cell+direction);
            return targets;
        }
    }
}
