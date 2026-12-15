using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Starfall in play (definition: StarfallModifierDefinition; rows: StarfallLayout). The cluster transform holds the rows and
    // never rotates; descending moves it down one row. The ceiling row anchors the board (BoardRules.Anchor) and catches shots.
    public sealed partial class EcoSpherePrototype
    {
        StarfallModifierDefinition starfall;
        List<List<KeyValuePair<Vector2Int,int>>> starfallRows=new List<List<KeyValuePair<Vector2Int,int>>>();   // waiting above, lowest first
        int ceilingRow,shotsSinceDescent,activeArrivals;
        Transform ceilingBar;
        readonly List<SpriteRenderer> countdownDots=new List<SpriteRenderer>();
        internal int StarfallRowsWaiting=>starfallRows.Count;
        internal int Descents {get;private set;}
        internal int CeilingRow=>ceilingRow;

        // Whether the level is over because nothing is left: on Starfall, waiting rows count too.
        bool BoardCleared=>board.Cells.Count==0 && starfallRows.Count==0;
        // Where shots may settle: anywhere on the cluster; on Starfall, within the columns and not above the ceiling row.
        bool CellAllowed(Vector2Int cell)=>!starfall || (cell.y<=ceilingRow && StarfallLayout.InColumns(cell));
        // The world y of the ceiling row's centres (shots that reach it stick there).
        float CeilingRowY=>cluster.position.y+BoardRules.Position(StarfallLayout.Cell(ceilingRow,0)).y;
        float CeilingLineY=>Mathf.Min(starfall.ceilingTop,CeilingRowY+Radius);
        // The walls meet the shot's edge, so its centre stays a shot radius inside (smaller for the Needle Shot).
        ShotBounds PlayBounds=>starfall ? new ShotBounds(Left+ShotRadius,Right-ShotRadius,CeilingRowY,Bottom,true) : new ShotBounds(Left+ShotRadius,Right-ShotRadius,Top-ShotRadius,Bottom);
        Vector2? CoreCenter=>starfall ? (Vector2?)null : center;

        // Builds the Starfall board in place of the cluster; false on a world without Starfall.
        bool BuildStarfallBoard()
        {
            if(preparedWorld==null || !ProceduralLayout)return false;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is StarfallModifierDefinition definition)starfall=definition;
            if(!starfall)return false;
            starfall.Validate();
            coreSphere.SetActive(false);if(halo)halo.gameObject.SetActive(false);
            starfallRows=StarfallLayout.Populate(board,starfall,activeSphereTypes,preparedWorld.seed,preparedWorld.rules.clustering,WorldCatalog.Current.clusterGroups);
            ceilingRow=StarfallLayout.FirstRow+starfall.visibleRows-1;
            board.Anchor=cell=>cell.y==ceilingRow;
            cluster.name="Starfall rows";cluster.rotation=Quaternion.identity;
            cluster.position=new Vector3(StarfallLayout.CenterOffset,starfall.ceilingTop-Radius-BoardRules.Position(StarfallLayout.Cell(ceilingRow,0)).y,0);
            naturalCells=StarfallLayout.NaturalCells(preparedWorld.naturalSpheres,board.Cells.Keys,preparedWorld.seed);
            BuildStarfallLines();
            return true;
        }

        void BuildStarfallLines()
        {
            ceilingBar=new GameObject("Starfall ceiling").transform;
            var bar=ceilingBar.gameObject.AddComponent<LineRenderer>();bar.sharedMaterial=lineMaterial;bar.useWorldSpace=false;bar.positionCount=2;
            bar.SetPosition(0,new Vector3(Left,0,-.2f));bar.SetPosition(1,new Vector3(Right,0,-.2f));bar.startWidth=bar.endWidth=.07f;
            bar.startColor=bar.endColor=starfall.ceilingColor;bar.sortingOrder=40;
            // The countdown: one dot per shot between descents, lit for the shots still to go.
            for(int i=0;i<starfall.shotsPerDescent;i++)
            {
                var dot=new GameObject("Countdown "+(i+1)).AddComponent<SpriteRenderer>();dot.transform.SetParent(ceilingBar,false);
                dot.sprite=SoftDisc.Get(.6f);dot.sortingOrder=41;
                dot.transform.localPosition=new Vector3((i-(starfall.shotsPerDescent-1)*.5f)*.34f,0,-.25f);
                dot.transform.localScale=Vector3.one*.26f/dot.sprite.bounds.size.x;
                countdownDots.Add(dot);
            }
            var fail=new GameObject("Starfall fail line").AddComponent<LineRenderer>();fail.sharedMaterial=lineMaterial;fail.useWorldSpace=true;fail.positionCount=2;
            fail.SetPosition(0,new Vector3(Left,starfall.failLine,-.2f));fail.SetPosition(1,new Vector3(Right,starfall.failLine,-.2f));
            fail.startWidth=fail.endWidth=.035f;fail.startColor=fail.endColor=starfall.failLineColor;fail.sortingOrder=39;
            UpdateStarfall();
        }

        void UpdateStarfall()
        {
            if(!starfall || !ceilingBar)return;
            ceilingBar.position=new Vector3(0,CeilingLineY,0);
            int remaining=starfall.shotsPerDescent-shotsSinceDescent;
            for(int i=0;i<countdownDots.Count;i++)countdownDots[i].color=i<remaining ? starfall.countdownLit : starfall.countdownSpent;
        }

        // Time Warp: the rows still waiting and the countdown as a shot is fired, and putting them back (the board puts the rows'
        // position back with the cluster's).
        System.Action CaptureStarfall()
        {
            if(!starfall)return null;
            var rows=starfallRows.ConvertAll(row=>new List<KeyValuePair<Vector2Int,int>>(row));
            int ceiling=ceilingRow,since=shotsSinceDescent,descents=Descents;
            return ()=>
            {
                starfallRows=rows.ConvertAll(row=>new List<KeyValuePair<Vector2Int,int>>(row));
                ceilingRow=ceiling;shotsSinceDescent=since;Descents=descents;UpdateStarfall();
            };
        }

        // A shot that reaches the ceiling settles in the nearest free ceiling cell.
        bool TryAttachToCeiling()
        {
            if(!TryCeilingCell(projectile.transform.position,out var chosen))return false;
            Place(chosen);return true;
        }
        // The free ceiling cell nearest a shot meeting the ceiling at `impact` (also the full targeting line's landing).
        bool TryCeilingCell(Vector2 impact,out Vector2Int chosen)
        {
            Vector2 local=cluster.InverseTransformPoint(impact);
            bool found=false;float best=float.PositiveInfinity;chosen=default;
            foreach(var cell in StarfallLayout.Row(ceilingRow))
            {
                if(board.Cells.ContainsKey(cell))continue;
                float distance=(BoardRules.Position(cell)-local).sqrMagnitude;
                if(distance<best){best=distance;chosen=cell;found=true;}
            }
            return found;
        }

        // The turn's step in place of the cluster's rotation: count the shot, then descend when due, or bring every waiting row
        // down at once when the screen has been cleared. A round passed without a shot (Orbit) descends now (descendsOnPassedRound).
        IEnumerator StarfallTurn()
        {
            shotsSinceDescent++;
            if(roundWithoutShot && starfall.descendsOnPassedRound)shotsSinceDescent=Mathf.Max(shotsSinceDescent,starfall.shotsPerDescent);
            if(board.Cells.Count==0 && starfallRows.Count>0)yield return BringDownWaitingRows();
            else if(shotsSinceDescent>=starfall.shotsPerDescent)
            {
                status.text="STARS FALLING";
                yield return Descend();
                shotsSinceDescent=0;
            }
            UpdateStarfall();
        }

        // The screen is clear: every waiting row comes down now, and the countdown starts over.
        IEnumerator BringDownWaitingRows()
        {
            status.text="STARS FALLING";
            while(starfallRows.Count>0)yield return Descend();
            shotsSinceDescent=0;UpdateStarfall();
        }

        // Everything moves down one row. A waiting row streaks in from above as falling stars to fill the top; with none left,
        // the ceiling comes down with the rows.
        IEnumerator Descend()
        {
            Descents++;
            if(levelAudio)levelAudio.PlayEffect(starfall.descendSound);
            if(starfallRows.Count>0)
            {
                var row=starfallRows[0];starfallRows.RemoveAt(0);ceilingRow++;
                foreach(var entry in row)
                {
                    board.Cells.Add(entry.Key,entry.Value);
                    var sphere=MakeSphere(Definition(entry.Value).displayName+" "+entry.Key,entry.Value,cluster,BoardRules.Position(entry.Key));
                    visuals.Add(entry.Key,sphere);StartCoroutine(Arrive(sphere));
                }
            }
            Vector3 from=cluster.position,to=from+Vector3.down*StarfallModifierDefinition.RowHeight;
            for(float t=0;t<starfall.descendSeconds;t+=Time.deltaTime)
            {
                cluster.position=Vector3.Lerp(from,to,Mathf.SmoothStep(0,1,t/starfall.descendSeconds));UpdateStarfall();
                yield return null;
            }
            cluster.position=to;
            while(activeArrivals>0)yield return null;
            UpdateStarfall();RefreshFreedGlows();
        }

        // A falling star: the sphere starts high above its slot, slightly to one side, and accelerates in with a short trail.
        IEnumerator Arrive(GameObject sphere)
        {
            activeArrivals++;
            try
            {
                var t=sphere.transform;Vector3 slot=t.localPosition;
                var start=slot+new Vector3(Random.Range(-.6f,.6f),starfall.arrivalHeight*Random.Range(.85f,1.15f),0);
                t.localPosition=start;
                var trail=sphere.AddComponent<TrailRenderer>();trail.sharedMaterial=lineMaterial;trail.sortingOrder=30;
                trail.time=.16f;trail.startWidth=Radius*1.1f;trail.endWidth=0;trail.minVertexDistance=.03f;
                var faded=starfall.trailColor;faded.a=0;trail.startColor=starfall.trailColor;trail.endColor=faded;
                float delay=Random.Range(0,starfall.arrivalStagger);
                for(float time=0;time<delay && sphere;time+=Time.deltaTime)yield return null;
                for(float time=0;time<starfall.arrivalSeconds && sphere;time+=Time.deltaTime)
                {
                    float p=time/starfall.arrivalSeconds;t.localPosition=Vector3.Lerp(start,slot,p*p);
                    yield return null;
                }
                if(!sphere)yield break;
                t.localPosition=slot;trail.emitting=false;
                Destroy(trail,trail.time+.05f);
            }
            finally{activeArrivals--;}
        }
    }
}
