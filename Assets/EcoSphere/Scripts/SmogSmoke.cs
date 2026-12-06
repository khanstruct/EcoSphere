using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots on a Smog level: covered spheres are hidden under 4-5 churning clouds; a shot with no match spreads
        // one cloud to a neighbor; a shot beside a covered sphere bursts its smog and stops that shot's spread; covered spheres
        // still match.
        internal IEnumerator CheckSmog()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Smog: "+message);}
            Expect(smog,"the level must carry the Smog modifier");
            Expect(board.Smogged.Count>=smog.minimumCovered && board.Smogged.Count<=smog.maximumCovered && smogCovers.Count==board.Smogged.Count,
                $"a smog level starts with {smog.minimumCovered}-{smog.maximumCovered} covered spheres (got {board.Smogged.Count})");
            yield return null;
            foreach(var cell in board.Smogged)
            {
                var cover=smogCovers[cell];
                Expect(cover.CloudCount>=4 && cover.CloudCount<=5 && cover.Opaque,"each covered sphere carries 4 or 5 clouds over dense smog");
                Expect(Hidden(cell),"a covered sphere's own surface, icon and glow are hidden");
            }
            var first=new List<Vector2Int>(board.Smogged)[0];var cloud=smogCovers[first].transform.Find("Smog cloud 1");
            Vector3 was=cloud.localPosition;for(float t=0;t<.5f;t+=Time.deltaTime)yield return null;
            Expect((cloud.localPosition-was).sqrMagnitude>1e-6f,"the clouds drift");
            CaptureGameplay("Smog-level.png");
            while(!ready || armBusy)yield return null;
            var down=BoardRules.Directions[0];foreach(var d in BoardRules.Directions)if(BoardRules.Position(d).y<BoardRules.Position(down).y)down=d;
            void Cover(params Vector2Int[] cells){foreach(var cell in cells){board.Smogged.Add(cell);CoverWithSmog(cell,false);}}

            // 1. A shot below the column makes no match and clears nothing: the cloud at its top spreads to the sphere beneath.
            SetTestBoard("Smog spread",(down.x,down.y,SphereIds.Fire,false),(down.x*2,down.y*2,SphereIds.Water,false),(down.x*3,down.y*3,SphereIds.Void,false));
            Cover(down);
            int sounds=0;void Count(AudioClip clip){if(clip==smog.spreadSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            yield return RealShot(SphereIds.Ice,down*3);
            while(!ready)yield return null;
            Expect(sounds==1,"the smog sound plays as the smog spreads");
            Expect(LastSmogSpread.HasValue && LastSmogSpread.Value.from==down && LastSmogSpread.Value.to==down*2 && board.Smogged.SetEquals(new[]{down,down*2}) &&
                smogCovers.ContainsKey(down*2),"a shot with no match spreads the smog to one uncovered neighbor");
            for(float t=0;t<smog.spreadSeconds+.2f;t+=Time.deltaTime)yield return null;
            Expect(smogCovers[down*2].Opaque && Hidden(down*2),"spreading smog thickens until the sphere is hidden");

            // 2. A shot beside a covered sphere clears it, and that shot spreads no smog even with no match.
            SetTestBoard("Smog clear",(down.x,down.y,SphereIds.Fire,false),(down.x*2,down.y*2,SphereIds.Water,false),(down.x*3,down.y*3,SphereIds.Void,false));
            Cover(down,down*3);
            int bursts=SmogBursts;
            yield return RealShot(SphereIds.Ice,down*3);
            Expect(SmogBursts==bursts+1 && !board.Smogged.Contains(down*3) && !Hidden(down*3),"the shot bursts the smog beside it and shows the sphere");
            var burst=FindAnyObjectByType<SmogCover>(FindObjectsInactive.Exclude);bool scattering=false;
            foreach(var cover in FindObjectsByType<SmogCover>(FindObjectsSortMode.None))if(cover.Bursting)scattering=true;
            Expect(scattering && burst,"the cleared clouds burst outward");
            for(float t=0;t<smog.burstSeconds*.4f;t+=Time.deltaTime)yield return null;
            CaptureGameplay("Smog-burst.png");
            while(!ready)yield return null;
            Expect(!LastSmogSpread.HasValue && board.Smogged.SetEquals(new[]{down}),"clearing smog stops the spread that shot");
            levelAudio.EffectPlayed-=Count;
            Expect(sounds==1,"no smog sound when nothing spreads");
            bool gone=true;foreach(var cover in FindObjectsByType<SmogCover>(FindObjectsSortMode.None))if(cover.Bursting)gone=false;
            Expect(gone,"the burst clouds fade away");

            // 3. Covered spheres still match.
            SetTestBoard("Smog match",(down.x,down.y,SphereIds.Fire,false),(down.x*2,down.y*2,SphereIds.Water,false),(down.x*3,down.y*3,SphereIds.Water,false));
            Cover(down*2,down*3);
            yield return RealShot(SphereIds.Water,down*3);
            while(!ready)yield return null;
            Expect(!board.Cells.ContainsKey(down*2) && !board.Cells.ContainsKey(down*3) && board.Smogged.Count==0 && smogCovers.Count==0,
                "a match takes covered spheres too, and their smog goes with them");
            Debug.Log("ECOSPHERE_SMOG: covered spheres hidden under 4-5 drifting clouds; no-match shots spread one cloud; clearing bursts the smog and stops that shot's spread; covered spheres still match");
        }

        // Whether every renderer of the sphere itself (not its smog, not an alien on it) is hidden.
        bool Hidden(Vector2Int cell)
        {
            foreach(var renderer in visuals[cell].GetComponentsInChildren<Renderer>())
            {
                if(renderer.GetComponentInParent<SmogCover>() || renderer.GetComponentInParent<InfestedSphereVisual>() || renderer is LineRenderer)continue;
                if(renderer.enabled)return false;
            }
            return true;
        }
    }

    public sealed class SmogSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-smogSmoke"))new GameObject("Smog checks").AddComponent<SmogSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Remove("alien-infestation");if(!record.modifiers.Contains("smog"))record.modifiers.Add("smog");   // as a world that rolled it
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("smog"))throw new Exception("Smog: setup must list the Smog modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();foreach(int id in new[]{SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water})prep.AddSphere(id);
            if(!prep.Begin.interactable)throw new Exception("Smog: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckSmog();
            Debug.Log("ECOSPHERE_SMOG_PASSED: the Smog anomaly unlocks Smog; covered spheres are hidden under churning clouds, bursting when cleared; no-match shots spread it unless they cleared smog");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
