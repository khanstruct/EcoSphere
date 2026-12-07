using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on an Ice Age level: a shot with no match frosts one sphere; with frost on the board a frosted sphere
        // freezes into a snowball; a snowball never joins a match; a shot ploughs through snowballs; a snowball breaking away
        // shatters in white with no points or elements.
        internal IEnumerator CheckIceAge()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Ice Age: "+message);}
            Expect(iceAge,"the level carries Ice Age");
            while(!ready || armBusy)yield return null;
            int freezes=0,breaks=0;
            void Count(AudioClip clip){if(clip==iceAge.freezeSound)freezes++;if(clip==iceAge.snowballSound)breaks++;}
            levelAudio.EffectPlayed+=Count;

            // 1. One of each type, so nothing can match: the shot frosts exactly one sphere.
            SetTestBoard("Ice Age",(1,0,SphereIds.Fire,false),(0,1,SphereIds.Stone,false),(-1,1,SphereIds.Water,false),(-1,0,SphereIds.Void,false),(0,-1,SphereIds.Ice,false));
            yield return RealShot(SphereIds.Sunlight,new Vector2Int(0,-1));
            while(!ready)yield return null;
            Expect(lastMatch==0 && Frostings==1 && board.Frosted.Count==1 && board.Snowballs.Count==0 && freezes==1,"a shot with no match frosts one sphere, to the freeze sound");
            Vector2Int frosted=default;foreach(var cell in board.Frosted)frosted=cell;
            var frost=visuals[frosted].transform.Find(FrostName);
            Expect(frost && frost.GetComponent<SpriteRenderer>().sprite==iceAge.frostOverlay && frost.GetComponent<SpriteRenderer>().color.a>.99f,"the frost overlay covers the frosted sphere");
            Expect(!IsHazarded(frosted),"a frosted sphere still counts as its type");
            CaptureGameplay("Ice-age-frost.png");

            // 2. With frost on the board (and the snowball roll forced), the frosted sphere freezes into a snowball.
            snowballChance=1;
            yield return RealShot(SphereIds.Sunlight,new Vector2Int(1,0));
            while(!ready)yield return null;
            Expect(lastMatch==0 && SnowballsFormed==1 && board.Snowballs.Contains(frosted) && !board.Frosted.Contains(frosted) && freezes==2,"the frosted sphere freezes into a snowball, to the freeze sound");
            Expect(visuals[frosted].name.StartsWith("Snowball") && !visuals[frosted].transform.Find(FrostName) && IsHazarded(frosted),"the snowball replaces the sphere's look and loses its type");
            CaptureGameplay("Ice-age-snowball.png");

            // 3. A snowball never joins a match: shot + Water + snowball(Water) + Water would be four, but only two touch.
            snowballChance=0;
            SetTestBoard("Ice Age split",(0,-1,SphereIds.Water,false),(-1,0,SphereIds.Water,false),(-2,1,SphereIds.Water,false),(0,1,SphereIds.Stone,false));
            MakeSnowballForTest(new Vector2Int(-1,0));
            yield return RealShot(SphereIds.Water,new Vector2Int(0,-1));
            while(!ready)yield return null;
            Expect(lastMatch==0 && board.Snowballs.Contains(new Vector2Int(-1,0)) && board.Cells.ContainsKey(new Vector2Int(-2,1)),"Waters joined only through a snowball don't match");

            // 4. A shot at the core ploughs through three snowballs in its path and settles beside the core.
            SetTestBoard("Ice Age plough",(1,-2,SphereIds.Water,false),(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Stone,false),(0,1,SphereIds.Stone,false),(-1,1,SphereIds.Void,false));
            foreach(var cell in new[]{new Vector2Int(1,-2),new Vector2Int(0,-1),new Vector2Int(1,-1)})MakeSnowballForTest(cell);
            int broken=SnowballsBroken,breaksBefore=breaks,lostBefore=lost,scoreBefore=score;LastSnowballBurstColor=Color.clear;
            var totals=(double[])Elements.Totals.Clone();
            yield return RealShotAt(SphereIds.Ice,()=>cluster.TransformPoint(Vector3.zero));
            while(!ready)yield return null;
            bool settled=false;foreach(var d in BoardRules.Directions)if(board.Cells.TryGetValue(d,out int type) && type==SphereIds.Ice)settled=true;
            Expect(SnowballsBroken==broken+3 && breaks==breaksBefore+3 && board.Snowballs.Count==0,"the shot breaks every snowball in its path, each to the snowball sound");
            Expect(settled && lost==lostBefore && score==scoreBefore && SameTotals(totals),"it flies on and settles beside the core; broken snowballs give no points or elements");
            Expect(LastSnowballBurstColor==iceAge.snowballBurstColor && iceAge.snowballBurstColor==Color.white,"snowballs shatter in white");

            // 5. A snowball hanging from a matched pair breaks away: it shatters, with no points or elements.
            SetTestBoard("Ice Age breakaway",(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Fire,false),(-1,-1,SphereIds.Water,false),(0,1,SphereIds.Stone,false),(-1,1,SphereIds.Void,false));
            MakeSnowballForTest(new Vector2Int(-1,-1));
            broken=SnowballsBroken;breaksBefore=breaks;scoreBefore=score;totals=(double[])Elements.Totals.Clone();
            yield return RealShot(SphereIds.Fire,new Vector2Int(1,-1));
            while(!ready)yield return null;
            var expected=new ElementLedger((double[])totals.Clone());for(int i=0;i<3;i++)expected.Add(Definition(SphereIds.Fire),ElementScoring.MatchRate(3));
            Expect(lastMatch==3 && lastRelease==1 && !board.Cells.ContainsKey(new Vector2Int(-1,-1)) && SnowballsBroken==broken+1 && breaks==breaksBefore+1,"the snowball breaks away from the match and shatters");
            Expect(score==scoreBefore+3*ElementScoring.MatchRate(3) && SameTotals(expected.Totals),"the broken-away snowball adds no points or elements");
            // 6. A Brick shot smashes a snowball (even one that was Metal) and takes its cell: it doesn't fly on.
            SetTestBoard("Ice Age brick",(1,-1,SphereIds.Metal,false),(1,0,SphereIds.Stone,false),(2,-1,SphereIds.Void,false));
            MakeSnowballForTest(new Vector2Int(1,-1));
            broken=SnowballsBroken;breaksBefore=breaks;int smashed=SpheresSmashed;
            yield return RealShot(SphereIds.Brick,new Vector2Int(1,-1));
            while(!ready)yield return null;
            Expect(SpheresSmashed==smashed+1 && SnowballsBroken==broken+1 && breaks==breaksBefore+1 && board.Cells.TryGetValue(new Vector2Int(1,-1),out int brickCell) && brickCell==SphereIds.Brick,
                "a Brick smashes a snowball to the snowball sound and takes its cell");
            levelAudio.EffectPlayed-=Count;
            CaptureGameplay("Ice-age.png");
            Debug.Log($"ECOSPHERE_ICE_AGE: {Frostings} frosted, {SnowballsFormed} snowballs formed, {SnowballsBroken} broken; snowballs never match and give nothing");

            bool SameTotals(double[] other){for(int i=0;i<other.Length;i++)if(Math.Abs(other[i]-Elements.Totals[i])>1e-9)return false;return true;}
        }

        // Turns a test-board sphere straight into a snowball (the real path is checked first).
        void MakeSnowballForTest(Vector2Int cell){board.Snowballs.Add(cell);FreezeIntoSnowball(cell);}
    }

    public sealed class IceAgeSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-iceAgeSmoke"))new GameObject("Ice Age checks").AddComponent<IceAgeSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Clear();record.modifiers.Add("ice-age");   // as a world that rolled it
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("ice-age"))throw new Exception("Ice Age: setup must list the Ice Age modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Ice Age: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckIceAge();
            Debug.Log("ECOSPHERE_ICE_AGE_PASSED: Glacier + Time unlocks Ice Age levels: frost after a missed match, snowballs that never match, ploughing shots and white shatters");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
