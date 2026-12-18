using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on an Alien Hive level: the egg replaces the core and goes closed -> open (blinking eyes) ->
        // wide open (alien waiting) -> the alien leaps onto a sphere and the egg closes; a shot settling beside the core
        // closes the egg and knocks the waiting alien off.
        internal IEnumerator CheckHive()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Alien Hive: "+message);}
            Expect(hive && hiveEgg && infestation==hive.aliens,"the level must carry the hive, with the infestation species");
            Expect(board.Infested.Count>=hive.minimumInfested && board.Infested.Count<=hive.maximumInfested && aliens.Count==board.Infested.Count,
                $"a hive level starts with {hive.minimumInfested}-{hive.maximumInfested} aliens (got {board.Infested.Count})");
            foreach(var renderer in coreSphere.GetComponentsInChildren<Renderer>())
                Expect(renderer.enabled==(renderer.transform.IsChildOf(hiveEgg.transform)),"only the egg draws in the core's place");
            Expect(hiveEgg.Shown==HiveCycle.Stage.Closed && !hiveEgg.EyesVisible && EggSprite()==hive.closedEgg,"the egg starts closed");
            while(!ready || armBusy)yield return null;
            var played=new System.Collections.Generic.List<AudioClip>();levelAudio.EffectPlayed+=played.Add;
            int Plays(AudioClip clip)=>played.FindAll(c=>c==clip).Count;

            // A column hanging below the core: shots aimed at its lowest sphere settle away from the core.
            var down=BoardRules.Directions[0];foreach(var d in BoardRules.Directions)if(BoardRules.Position(d).y<BoardRules.Position(down).y)down=d;
            // Each shot starts from a fresh column so the board never grows toward the cannon; the hive's state is its own.
            IEnumerator ShootAway()
            {
                played.Clear();
                SetTestBoard("Hive column",(down.x,down.y,SphereIds.Fire,false),(down.x*2,down.y*2,SphereIds.Water,false),(down.x*3,down.y*3,SphereIds.Void,false));
                yield return RealShot(SphereIds.Ice,down*3);
                while(!ready)yield return null;
                Expect(!hiveCycle.AlienWaiting || hiveAlien,"a waiting alien is shown");
            }

            yield return ShootAway();
            Expect(hiveCycle.Current==HiveCycle.Stage.Open && hiveEgg.Shown==HiveCycle.Stage.Open && EggSprite()==hive.openEgg && hiveEgg.EyesVisible,
                "after the first shot the egg opens, with eyes inside");
            Expect(Plays(hive.stageSound)==1,"the egg sound plays as it opens");
            bool blinked=false;
            for(float t=0;t<hive.blinkInterval*(1+hive.blinkVariation)+.5f && !blinked;t+=Time.deltaTime){yield return null;blinked=hiveEgg.Blinking && hiveEgg.EyeOpenness<.6f;}
            Expect(blinked,"the eyes blink every few seconds");
            CaptureGameplay("Hive-open.png");

            yield return ShootAway();
            Expect(hiveCycle.AlienWaiting && EggSprite()==hive.wideOpenEgg && hiveAlien && hiveAlien.transform.parent==coreSphere.transform && !hiveEgg.EyesVisible,
                "after the next shot the egg opens wide with an alien on it");
            Expect(Plays(hive.stageSound)==1,"the egg sound plays as it opens wide");
            CaptureGameplay("Hive-waiting.png");
            var hatched=hiveAlien;

            yield return ShootAway();
            Expect(hiveCycle.Current==HiveCycle.Stage.Closed && EggSprite()==hive.closedEgg && !hiveAlien,"after the next shot the egg closes");
            Vector2Int landed=default;bool adopted=false;foreach(var pair in aliens)if(pair.Value==hatched){landed=pair.Key;adopted=true;}
            Expect(adopted && board.Infested.Contains(landed) && hatched.transform.parent==visuals[landed].transform,"the waiting alien leapt onto a sphere");
            bool besideEgg=Touches(landed,Vector2Int.zero);
            Expect(Plays(hive.stageSound)==1 && Plays(besideEgg ? hive.crawlSound : hive.leapSound)==1 && Plays(besideEgg ? hive.leapSound : hive.crawlSound)==0,
                "the egg sound plays as it closes, and the alien "+(besideEgg ? "crawls (alien-crawl)" : "leaps (alien-leap)"));

            yield return ShootAway();yield return ShootAway();
            Expect(hiveCycle.AlienWaiting && hiveAlien,"the cycle starts over: an alien waits again two shots later");
            var waiting=hiveAlien;

            // One sphere above the core; a shot aimed straight at the core settles beside it and strikes the egg.
            var up=BoardRules.Directions[0];foreach(var d in BoardRules.Directions)if(BoardRules.Position(d).y>BoardRules.Position(up).y)up=d;
            SetTestBoard("Hive cap",(up.x,up.y,SphereIds.Stone,false));
            played.Clear();
            yield return RealShotAt(SphereIds.Ice,()=>coreSphere.transform.position);
            while(!ready)yield return null;
            int hits=Plays(infestation.hitAudio);
            Expect(Plays(hive.stageSound)==1,"the egg sound plays once as the strike closes it (and not again at the turn's end)");
            levelAudio.EffectPlayed-=played.Add;
            Expect(hiveCycle.Current==HiveCycle.Stage.Closed && EggSprite()==hive.closedEgg && !hiveAlien && hits>0 && (!waiting || !waiting.transform.IsChildOf(coreSphere.transform)),
                "hitting the core closes the egg and knocks the waiting alien off (with the alien hit)");
            // An alien landing on a Landmine sets it off. Two shots bring an alien out; a Fire match then leaves the Landmine the only
            // sphere it can land on (the others are infested), and the hatch sets it off.
            yield return ShootAway();yield return ShootAway();
            Expect(hiveCycle.AlienWaiting && hiveAlien,"an alien waits again");
            var mineCell=new Vector2Int(1,-1);var mineDefinition=Definition(SphereIds.Landmine);
            SetTestBoard("Hive landmine",(1,-1,SphereIds.Landmine,false),(-1,0,SphereIds.Fire,false),(-2,0,SphereIds.Fire,false),(1,0,SphereIds.Water,true),(0,1,SphereIds.Water,true));
            int triggered=LandminesTriggered;played.Clear();levelAudio.EffectPlayed+=played.Add;
            yield return RealShot(SphereIds.Fire,new Vector2Int(-2,0));
            while(!ready && !failed)yield return null;
            levelAudio.EffectPlayed-=played.Add;
            Expect(!board.Cells.ContainsKey(new Vector2Int(-1,0)) && !board.Cells.ContainsKey(new Vector2Int(-2,0)),"the Fire shot matched away, clear of the Landmine");
            Expect(LandminesTriggered==triggered+1 && LastBlastCell==mineCell && !board.Cells.ContainsKey(mineCell),"the alien landing on the Landmine set it off");
            Expect(played.Contains(mineDefinition.fuseSound) && played.IndexOf(mineDefinition.blast.sound)>played.IndexOf(mineDefinition.fuseSound),"the landmine sound plays, then the explosion");
            Expect(!board.Cells.ContainsKey(new Vector2Int(1,0)) && board.Cells.ContainsKey(new Vector2Int(0,1)) && !aliens.ContainsKey(mineCell),
                "the blast takes the infested Water beside it and the alien on it; the Water out of reach stays");
            Debug.Log("ECOSPHERE_HIVE: closed, open (eyes blink), wide open, hatch onto a sphere; a core hit closes it and knocks the alien off; an alien landing on a Landmine sets it off");
        }
        Sprite EggSprite()=>hiveEgg.GetComponent<SpriteRenderer>().sprite;
    }

    public sealed class HiveSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-hiveSmoke"))new GameObject("Hive checks").AddComponent<HiveSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Remove("alien-infestation");if(!record.modifiers.Contains("alien-hive"))record.modifiers.Add("alien-hive");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("alien-hive"))throw new Exception("Alien Hive: setup must list the Alien Hive modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Alien Hive: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckHive();
            Debug.Log("ECOSPHERE_HIVE_PASSED: the reserved Alien Hive still plays when a world names it; the egg replaces the core and hatches an alien every third shot onto a sphere, and a core hit closes it");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
