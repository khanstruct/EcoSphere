using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace EcoSphere
{
    public sealed partial class EcoSpherePrototype
    {
        // Real pointer shots aimed at the same cell past plain Stone, one Gravity sphere and a Gravity group: the shot curves
        // toward Gravity, more for the group, and the aim guide's curve matches the flight. Then the shared field rules.
        internal IEnumerator CheckShotField()
        {
            void Expect(bool value,string message){if(!value)throw new Exception("Shot field: "+message);}
            var target=new Vector2Int(0,-1);
            // Lateral travel (toward +x, where the field sits) away from the initial straight line, and how far the flight
            // strayed from the aim guide's predicted path, measured until the shot first touches something.
            IEnumerator Fly(int fieldType,int count,float[] result,int shotType=SphereIds.Stone)
            {
                var cells=new List<(int x,int y,int type,bool infested)>{(0,-1,SphereIds.Void,false)};
                var field=new[]{new Vector2Int(3,-3),new Vector2Int(4,-3),new Vector2Int(3,-2)};
                for(int i=0;i<count;i++)cells.Add((field[i].x,field[i].y,fieldType,false));
                SetTestBoard("Field test",cells.ToArray());
                yield return AimRealShot(shotType,target);
                for(float wait=0;wait<2 && !aim.enabled;wait+=Time.deltaTime)yield return null;   // the guide only traces once the ring has settled
                yield return null;
                var guide=new Vector3[aim.positionCount];aim.GetPositions(guide);
                Vector2 start=guide[0],heading=((Vector2)guide[1]-start).normalized;
                yield return ClickToFire();
                float lateral=0,stray=0;
                while(projectile)
                {
                    Vector2 at=projectile.transform.position;
                    lateral=Mathf.Max(lateral,(at.x-start.x)*heading.y-(at.y-start.y)*heading.x);   // signed: + is to the right of the line
                    if(Vector2.Dot(at-start,heading)>0 && at.y<=guide[guide.Length-1].y)stray=Mathf.Max(stray,DistanceToPolyline(at,guide));   // the guide stops at a set length
                    yield return null;
                }
                result[0]=lateral;result[1]=stray;result[2]=guide.Length;
                while(!ready)yield return null;
            }
            float[] plain=new float[3],single=new float[3],group=new float[3];
            yield return Fly(SphereIds.Stone,3,plain);
            yield return Fly(SphereIds.Gravity,1,single);
            yield return Fly(SphereIds.Gravity,3,group);
            Debug.Log($"ECOSPHERE_SHOT_FIELD: lateral pull plain {plain[0]:0.000}, one Gravity {single[0]:0.000}, three {group[0]:0.000}; guide stray {single[1]:0.000}/{group[1]:0.000}, guide points {plain[2]}/{single[2]}/{group[2]}");
            Expect(plain[0]<.02f,"without a field the shot must fly straight ("+plain[0]+")");
            Expect(single[0]>plain[0]+.05f,"one Gravity sphere must bend the shot toward it ("+single[0]+")");
            Expect(group[0]>single[0]*1.5f,"a Gravity group must bend harder than one sphere ("+group[0]+" vs "+single[0]+")");
            Expect(group[2]>plain[2],"the aim guide must trace the curve in small steps");
            Expect(single[1]<Radius*.25f && group[1]<Radius*.25f,"the shot must follow the aim guide's curve (stray "+single[1]+", "+group[1]+")");

            // Magnet: a group pushes a Stone shot away, a Metal shot passes the same group untouched, and a straight shot at a
            // lone magnet still connects with it.
            float[] pushed=new float[3],metal=new float[3];
            yield return Fly(SphereIds.Magnet,3,pushed);
            yield return Fly(SphereIds.Magnet,3,metal,SphereIds.Metal);
            Debug.Log($"ECOSPHERE_MAGNET_FIELD: lateral Stone past a Magnet group {pushed[0]:0.000} (pull side), Metal {metal[0]:0.000}; guide stray {pushed[1]:0.000}");
            float leftward=0;
            {
                // Measure the push the other way: how far the Stone shot moved left of its line.
                SetTestBoard("Field test",(0,-1,SphereIds.Void,false),(3,-3,SphereIds.Magnet,false),(4,-3,SphereIds.Magnet,false),(3,-2,SphereIds.Magnet,false));
                yield return AimRealShot(SphereIds.Stone,target);
                for(float wait=0;wait<2 && !aim.enabled;wait+=Time.deltaTime)yield return null;
                yield return null;
                var guide=new Vector3[aim.positionCount];aim.GetPositions(guide);Vector2 start=guide[0],heading=((Vector2)guide[1]-start).normalized;
                yield return ClickToFire();
                while(projectile){Vector2 at=projectile.transform.position;leftward=Mathf.Max(leftward,-((at.x-start.x)*heading.y-(at.y-start.y)*heading.x));yield return null;}
                while(!ready)yield return null;
            }
            Expect(leftward>.06f && pushed[0]<.02f,"a Magnet group must push a Stone shot away ("+leftward+" away, "+pushed[0]+" toward)");
            Expect(metal[0]<.005f,"a Metal shot must pass a Magnet group untouched ("+metal[0]+")");
            Expect(pushed[1]<Radius*.25f,"a pushed shot must follow the aim guide ("+pushed[1]+")");
            var lone=new Vector2Int(0,-3);
            SetTestBoard("Field test",(0,-1,SphereIds.Void,false),(0,-2,SphereIds.Void,false),(0,-3,SphereIds.Magnet,false));
            var before=new HashSet<Vector2Int>(board.Cells.Keys);
            yield return RealShot(SphereIds.Stone,lone);
            Vector2Int? landed=null;foreach(var cell in board.Cells.Keys)if(!before.Contains(cell))landed=cell;
            bool touching=false;if(landed.HasValue)foreach(var d in BoardRules.Directions)if(landed.Value+d==lone)touching=true;
            Expect(landed.HasValue && touching,"a straight shot at a lone magnet must still connect with it (landed "+landed+")");
            Debug.Log("ECOSPHERE_MAGNET_FIELD: pushed away "+leftward.ToString("0.000")+", straight shot landed beside the magnet at "+landed);

            // Shared rules: falloff, out of range, pushes, exemptions and hazards.
            var rules=new ShotField();rules.Add(Vector2.right,.25f,3.5f,1);
            Vector2 near=rules.Bend(Vector2.up,Vector2.zero,1),far=rules.Bend(Vector2.up,new Vector2(-3,0),1);
            Expect(near.x>0 && far==Vector2.up,"pull toward the source, nothing beyond the range");
            var push=new ShotField();push.Add(Vector2.right,-.25f,3.5f,1);Expect(push.Bend(Vector2.up,Vector2.zero,1).x<0,"a negative field pushes");
            var magnetLike=ScriptableObject.CreateInstance<SphereDefinition>();magnetLike.fieldStrength=-.1f;magnetLike.fieldRange=3;magnetLike.fieldIgnoresShotsContributing.Add(ElementId.Metal);
            Expect(!magnetLike.FieldActsOn(Definition(SphereIds.Metal)) && magnetLike.FieldActsOn(Definition(SphereIds.Fire)),"a field ignores shots contributing its exempt elements");
            Destroy(magnetLike);
            SetTestBoard("Field test",(3,-3,SphereIds.Gravity,true));
            Expect(FieldFor(SphereIds.Stone).IsEmpty,"a hazarded (infested) Gravity sphere exerts no field");
            SetTestBoard("Field test",(3,-3,SphereIds.Gravity,false));
            Expect(FieldFor(SphereIds.Stone).Count==1,"a Gravity sphere on the board exerts its field");
        }
        static float DistanceToPolyline(Vector2 point,Vector3[] line)
        {
            float best=float.PositiveInfinity;
            for(int i=1;i<line.Length;i++)
            {
                Vector2 a=line[i-1],b=line[i],ab=b-a;float t=ab.sqrMagnitude>0 ? Mathf.Clamp01(Vector2.Dot(point-a,ab)/ab.sqrMagnitude) : 0;
                best=Mathf.Min(best,(point-(a+ab*t)).magnitude);
            }
            return best;
        }
    }

    public sealed class ShotFieldSmoke : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod]
        static void Launch(){if(LaunchFlags.Has("-shotFieldSmoke"))new GameObject("Shot field checks").AddComponent<ShotFieldSmoke>();}
        IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject);yield return null;yield return null;
            TestWorlds.Plain(1,3,"Shot field");
            FindAnyObjectByType<SystemView>().OpenPlanet(3);yield return null;yield return null;
            var prep=FindAnyObjectByType<LevelPrepView>();prep.ChooseForTest(SphereIds.Stone,SphereIds.Void,SphereIds.Gravity,SphereIds.Magnet);
            if(!prep.Begin.interactable)throw new Exception("Shot field: setup cannot begin");
            prep.Begin.onClick.Invoke();yield return null;yield return null;
            var game=FindAnyObjectByType<EcoSpherePrototype>();
            for(float t=0;t<1.5f;t+=Time.deltaTime)yield return null;
            yield return game.CheckShotField();
            Debug.Log("ECOSPHERE_SHOT_FIELD_PASSED: real shots curve toward Gravity (harder for a group) and away from a Magnet group along the aim guide's curve; Metal passes magnets; a straight shot still connects with a lone magnet; falloff, range, pushes, exemptions and hazards");
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(0);
#endif
        }
    }
}
