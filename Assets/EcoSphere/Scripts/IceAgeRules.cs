using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // The Ice Age step on board data, taken after a shot that makes no match: exactly one sphere is affected.
    public static class IceAgeRules
    {
        // A sphere that may frost over: a plain matchable sphere with no alien, smog, frost or snowball (and nothing `exclude`
        // rules out, e.g. a natural sphere).
        public static bool CanFrost(BoardRules board,Vector2Int cell,Predicate<Vector2Int> exclude=null)=>
            cell!=Vector2Int.zero && board.Cells.TryGetValue(cell,out int type) && type>=0 && SphereCatalog.Current.Get(type).Matchable &&
            !board.Infested.Contains(cell) && !board.Smogged.Contains(cell) && !board.Frosted.Contains(cell) && !board.Snowballs.Contains(cell) &&
            (exclude==null || !exclude(cell));

        // With frost on the board, a frosted sphere freezes into a snowball (snowballChance), otherwise a new sphere frosts over;
        // when the chosen kind has nothing to act on, the other is taken. False when neither is possible.
        public static bool TryAdvance(BoardRules board,System.Random random,float snowballChance,Predicate<Vector2Int> exclude,out Vector2Int cell,out bool snowball)
        {
            var frosted=Sorted(board.Frosted);
            var candidates=new List<Vector2Int>();foreach(var key in board.Cells.Keys)if(CanFrost(board,key,exclude))candidates.Add(key);
            candidates=Sorted(candidates);
            bool roll=random.NextDouble()<snowballChance;
            snowball=frosted.Count>0 && (roll || candidates.Count==0);
            var pool=snowball ? frosted : candidates;
            cell=default;
            if(pool.Count==0)return false;
            cell=pool[random.Next(pool.Count)];
            if(snowball){board.Frosted.Remove(cell);board.Snowballs.Add(cell);}
            else board.Frosted.Add(cell);
            return true;
        }

        // Clears a cell's frost and snowball marks (the sphere left the board).
        public static void Release(BoardRules board,Vector2Int cell){board.Frosted.Remove(cell);board.Snowballs.Remove(cell);}

        static List<Vector2Int> Sorted(IEnumerable<Vector2Int> cells)
        {
            var list=new List<Vector2Int>(cells);
            list.Sort((a,b)=>a.y!=b.y ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));   // a fixed order, so a seed always picks alike
            return list;
        }
    }
}
