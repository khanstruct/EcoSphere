using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Chaos shuffle on board data. Whatever rides on a sphere (BoardRules.SphereMarks: an alien, smog, frost) moves with it; the occupied cells stay the
    // same, so nothing is cut off and nothing matches.
    public static class ChaosRules
    {
        // The spheres a shuffle moves: everything held by the board's anchor (the core's neighbours, or Starfall's ceiling).
        // Freed spheres floating on their own (e.g. a Moon) and anything hanging on them stay where they are.
        public static HashSet<Vector2Int> Shufflable(BoardRules board)
        {
            var cells=new HashSet<Vector2Int>(board.Cells.Keys);
            cells.ExceptWith(board.Disconnected());cells.Remove(Vector2Int.zero);
            return cells;
        }

        // Shuffles the spheres in `cells` among those cells. Returns where each sphere went (from -> to; some may stay). A sphere
        // `keepOffCore` picks out (a natural sphere) never lands touching the core (NaturalOccurrence.TouchesCore): it trades its
        // landing cell with a sphere free to go there. One always exists while every such sphere starts clear of the core.
        public static Dictionary<Vector2Int,Vector2Int> Shuffle(BoardRules board,IEnumerable<Vector2Int> cells,System.Random random,System.Predicate<Vector2Int> keepOffCore=null)
        {
            var from=new List<Vector2Int>(cells);
            from.Sort((a,b)=>a.y!=b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));   // a fixed order, so a seed always shuffles alike
            var to=new List<Vector2Int>(from);
            for(int i=to.Count-1;i>0;i--){int j=random.Next(i+1);(to[i],to[j])=(to[j],to[i]);}
            if(keepOffCore!=null)
                for(int i=0;i<from.Count;i++)
                {
                    if(!keepOffCore(from[i]) || !NaturalOccurrence.TouchesCore(to[i]))continue;
                    var partners=new List<int>();
                    for(int j=0;j<from.Count;j++)if(!keepOffCore(from[j]) && !NaturalOccurrence.TouchesCore(to[j]))partners.Add(j);
                    if(partners.Count==0)throw new System.InvalidOperationException("Chaos: no cell clear of the core for the sphere at "+from[i]);
                    int k=partners[random.Next(partners.Count)];
                    (to[i],to[k])=(to[k],to[i]);
                }
            var moves=new Dictionary<Vector2Int,Vector2Int>();
            for(int i=0;i<from.Count;i++)moves.Add(from[i],to[i]);
            board.MoveSpheres(moves);   // every mark on a sphere (alien, smog, frost, snowball) moves with it
            return moves;
        }
    }
}
