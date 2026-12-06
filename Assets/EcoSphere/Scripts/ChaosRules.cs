using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Chaos shuffle on board data. Whatever rides on a sphere (an alien, smog) moves with it; the occupied cells stay the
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

        // Shuffles the spheres in `cells` among those cells. Returns where each sphere went (from -> to; some may stay).
        public static Dictionary<Vector2Int,Vector2Int> Shuffle(BoardRules board,IEnumerable<Vector2Int> cells,System.Random random)
        {
            var from=new List<Vector2Int>(cells);
            from.Sort((a,b)=>a.y!=b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));   // a fixed order, so a seed always shuffles alike
            var to=new List<Vector2Int>(from);
            for(int i=to.Count-1;i>0;i--){int j=random.Next(i+1);(to[i],to[j])=(to[j],to[i]);}
            var moves=new Dictionary<Vector2Int,Vector2Int>();var types=new Dictionary<Vector2Int,int>();
            var infested=new HashSet<Vector2Int>();var smogged=new HashSet<Vector2Int>();
            for(int i=0;i<from.Count;i++)
            {
                moves.Add(from[i],to[i]);types.Add(to[i],board.Cells[from[i]]);
                if(board.Infested.Contains(from[i]))infested.Add(to[i]);
                if(board.Smogged.Contains(from[i]))smogged.Add(to[i]);
            }
            board.Infested.ExceptWith(from);board.Infested.UnionWith(infested);
            board.Smogged.ExceptWith(from);board.Smogged.UnionWith(smogged);
            foreach(var entry in types)board.Cells[entry.Key]=entry.Value;
            return moves;
        }

        // Moves cell-keyed scene state (sphere models, aliens, smog covers) along with a shuffle.
        public static void Remap<T>(Dictionary<Vector2Int,T> map,Dictionary<Vector2Int,Vector2Int> moves)
        {
            var moved=new List<KeyValuePair<Vector2Int,T>>();
            foreach(var move in moves)if(map.TryGetValue(move.Key,out var value)){moved.Add(new KeyValuePair<Vector2Int,T>(move.Value,value));map.Remove(move.Key);}
            foreach(var entry in moved)map[entry.Key]=entry.Value;
        }
    }
}
