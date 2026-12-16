using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A real pointer shot on a Singularity level: once it resolves (no match), spheres with a gap closer to the core slide into
        // it one at a time, each to the singularity sound, carrying their aliens; a freed Moon floating alone stays put.
        internal IEnumerator CheckSingularity()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Singularity: "+message);}
            Expect(singularity && SingularityMoves==0,"the level carries Singularity");
            while(!ready || armBusy)yield return null;
            var d=BoardRules.Directions;
            // Ring 1 holds three spheres on one side; three ring-2 spheres sit beside the empty side, and a Moon floats beyond a gap.
            var plant=d[3]+d[4];var ice=d[3]*2;var voidCell=d[2]+d[3];var moon=d[0]*4;
            SetTestBoard("Singularity",(d[0].x,d[0].y,SphereIds.Fire,false),(d[1].x,d[1].y,SphereIds.Water,false),(d[2].x,d[2].y,SphereIds.Stone,false),
                (voidCell.x,voidCell.y,SphereIds.Void,false),(ice.x,ice.y,SphereIds.Ice,false),(plant.x,plant.y,SphereIds.Plant,true),(moon.x,moon.y,SphereIds.Moon,false));
            Expect(board.Disconnected().Count==1 && board.Disconnected().Contains(moon),"only the Moon floats free");
            var typeOf=new Dictionary<GameObject,int>();var cellOf=new Dictionary<GameObject,Vector2Int>();
            foreach(var pair in visuals){typeOf.Add(pair.Value,board.Cells[pair.Key]);cellOf.Add(pair.Value,pair.Key);}
            var plantModel=visuals[plant];var moonModel=visuals[moon];
            yield return null;   // the old models go at the end of the frame
            CaptureGameplay("Singularity-before.png");

            // Fire a Water (nothing to match) at the Fire on the far side from the gaps.
            int sounds=0;void Count(AudioClip clip){if(clip==singularity.pullSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            yield return RealShot(SphereIds.Water,d[0]);
            while(SingularityMoves==0 && !ready)yield return null;
            for(float t=0;t<singularity.moveSeconds*.5f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Singularity-pull.png");
            while(!ready)yield return null;
            CaptureGameplay("Singularity-after.png");
            levelAudio.EffectPlayed-=Count;

            Expect(lastMatch==0,"the shot made no match");
            Expect(SingularityMoves>=2,$"spheres moved inward ({SingularityMoves})");
            Expect(sounds==SingularityMoves && SingularitySounds==SingularityMoves,$"the singularity sound plays once per move ({sounds} for {SingularityMoves} moves)");
            int moved=0;
            foreach(var pair in visuals)
            {
                Expect(pair.Value && ((Vector2)pair.Value.transform.localPosition-BoardRules.Position(pair.Key)).sqrMagnitude<.0001f,"every model settles on its cell");
                if(!typeOf.TryGetValue(pair.Value,out int type))continue;   // the shot
                Expect(type==board.Cells[pair.Key],"each model keeps its own type as it moves");
                var from=cellOf[pair.Value];
                if(from==pair.Key)continue;
                moved++;
                Expect(BoardRules.Ring(pair.Key)<BoardRules.Ring(from),"a sphere only ever moves closer to the core");
            }
            Expect(moved>=2,"the moved spheres' models went with them");
            Expect(!board.Cells.ContainsKey(plant) || visuals[plant]!=plantModel,"the infested Plant moved");
            foreach(var cell in board.Infested)Expect(visuals[cell]==plantModel && board.Cells[cell]==SphereIds.Plant && BoardRules.Ring(cell)==1,"the alien rode its Plant inward");
            Expect(visuals[moon]==moonModel && board.Cells[moon]==SphereIds.Moon,"the floating Moon stayed put");
            var loose=board.Disconnected();Expect(loose.Count==1 && loose.Contains(moon),"the pull cut nothing loose");
            Debug.Log($"ECOSPHERE_SINGULARITY: after a shot with no match, {SingularityMoves} spheres slid one ring inward one at a time, each to the singularity sound; the alien rode its Plant and the floating Moon stayed");
        }
    }

    public sealed class SingularitySmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-singularitySmoke"))new GameObject("Singularity checks").AddComponent<SingularitySmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Clear();record.modifiers.Add("singularity");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("singularity"))throw new Exception("Singularity: setup must list the Singularity modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Singularity: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckSingularity();
            Debug.Log("ECOSPHERE_SINGULARITY_PASSED: Gravity + Sunlight unlocks Singularity levels: after each shot, spheres slide inward one at a time to the singularity sound");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
