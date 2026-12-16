using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Singularity's pull on board data. Each sphere held by the core (not the core, not a freed sphere floating alone), nearest
    // ring first, moves into an empty neighbouring cell one ring closer to the core, when one exists. It never moves when that would
    // cut another sphere loose, and a natural sphere (keepOffCore) never moves next to the core, where it could never break away.
    // Each sphere moves at most one cell per pull. Whatever rides on a sphere moves with it (BoardRules.MoveSpheres).
    public static class SingularityRules
    {
        // Applies the pull to the board and returns the moves in the order they happen (each into a cell empty at that moment).
        public static List<(Vector2Int from,Vector2Int to)> Pull(BoardRules board,System.Predicate<Vector2Int> keepOffCore=null)
        {
            var order=new List<Vector2Int>(board.Cells.Keys);
            var loose=board.Disconnected();
            order.RemoveAll(cell=>cell==Vector2Int.zero || loose.Contains(cell));
            // Nearest ring first, then a fixed order, so the same board always pulls alike.
            order.Sort((a,b)=>{int ring=BoardRules.Ring(a).CompareTo(BoardRules.Ring(b));return ring!=0 ? ring : a.y!=b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x);});
            var moves=new List<(Vector2Int,Vector2Int)>();
            foreach(var cell in order)
            {
                int ring=BoardRules.Ring(cell);
                bool natural=keepOffCore!=null && keepOffCore(cell);
                foreach(var direction in BoardRules.Directions)
                {
                    var to=cell+direction;
                    if(to==Vector2Int.zero || BoardRules.Ring(to)!=ring-1 || board.Cells.ContainsKey(to))continue;
                    if(natural && NaturalOccurrence.TouchesCore(to))continue;
                    int looseBefore=board.Disconnected().Count;
                    board.MoveSpheres(new Dictionary<Vector2Int,Vector2Int>{{cell,to}});
                    if(board.Disconnected().Count>looseBefore){board.MoveSpheres(new Dictionary<Vector2Int,Vector2Int>{{to,cell}});continue;}   // it would cut spheres loose
                    moves.Add((cell,to));
                    break;
                }
            }
            return moves;
        }
    }
}
