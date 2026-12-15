using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a Starfall level: rows instead of the cluster; a descent every 5 shots with a falling row; shots
        // stick to the ceiling; a cut-off sphere breaks away; clearing the screen brings every waiting row down; with none left the
        // ceiling descends, and a sphere crossing the fail line ends the level.
        internal IEnumerator CheckStarfall()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Starfall: "+message);}
            int columns=StarfallModifierDefinition.Columns;float rowHeight=StarfallModifierDefinition.RowHeight;
            Expect(starfall && !coreSphere.activeSelf && cluster.rotation==Quaternion.identity,"the level carries Starfall: no core, no rotation");
            Expect(board.Cells.Count==columns*starfall.visibleRows && StarfallRowsWaiting==starfall.waitingRows,$"{starfall.visibleRows} rows of {columns} on screen and {starfall.waitingRows} waiting");
            foreach(var cell in board.Cells.Keys)
            {
                Vector2 p=cluster.TransformPoint(BoardRules.Position(cell));
                Expect(p.x-Radius>=Left-.01f && p.x+Radius<=Right+.01f && p.y+Radius<=starfall.ceilingTop+.01f,"every sphere sits inside the playfield, under the ceiling");
            }
            Expect(Mathf.Abs(CeilingLineY-starfall.ceilingTop)<.01f,"the ceiling line starts at the top");
            while(!ready || armBusy)yield return null;
            CaptureGameplay("Starfall-level.png");

            // 1. A descent every 5 shots: the countdown runs down, then a waiting row falls in at the top and everything moves down.
            float rowY=cluster.position.y;int ceiling=CeilingRow;
            int falls=0;void Count(AudioClip clip){if(clip==starfall.descendSound)falls++;}
            levelAudio.EffectPlayed+=Count;
            for(int shot=1;shot<starfall.shotsPerDescent;shot++)
            {
                yield return RealShot(SphereIds.Void,LowestCell());
                while(!ready)yield return null;
                Expect(Descents==0 && Lit()==starfall.shotsPerDescent-shot,$"after {shot} shot(s) nothing descends and {starfall.shotsPerDescent-shot} countdown dot(s) stay lit");
            }
            yield return RealShot(SphereIds.Void,LowestCell());
            while(activeArrivals==0 && Descents==0)yield return null;
            for(float t=0;t<starfall.arrivalSeconds*.5f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Starfall-arrival.png");
            while(!ready)yield return null;
            Expect(Descents==1 && StarfallRowsWaiting==starfall.waitingRows-1 && CeilingRow==ceiling+1 && Mathf.Abs(cluster.position.y-(rowY-rowHeight))<.01f,
                "the fifth shot brings a waiting row down and moves everything down a row");
            Expect(Mathf.Abs(CeilingLineY-starfall.ceilingTop)<.01f && Lit()==starfall.shotsPerDescent,"the ceiling stays at the top while rows wait, and the countdown resets");
            foreach(var cell in StarfallLayout.Row(CeilingRow))Expect(board.Cells.ContainsKey(cell),"the new row fills the top");
            Expect(falls==1,"the starfall sound plays with the descent");

            // 1b. An Orbit (a real click on its slot) passes a round without a shot: everything comes down a row at once, a shot into
            // the countdown, and the countdown starts over.
            yield return RealShot(SphereIds.Void,LowestCell());
            while(!ready)yield return null;
            Expect(Descents==1 && Lit()==starfall.shotsPerDescent-1,"a shot into the countdown");
            int orbitSlot=Array.IndexOf(slotPowerups,"orbit");
            Expect(orbitSlot>=0 && starfall.descendsOnPassedRound,"setup's Orbit is in a slot, and Starfall descends on a passed round");
            rowY=cluster.position.y;ceiling=CeilingRow;int rowsWaiting=StarfallRowsWaiting,shotsBefore=shots;
            yield return ClickWorld(powerupFrames[orbitSlot].transform.position);
            Expect(Orbits==1 && !ready,"clicking the Orbit passes a round");
            while(!ready)yield return null;
            Expect(Descents==2 && StarfallRowsWaiting==rowsWaiting-1 && CeilingRow==ceiling+1 && Mathf.Abs(cluster.position.y-(rowY-rowHeight))<.01f && shots==shotsBefore,
                "the Orbit brings a waiting row down and moves everything down a row, without a shot");
            Expect(Lit()==starfall.shotsPerDescent && falls==2,"the countdown starts over, and the starfall sound plays");

            // 2. A shot that reaches the ceiling sticks there.
            int c=CeilingRow;
            SetTestBoard("Starfall ceiling",(StarfallLayout.Cell(c,0).x,c,SphereIds.Fire,false),(StarfallLayout.Cell(c,1).x,c,SphereIds.Fire,false));
            var target=StarfallLayout.Cell(c,columns-3);
            yield return RealShotAt(SphereIds.Ice,()=>cluster.TransformPoint(BoardRules.Position(target)));
            while(!ready)yield return null;
            bool stuck=false;foreach(var pair in board.Cells)if(pair.Value==SphereIds.Ice && pair.Key.y==c)stuck=true;
            Expect(stuck && board.Cells.Count==3,"a shot reaching the ceiling settles in the ceiling row");

            // 2b. Where the hidden core would be is empty space: a sphere hanging just above it still catches a shot from below.
            var chain=new System.Collections.Generic.List<(int x,int y,int type,bool infested)>();
            var link=StarfallLayout.Cell(c,columns/2);Vector2Int lowest=link;
            for(int i=0;;i++)
            {
                float y=cluster.TransformPoint(BoardRules.Position(link)).y;
                chain.Add((link.x,link.y,i%2==0 ? SphereIds.Stone : SphereIds.Void,false));lowest=link;
                if(y-center.y<rowHeight*1.5f)break;
                link+=i%2==0 ? new Vector2Int(0,-1) : new Vector2Int(1,-1);
            }
            SetTestBoard("Starfall over the core",chain.ToArray());
            int lostBefore=lost;
            yield return RealShot(SphereIds.Ice,lowest);
            while(!ready)yield return null;
            Expect(board.Cells.Count==chain.Count+1 && lost==lostBefore && shotRicochets==0,"a shot attaches to a sphere over the hidden core's spot instead of bouncing off it");

            // 2c. A shot striking a sphere at either wall still settles beside it instead of bouncing off: straight at it, and banked
            // off the wall just below it so it strikes the sphere's wall side (where the cell past the wall is off the board).
            foreach(int end in new[]{0,columns-1})
                for(int aim=0;aim<10;aim++)
                {
                    c=CeilingRow;var block=new System.Collections.Generic.List<(int x,int y,int type,bool infested)>();
                    for(int row=c;row>=c-1;row--)for(int col=0;col<columns;col++){var cell=StarfallLayout.Cell(row,col);block.Add((cell.x,cell.y,(row+col)%2==0 ? SphereIds.Stone : SphereIds.Void,false));}
                    SetTestBoard("Starfall wall",block.ToArray());
                    var wall=StarfallLayout.Cell(c-1,end);float outward=end==0 ? -1 : 1;
                    Vector3 Target()
                    {
                        Vector3 sphere=cluster.TransformPoint(BoardRules.Position(wall));
                        if(aim<5)return sphere+new Vector3(outward*(aim-2)*.5f*Radius,0,0);   // straight, across the sphere
                        return new Vector3(outward*(Right-Radius),sphere.y-Radius*(1+(aim-5)*.9f),0);   // banked off the wall below it
                    }
                    shotsSinceDescent=0;UpdateStarfall();   // no row falls in during these shots
                    int before=board.Cells.Count;lostBefore=lost;
                    yield return RealShotAt(SphereIds.Ice,Target);
                    while(!ready)yield return null;
                    Expect(board.Cells.Count==before+1 && lost==lostBefore,$"shot {aim} at the {(end==0 ? "left" : "right")} wall sphere settles instead of bouncing off (cells {before}->{board.Cells.Count}, lost {lostBefore}->{lost}, ricochets {shotRicochets})");
                }

            // 3. Matching the two ceiling spheres a Stone hangs from drops it; the screen is then clear, so every waiting row falls in.
            c=CeilingRow;
            var a=StarfallLayout.Cell(c,4);var b=a+new Vector2Int(1,0);var stone=a+new Vector2Int(0,-1);
            SetTestBoard("Starfall breakaway",(a.x,a.y,SphereIds.Water,false),(b.x,b.y,SphereIds.Water,false),(stone.x,stone.y,SphereIds.Stone,false));
            int waiting=StarfallRowsWaiting,descended=Descents;
            yield return RealShot(SphereIds.Water,b);
            while(!ready)yield return null;
            Expect(lastMatch==3 && lastRelease==1,"three Waters on the ceiling match and the Stone hanging from them breaks away");
            Expect(StarfallRowsWaiting==0 && board.Cells.Count==columns*waiting && Descents==descended+waiting,"with the screen clear, all waiting rows come down at once");
            Expect(!complete && !failed,"the level goes on with the rows that came down");
            Expect(falls==Descents,"the starfall sound plays for each row that comes down");

            // 4. With no rows left the ceiling itself descends, and a sphere crossing the fail line ends the level.
            c=CeilingRow;var column=new System.Collections.Generic.List<(int x,int y,int type,bool infested)>();
            var step=StarfallLayout.Cell(c,1);   // down the left side, clear of the shot to the right
            for(int i=0;;i++)
            {
                float y=cluster.TransformPoint(BoardRules.Position(step)).y;
                Expect(y-Radius>starfall.failLine,"the test column starts above the fail line");
                column.Add((step.x,step.y,i%2==0 ? SphereIds.Stone : SphereIds.Void,false));   // alternating, so nothing matches
                if(y-Radius-rowHeight<starfall.failLine)break;   // one more descent takes this sphere over the line
                step+=i%2==0 ? new Vector2Int(0,-1) : new Vector2Int(1,-1);
            }
            SetTestBoard("Starfall column",column.ToArray());
            shotsSinceDescent=starfall.shotsPerDescent-1;UpdateStarfall();
            float line=CeilingLineY;
            var aside=StarfallLayout.Cell(c,columns-2);
            yield return RealShotAt(SphereIds.Ice,()=>cluster.TransformPoint(BoardRules.Position(aside)));
            for(float t=0;t<3 && !failed;t+=Time.deltaTime)yield return null;
            Expect(Mathf.Abs(CeilingLineY-(line-rowHeight))<.01f,"with no rows waiting, the ceiling comes down with the rows");
            Expect(failed,"a sphere pushed over the fail line ends the level");
            Expect(falls==Descents,"the starfall sound plays as the ceiling itself descends");
            levelAudio.EffectPlayed-=Count;
            CaptureGameplay("Starfall-failed.png");
            Debug.Log("ECOSPHERE_STARFALL: rows instead of the cluster; a row falls in every 5 shots; an Orbit brings one down at once; shots stick to the ceiling; cut-off spheres fall; a clear screen brings all rows down; the ceiling then descends to the fail line");
        }
        int Lit(){int n=0;foreach(var dot in countdownDots)if(dot.color==starfall.countdownLit)n++;return n;}
        // The lowest sphere nearest the middle: a target any shot can reach from the cannon.
        Vector2Int LowestCell()
        {
            Vector2Int best=default;float score=float.PositiveInfinity;
            foreach(var cell in board.Cells.Keys)
            {
                Vector2 p=cluster.TransformPoint(BoardRules.Position(cell));float s=p.y*10+Mathf.Abs(p.x);
                if(s<score){score=s;best=cell;}
            }
            return best;
        }
    }

    public sealed class StarfallSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-starfallSmoke"))new GameObject("Starfall checks").AddComponent<StarfallSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Starfall");record.modifiers.Add("starfall");   // as a world that rolled it (and nothing else in the shots' way)
            record.modifiers.Add("alien-hive");WorldModifierRules.Apply(record,WorldCatalog.Current);
            if(record.modifiers.Contains("alien-hive") || record.rules.StartingCells!=WorldCatalog.Current.Modifier("starfall").BoardSpheres)throw new Exception("Starfall: the world must drop the hive and score on its rows");
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("starfall"))throw new Exception("Starfall: setup must list the Starfall modifier");
            var profile=GameServices.Profile;profile.Active.powerups.Clear();
            if(!profile.GrantPowerup(PowerupCatalog.Current.Get("orbit")))throw new Exception("Starfall: storage takes an Orbit");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            prep.AddPowerup("orbit");
            if(!prep.Begin.interactable)throw new Exception("Starfall: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckStarfall();
            Debug.Log("ECOSPHERE_STARFALL_PASSED: Meteor + Constellation unlocks Starfall levels: descending rows, ceiling shots, clear-screen drop and the fail line");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
