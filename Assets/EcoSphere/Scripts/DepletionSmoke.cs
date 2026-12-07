using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a Depletion level (with Ice Age, for snowballs): the counter on its panel at the bottom of the cannon starts at the world's
        // budget; a shot spends one; spheres breaking away (a snowball too) give one each back to the reload sound with a "+N";
        // a low count turns red; a last shot that breaks spheres away keeps the level going; a last shot that doesn't loses it.
        internal IEnumerator CheckDepletion()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Depletion: "+message);}
            Expect(depletion && shotCounter,"the level carries Depletion and shows its counter");
            while(!ready || armBusy)yield return null;
            Expect(StartingShots==DepletionBudget(depletion) && ShotsLeft==StartingShots && shotCounter.text==StartingShots.ToString(),$"the counter starts at the world's budget ({StartingShots})");
            // The panel sits at the bottom centre of the cannon, the count on it and the scanlines over the count; aiming leaves it put.
            Vector2 counter=shotCounter.transform.position,panel=shotPanel.transform.position,scan=shotScanlines.transform.position,cannon=gun.position;
            var counterRenderer=shotCounter.GetComponent<MeshRenderer>();
            Expect(shotPanel.sprite==depletion.panel && shotScanlines.sprite==depletion.scanlines && Vector2.Distance(counter,panel)<.01f && Vector2.Distance(scan,panel)<.01f &&
                Mathf.Abs(panel.x-cannon.x)<.05f && panel.y<cannon.y,$"the count shows on its panel at the bottom centre of the cannon (panel {panel}, count {counter}, scanlines {scan}, cannon {cannon})");
            Expect(shotPanel.sortingOrder<counterRenderer.sortingOrder && counterRenderer.sortingOrder<shotScanlines.sortingOrder && shotPanel.sortingOrder>CannonForegroundOrder,
                "the panel is drawn over the cannon, the count over the panel and the scanlines over the count");
            yield return AimRealShotAt(SphereIds.Fire,()=>gun.position+new Vector3(-3,2,0));
            Expect(Vector2.Distance(shotPanel.transform.position,panel)<.001f && Mathf.Abs(gun.eulerAngles.z)>1,"the panel stays put as the cannon aims");
            Expect(IsPowerupAmmo(LaserType) && !IsPowerupAmmo(SphereIds.Fire),"a power-up sphere (the Laser) never uses a shot");
            CaptureGameplay("Depletion-counter.png");
            int reloads=0;void Count(AudioClip clip){if(clip==depletion.reloadSound)reloads++;}
            levelAudio.EffectPlayed+=Count;
            bool refillShown=false,refillCaptured=false;

            // 1. A shot that makes no match spends one shot and gives nothing back.
            SetTestBoard("Depletion miss",(0,-1,SphereIds.Fire,false),(0,1,SphereIds.Stone,false));
            int before=ShotsLeft;
            yield return RealShot(SphereIds.Void,new Vector2Int(0,-1));
            while(!ready)yield return null;
            Expect(lastMatch==0 && ShotsLeft==before-1 && shotCounter.text==ShotsLeft.ToString() && reloads==0,"a shot spends one, and nothing comes back without a breakaway");

            // 2. A match that breaks away a snowball and the Water hanging from it: two shots back, to the reload sound.
            yield return BreakawayShot();
            Expect(refillShown,"the shots given back rise from the counter as +2");
            Expect(lastMatch==3 && lastRelease==2 && ShotsLeft==before-1-1+2 && ShotsGivenBack==2 && reloads==1,
                $"two spheres breaking away (one a snowball) give two shots back, to the reload sound ({ShotsLeft} left)");
            Expect(shotCounter.text==ShotsLeft.ToString() && shotCounter.color==depletion.counterColor,"the counter shows the new count");

            // 3. A low count turns red; a last shot that breaks spheres away keeps the level going.
            SetShotsForTest(1);
            Expect(shotCounter.color==depletion.lowColor,"a low count turns red");
            yield return BreakawayShot();
            Expect(!failed && ShotsLeft==2 && ready,"a last shot whose breakaway gives shots back keeps the level going");

            // 4. A last shot that gives nothing back loses the level.
            SetShotsForTest(1);
            SetTestBoard("Depletion last",(0,-1,SphereIds.Fire,false),(0,1,SphereIds.Stone,false));
            yield return RealShot(SphereIds.Void,new Vector2Int(0,-1));
            while(!failed && !ready)yield return null;
            Expect(failed && !ready && ShotsLeft==0 && shotCounter.text=="0" && status.text==DepletedMessage,"running out of shots before the world is complete loses it");
            levelAudio.EffectPlayed-=Count;
            CaptureGameplay("Depletion-out.png");
            Debug.Log($"ECOSPHERE_DEPLETION: {StartingShots} shots to start; {ShotsGivenBack} given back by breakaways; out of shots ends the level");

            IEnumerator BreakawayShot()
            {
                SetTestBoard("Depletion breakaway",(0,-1,SphereIds.Fire,false),(1,-1,SphereIds.Fire,false),(-1,-1,SphereIds.Water,false),(-2,-1,SphereIds.Water,false),
                    (0,1,SphereIds.Stone,false),(-1,1,SphereIds.Void,false));
                MakeSnowballForTest(new Vector2Int(-1,-1));
                yield return RealShot(SphereIds.Fire,new Vector2Int(1,-1));
                yield return null;
                var refill=GameObject.Find("Shot refill");refillShown=refill && refill.GetComponent<TMPro.TextMeshPro>().text=="+2";
                if(!refillCaptured){CaptureGameplay("Depletion-refill.png");refillCaptured=true;}
                while(!ready && !failed)yield return null;
            }
        }

        internal void SetShotsForTest(int shots){ShotsLeft=shots;ShowShots();}
    }

    public sealed class DepletionSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-depletionSmoke"))new GameObject("Depletion checks").AddComponent<DepletionSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=TestWorlds.Plain(1,3,"Depletion");record.modifiers.AddRange(new[]{"depletion","ice-age"});   // Ice Age for snowballs
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("depletion"))throw new Exception("Depletion: setup must list the Depletion modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Water,SphereIds.Stone);
            if(!prep.Begin.interactable)throw new Exception("Depletion: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckDepletion();
            Debug.Log("ECOSPHERE_DEPLETION_PASSED: Oil + Oil unlocks Depletion levels: a shot counter on the cannon, breakaways give shots back, running out loses");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
