using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Every sphere a shot attaches to counts, not only the one it collided with; matches count before reflections.
        // Shots start right beside their contact and run through the real sweep and attach code (rotation held at 0).
        internal IEnumerator CheckShotContacts()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Shot contacts: "+message);}
            var crystal=Definition(SphereIds.Crystal);
            Vector2 At(Vector2Int cell)=>cluster.TransformPoint(BoardRules.Position(cell));
            int Hits(Vector2Int cell)=>visuals.TryGetValue(cell,out var v) ? SphereDamage.HitsOn(v) : -1;
            IEnumerator Settle(){while(!ready || projectile)yield return null;}
            // Fires `type` from just outside `from`, heading straight at `toward`, through the live sweep.
            IEnumerator Fly(int type,Vector2Int from,Vector2Int toward)
            {
                yield return Settle();rotationDegrees=0;
                Vector2 direction=(At(toward)-At(from)).normalized;
                if(loaded)Destroy(loaded);loaded=null;loadedType=type;ready=false;shots++;shotRicochets=0;struckThisShot.Clear();
                projectile=MakeSphere("Contact test shot",type,transform,At(from));projectileDirection=direction;   // starts on the free cell, clear of its neighbours
                lastMatch=0;AdvanceStraight(Radius*4);   // far enough to reach the contact; the sweep stops there
                yield return null;
            }
            // Lands `type` in `cell` through Attach, as a shot touching `hit` there would.
            IEnumerator Land(int type,Vector2Int hit,Vector2Int cell)
            {
                yield return Settle();rotationDegrees=0;
                if(loaded)Destroy(loaded);loaded=null;loadedType=type;ready=false;shots++;shotRicochets=0;struckThisShot.Clear();
                projectile=MakeSphere("Contact test shot",type,transform,At(cell));projectileDirection=(At(hit)-At(cell)).normalized;
                lastMatch=0;Attach(hit,projectileDirection);
                yield return null;
            }
            yield return Settle();

            // 1. A matching shot that lands beside a crystal cracks it (the Air example); the next one shatters it.
            var beside=new Vector2Int(-1,-2);
            SetTestBoard("Contact test",(0,-1,SphereIds.Void,false),(1,-1,SphereIds.Void,false),(-1,-2,SphereIds.Crystal,false),(1,0,SphereIds.Fire,false),(-1,0,SphereIds.Fire,false),(-1,-1,SphereIds.Fire,false));   // (-1,-1) keeps the crystal tied to the core
            yield return Land(SphereIds.Void,new Vector2Int(0,-1),new Vector2Int(0,-2));
            Expect(lastMatch>=3,"the landing shot must match ("+lastMatch+")");
            Expect(board.Cells.ContainsKey(beside) && Hits(beside)==1 && visuals[beside].transform.Find("Damaged overlay"),"a crystal beside the landing cell must crack");
            SetTestBoard("Contact test",(0,-1,SphereIds.Void,false),(1,-1,SphereIds.Void,false),(-1,-2,SphereIds.Crystal,false),(1,0,SphereIds.Fire,false),(-1,0,SphereIds.Fire,false),(-1,-1,SphereIds.Fire,false));   // (-1,-1) keeps the crystal tied to the core
            SphereDamage.Strike(visuals[beside]);ShowDamage(visuals[beside],crystal);
            yield return Land(SphereIds.Void,new Vector2Int(0,-1),new Vector2Int(0,-2));
            Expect(!board.Cells.ContainsKey(beside),"a cracked crystal beside the landing cell must shatter");

            // 2. An alien beside the landing cell is knocked off even when the shot touched a different sphere.
            var previousInfestation=infestation;infestation=(InfestationModifierDefinition)WorldCatalog.Current.Modifier("alien-infestation");   // the level's aliens use the real modifier
            SetTestBoard("Contact test",(0,-1,SphereIds.Void,false),(1,-1,SphereIds.Void,false),(-1,-2,SphereIds.Stone,true),(1,0,SphereIds.Fire,false),(-1,0,SphereIds.Fire,false),(-1,-1,SphereIds.Fire,false));
            yield return Land(SphereIds.Void,new Vector2Int(0,-1),new Vector2Int(0,-2));
            Expect(board.Cells.ContainsKey(beside) && !board.Infested.Contains(beside),"an alien beside the landing cell must be expelled (its sphere stays)");
            infestation=previousInfestation;

            // 3. Matches count before reflections: touching a crystal attaches when settling beside it makes a match...
            var target=new Vector2Int(0,-2);var gap=target+new Vector2Int(1,-1);
            SetTestBoard("Contact test",(0,-1,SphereIds.Fire,false),(0,-2,SphereIds.Crystal,false),(2,-3,SphereIds.Void,false),(1,-4,SphereIds.Void,false));
            int ricochetsBefore=ricochets;
            yield return Fly(SphereIds.Void,gap,target);
            Expect(lastMatch>=3 && ricochets==ricochetsBefore && !board.Cells.ContainsKey(gap),"a shot that would match beside a crystal must attach and match instead of bouncing ("+lastMatch+")");
            Expect(Hits(target)==1,"the crystal it touched must still crack, once (hits "+Hits(target)+", on board "+board.Cells.ContainsKey(target)+")");
            // ...and bounces off it as before when it would not.
            yield return Settle();
            SetTestBoard("Contact test",(0,-1,SphereIds.Fire,false),(0,-2,SphereIds.Crystal,false));
            ricochetsBefore=ricochets;
            if(loaded)Destroy(loaded);loaded=null;loadedType=SphereIds.Void;ready=false;shotRicochets=0;struckThisShot.Clear();
            Vector2 heading=(At(target)-At(gap)).normalized;
            projectile=MakeSphere("Contact test shot",SphereIds.Void,transform,At(gap));projectileDirection=heading;
            lastMatch=0;AdvanceStraight(Radius*4);
            Expect(ricochets==ricochetsBefore+1 && Vector2.Dot(projectileDirection,heading)<0 && Hits(target)==1,"without a match the shot must bounce off the crystal and crack it");
            // 4. The crystal it bounced off takes no second hit from the same shot when the shot settles beside it.
            StrikeAdjacentDeflectors(gap,SphereIds.Void);
            Expect(Hits(target)==1,"a deflector is hit at most once per shot");
            Destroy(projectile);projectile=null;ready=true;

            // 5. A shot that shatters a cracked crystal takes the crystal's cell first; matches are checked from there.
            // Only the crystal's own cell can match here (two Voids beside it), not the cell the shot came from.
            yield return Settle();
            SetTestBoard("Contact test",(0,-1,SphereIds.Fire,false),(0,-2,SphereIds.Crystal,false),(-1,-2,SphereIds.Void,false),(-1,-1,SphereIds.Void,false));
            SphereDamage.Strike(visuals[target]);ShowDamage(visuals[target],crystal);
            yield return Fly(SphereIds.Void,gap,target);
            Expect(lastMatch>=3 && !board.Cells.ContainsKey(target) && !board.Cells.ContainsKey(new Vector2Int(-1,-2)) && !board.Cells.ContainsKey(new Vector2Int(-1,-1)) && !board.Cells.ContainsKey(gap),
                "a shattering shot must take the crystal's cell before matching from it ("+lastMatch+")");
            Debug.Log("ECOSPHERE_SHOT_CONTACTS: crack and shatter beside the landing cell, alien expelled beside it, match before reflection, one hit per shot, shatter then match from the crystal's cell");
        }
    }

    public sealed class ShotContactSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-shotContactSmoke"))new GameObject("Shot contact checks").AddComponent<ShotContactSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            TestWorlds.Plain(1,3,"Shot contacts");
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Stone,SphereIds.Crystal);
            if(!prep.Begin.interactable)throw new Exception("Shot contacts: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckShotContacts();
            Debug.Log("ECOSPHERE_SHOT_CONTACTS_PASSED: every sphere a shot attaches to counts (crystal cracks/shatters, aliens expelled), matches count before reflections, one hit per shot");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
