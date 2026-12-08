using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // Alien Hive: the core is drawn as an egg that opens over the turns (HiveCycle) and hatches an alien, which leaps onto
    // a random sphere. A shot settling beside the core strikes the egg, closing it and knocking off a waiting alien.
    public sealed partial class EcoSpherePrototype
    {
        const int HiveEggOrder=95, HiveAlienOrder=290;
        HiveModifierDefinition hive;
        readonly HiveCycle hiveCycle=new HiveCycle();
        HiveEggVisual hiveEgg;
        GameObject coreSphere,hiveAlien;
        System.Random hiveRandom;
        internal HiveCycle HiveState=>hiveCycle;
        internal HiveEggVisual HiveEgg=>hiveEgg;
        internal GameObject HiveAlien=>hiveAlien;

        void ApplyHive()
        {
            if(!hive || !coreSphere)return;
            hiveRandom=new System.Random(preparedWorld.seed^0x41b1e);
            // The egg takes the core's place: hide the core's own sphere and glow, keep its position and collision.
            foreach(var renderer in coreSphere.GetComponentsInChildren<Renderer>())renderer.enabled=false;
            hiveEgg=new GameObject("Hive egg").AddComponent<HiveEggVisual>();
            hiveEgg.transform.SetParent(coreSphere.transform,false);hiveEgg.transform.localPosition=new Vector3(0,0,-.3f);
            hiveEgg.Initialize(hive,view,Radius*2,HiveEggOrder,preparedWorld.seed);
        }

        bool Touches(Vector2Int cell,Vector2Int other){foreach(var direction in BoardRules.Directions)if(cell+direction==other)return true;return false;}

        // Called when a shot settles: beside the core, it strikes the egg.
        void StrikeHiveIfAdjacent(Vector2Int attached)
        {
            if(!hive || !Touches(attached,Vector2Int.zero))return;
            bool knocked=hiveCycle.Strike();ShowHiveStage();
            if(knocked && hiveAlien){if(levelAudio)levelAudio.AlienHit(infestation.hitAudio);Escape(hiveAlien);hiveAlien=null;}
        }

        // Once per turn, after the shot has resolved and the cluster has turned.
        IEnumerator AdvanceHive()
        {
            if(!hive)yield break;
            bool hatch=hiveCycle.Advance();
            if(hatch && hiveAlien)
            {
                var alien=hiveAlien;hiveAlien=null;
                if(TryChooseHiveTarget(out var target))
                {
                    yield return LeapOnto(alien,target);
                    if(IsLandmine(target))yield return SetOffLandmines(new List<Vector2Int>{target});   // an alien landing on a landmine sets it off
                }
                else Escape(alien);   // nowhere to land
            }
            ShowHiveStage();
            if(hiveCycle.AlienWaiting)hiveAlien=MakeAlien(hiveEgg.transform.parent,HiveAlienOrder);
        }

        // Time Warp: the egg's stage as a shot is fired, and putting it back (with or without its waiting alien).
        System.Action CaptureHive()
        {
            if(!hive)return null;
            var cycle=new HiveCycle();cycle.CopyFrom(hiveCycle);
            return ()=>
            {
                hiveCycle.CopyFrom(cycle);hiveEgg.Show(hiveCycle.Current);
                if(hiveCycle.AlienWaiting && !hiveAlien)hiveAlien=MakeAlien(hiveEgg.transform.parent,HiveAlienOrder);
                else if(!hiveCycle.AlienWaiting && hiveAlien){Destroy(hiveAlien);hiveAlien=null;}
            };
        }

        // Draws the cycle's stage, with the egg sound whenever the stage actually changes.
        void ShowHiveStage()
        {
            if(hiveEgg.Shown!=hiveCycle.Current && levelAudio)levelAudio.PlayEffect(hive.stageSound);
            hiveEgg.Show(hiveCycle.Current);
        }

        // A random sphere that can host an alien: on the board, not already infested, not a core.
        bool TryChooseHiveTarget(out Vector2Int target)
        {
            var candidates=new List<Vector2Int>();
            foreach(var cell in board.Cells)
                if(!board.Infested.Contains(cell.Key) && cell.Value>=0 && Definition(cell.Value).role!=SphereRole.Core && visuals.ContainsKey(cell.Key))candidates.Add(cell.Key);
            candidates.Sort((a,b)=>a.x!=b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            target=candidates.Count>0 ? candidates[hiveRandom.Next(candidates.Count)] : default;
            return candidates.Count>0;
        }

        IEnumerator LeapOnto(GameObject alien,Vector2Int target)
        {
            board.Infested.Add(target);
            // Beside the egg it crawls across (no hop); farther away it leaps.
            bool crawl=Touches(target,Vector2Int.zero);
            if(levelAudio)levelAudio.PlayEffect(crawl ? hive.crawlSound : hive.leapSound);
            float hop=crawl ? 0 : Radius*1.5f;
            alien.transform.SetParent(transform,true);
            Vector3 start=alien.transform.position;
            for(float t=0;t<hive.leapSeconds;t+=Time.deltaTime)
            {
                if(!alien || !visuals.TryGetValue(target,out var host))break;
                float p=Mathf.SmoothStep(0,1,t/hive.leapSeconds);
                var end=host.transform.TransformPoint(new Vector3(0,0,-.32f));
                alien.transform.position=Vector3.Lerp(start,end,p)+Vector3.up*Mathf.Sin(p*Mathf.PI)*hop+Vector3.back*.5f;
                yield return null;
            }
            if(!alien)yield break;
            if(visuals.ContainsKey(target) && board.Infested.Contains(target))AdoptAlien(target,alien);
            else{board.Infested.Remove(target);Escape(alien);}
        }
    }
}
