using System;
using System.Collections;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // A Frozen Cluster level reads a turn of 0 from its world's rules. After a real shot the cluster tries to turn, straining a
        // few degrees to its sound, and snaps back to exactly where it was.
        internal IEnumerator CheckFrozenCluster()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Frozen Cluster: "+message);}
            Expect(preparedWorld.rules.rotationDegrees==0 && rotationDegrees==0,"the level reads no rotation from its world's rules");
            while(!ready || armBusy)yield return null;
            var before=cluster.rotation;float angle=spinAngle;
            Vector2Int target=default;float lowest=float.PositiveInfinity;
            foreach(var cell in board.Cells.Keys){float y=cluster.TransformPoint(BoardRules.Position(cell)).y;if(y<lowest){lowest=y;target=cell;}}
            int sounds=0;void Count(AudioClip clip){if(clip==frozenCluster.strainSound)sounds++;}
            levelAudio.EffectPlayed+=Count;
            yield return RealShot(loadedType,target);
            float peak=0,limit=Mathf.Abs(frozenCluster.strainDegrees)*(1+frozenCluster.tremble)+.05f;bool captured=false;
            while(!ready)
            {
                float away=Quaternion.Angle(before,cluster.rotation);peak=Mathf.Max(peak,away);
                Expect(away<=limit,"the cluster only strains a few degrees");
                if(!captured && away>Mathf.Abs(frozenCluster.strainDegrees)*.8f){CaptureGameplay("Frozen-cluster-strain.png");captured=true;}
                yield return null;
            }
            levelAudio.EffectPlayed-=Count;
            Expect(sounds==1,"the stationary-rotate sound plays with the attempt");
            Expect(peak>Mathf.Abs(frozenCluster.strainDegrees)*.8f,"the cluster visibly tries to turn");
            Expect(cluster.rotation==before && spinAngle==angle,"then snaps back to exactly where it was");
            Expect(Mathf.Abs(LastStrainSeconds-frozenCluster.strainSound.length)<.1f,$"the attempt lasts as long as its sound ({LastStrainSeconds:0.00}s for a {frozenCluster.strainSound.length:0.00}s sound)");
            CaptureGameplay("Frozen-cluster.png");
            Debug.Log($"ECOSPHERE_FROZEN: the cluster strained {peak:0.0} degrees over {LastStrainSeconds:0.00}s to its sound and snapped back");
        }
    }

    public sealed class FrozenClusterSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-frozenSmoke"))new GameObject("Frozen Cluster checks").AddComponent<FrozenClusterSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            var record=WorldLevels.Get(1,3);record.modifiers.Clear();record.modifiers.Add("frozen-cluster");   // as a world that rolled it
            WorldModifierRules.Apply(record,WorldCatalog.Current);
            if(record.rules.rotationDegrees!=0)throw new Exception("Frozen Cluster: the world must not turn");
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            if(!GameObject.Find("frozen-cluster"))throw new Exception("Frozen Cluster: setup must list the Frozen Cluster modifier");
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Fire,SphereIds.Void,SphereIds.Ice,SphereIds.Water);
            if(!prep.Begin.interactable)throw new Exception("Frozen Cluster: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckFrozenCluster();
            Debug.Log("ECOSPHERE_FROZEN_PASSED: Glacier + Glacier unlocks Frozen Cluster levels, where the cluster never turns");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
