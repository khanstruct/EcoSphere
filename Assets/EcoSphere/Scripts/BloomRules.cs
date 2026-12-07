using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Bloom on board data. The board splits into six wedges, one per direction from the core: wedge k holds the cells
    // r*D[k] + i*D[k+2] (ring r, 0 <= i < r). A bloom moves every wedge one step along its own direction, so ring 1 empties for
    // the new spheres and the cluster opens like a flower: each wedge moves rigidly (nothing inside it comes apart) and stays
    // joined to the new ring, with a thin seam left between neighbouring wedges.
    public static class BloomRules
    {
        static Vector2Int D(int k)=>BoardRules.Directions[((k%6)+6)%6];
        public static int Ring(Vector2Int cell)=>Mathf.Max(Mathf.Abs(cell.x),Mathf.Max(Mathf.Abs(cell.y),Mathf.Abs(cell.x+cell.y)));

        // The wedge (0-5, along BoardRules.Directions) a cell belongs to; -1 for the core.
        public static int Wedge(Vector2Int cell)
        {
            int r=Ring(cell);if(r==0)return -1;
            for(int k=0;k<6;k++)
            {
                var d=cell-D(k)*r;var e=D(k+2);
                int i=e.x!=0 ? d.x/e.x : d.y/e.y;
                if(i>=0 && i<r && d==e*i)return k;
            }
            return -1;
        }

        // Where each sphere goes when the cluster blooms (the core stays).
        public static Dictionary<Vector2Int,Vector2Int> Push(IEnumerable<Vector2Int> cells)
        {
            var moves=new Dictionary<Vector2Int,Vector2Int>();
            foreach(var cell in cells){int k=Wedge(cell);if(k>=0)moves.Add(cell,cell+D(k));}
            return moves;
        }

        // The order the petals grow in, as wedge indices: first the one whose direction points nearest `firstDegrees` on screen
        // (the cluster turned `clusterDegrees`), then clockwise.
        public static int[] PetalOrder(float clusterDegrees,float firstDegrees)
        {
            int first=0;float best=float.PositiveInfinity;
            for(int k=0;k<6;k++){float off=Mathf.Abs(Mathf.DeltaAngle(k*60+clusterDegrees,firstDegrees));if(off<best-1e-3f){best=off;first=k;}}
            var order=new int[6];for(int n=0;n<6;n++)order[n]=((first-n)%6+6)%6;   // Directions run counter-clockwise
            return order;
        }
    }
}
