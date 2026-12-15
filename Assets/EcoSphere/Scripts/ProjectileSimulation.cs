using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    public enum ShotContactKind { None, Wall, Sphere, Bottom, Ceiling, Blocker, Portal }
    // A horizontal opening facing down (the Wormhole): a shot whose centre crosses it heading up, within HalfWidth of Center, leaves
    // the Exit portal from below, heading down; one passing beside it, or crossing it heading down, flies on as if it weren't there.
    public readonly struct ShotPortal
    {
        public readonly Vector2 Center;
        public readonly float HalfWidth;
        public readonly int Exit;
        public ShotPortal(Vector2 center,float halfWidth,int exit){Center=center;HalfWidth=halfWidth;Exit=exit;}
        // Where a shot crossing `portals[index]` at `point` comes out, and its new heading: the same offset across the exit, mirrored
        // to head down, just below it.
        public static Vector2 Through(IReadOnlyList<ShotPortal> portals,int index,Vector2 point,ref Vector2 direction)
        {
            var entry=portals[index];var exit=portals[entry.Exit];
            direction=new Vector2(direction.x,-Mathf.Abs(direction.y));
            return exit.Center+new Vector2(point.x-entry.Center.x,-.0005f);
        }
    }
    // Something shots bounce off that isn't part of the board (a Defense Grid drone): a circle, already widened by the radius of
    // whatever is swept against it (a shot or a beam).
    public readonly struct ShotBlocker
    {
        public readonly Vector2 Center;
        public readonly float Radius;
        public ShotBlocker(Vector2 center,float radius){Center=center;Radius=radius;}
        // The first contact along a ray within `maximum`. A ray that starts inside (the blocker moved onto the shot) hits at once
        // unless it is already heading out.
        public bool Sweep(Vector2 origin,Vector2 direction,float maximum,out float distance)
        {
            Vector2 offset=origin-Center;distance=0;
            if(offset.sqrMagnitude<=Radius*Radius)return Vector2.Dot(offset,direction)<0;
            return BoardRules.Sweep(origin,direction,Center,Radius,maximum,out distance);
        }
        // The bounce normal at a point on (or inside) the blocker.
        public Vector2 NormalAt(Vector2 point,Vector2 direction){var n=point-Center;return n.sqrMagnitude>1e-8f ? n.normalized : -direction;}
    }
    public readonly struct ShotBounds
    {
        public readonly float Left,Right,Top,Bottom;
        // A ceiling the shot sticks to (Starfall) instead of a wall it bounces off.
        public readonly bool CeilingAttaches;
        public ShotBounds(float left,float right,float top,float bottom,bool ceilingAttaches=false){Left=left;Right=right;Top=top;Bottom=bottom;CeilingAttaches=ceilingAttaches;}
    }
    public readonly struct ShotContact
    {
        public readonly ShotContactKind Kind;
        public readonly float Distance;
        public readonly Vector2 Normal;
        public readonly int SphereIndex;
        // The sphere's index for a Sphere contact, the blocker's for a Blocker contact, the portal's for a Portal contact.
        public ShotContact(ShotContactKind kind,float distance,Vector2 normal,int index=-1){Kind=kind;Distance=distance;Normal=normal;SphereIndex=index;}
    }
    // How a traced path ended (Trace): the contact that stopped it (None when its length ran out) and the heading it arrived with.
    public sealed class ShotTraceEnd { public ShotContact Contact; public Vector2 Direction; }

    // Scene-independent swept collision shared by the live projectile and its aim prediction.
    public static class ProjectileSimulation
    {
        public const int MaximumContacts=12;
        public static ShotContact Sweep(Vector2 origin,Vector2 direction,float maximum,ShotBounds bounds,IReadOnlyList<Vector2> spheres,float radius,IReadOnlyList<ShotBlocker> blockers=null,IReadOnlyList<ShotPortal> portals=null)
        {
            float distance=maximum;Vector2 normal=Vector2.zero;var kind=ShotContactKind.None;int index=-1;
            void Wall(float candidate,Vector2 candidateNormal,ShotContactKind candidateKind)
            {
                if(candidate<0 || candidate>distance)return;
                distance=candidate;normal=candidateNormal;kind=candidateKind;
            }
            if(direction.x>.00001f)Wall((bounds.Right-origin.x)/direction.x,Vector2.left,ShotContactKind.Wall);
            else if(direction.x<-.00001f)Wall((bounds.Left-origin.x)/direction.x,Vector2.right,ShotContactKind.Wall);
            if(direction.y>.00001f)Wall((bounds.Top-origin.y)/direction.y,Vector2.down,bounds.CeilingAttaches ? ShotContactKind.Ceiling : ShotContactKind.Wall);
            else if(direction.y<-.00001f)Wall((bounds.Bottom-origin.y)/direction.y,Vector2.up,ShotContactKind.Bottom);
            if(spheres!=null)for(int i=0;i<spheres.Count;i++)
                if(BoardRules.Sweep(origin,direction,spheres[i],radius,distance,out float hit))
                {distance=hit;index=i;kind=ShotContactKind.Sphere;}
            if(blockers!=null)for(int i=0;i<blockers.Count;i++)
                if(blockers[i].Sweep(origin,direction,distance,out float hit) && (kind!=ShotContactKind.Blocker || hit<distance))
                {distance=hit;index=i;kind=ShotContactKind.Blocker;normal=blockers[i].NormalAt(origin+direction*hit,direction);}
            if(portals!=null && direction.y>.00001f)for(int i=0;i<portals.Count;i++)
            {
                float hit=(portals[i].Center.y-origin.y)/direction.y;
                if(hit<0 || hit>=distance || Mathf.Abs(origin.x+direction.x*hit-portals[i].Center.x)>portals[i].HalfWidth)continue;
                distance=hit;index=i;kind=ShotContactKind.Portal;normal=Vector2.zero;
            }
            return new ShotContact(kind,distance,normal,index);
        }
        // A shot field (Gravity, Magnet) bends the traced path in ShotField.StepLength steps, exactly as it bends the live shot.
        // Walls and blockers bounce the path; it ends at a sphere, the bottom or a sticking ceiling. Through a portal it goes on in
        // `beyond` (from the exit), if given; a second portal ends it. `end`, if given, reports how it ended; `contacts` caps the
        // bounces and portals followed (the full targeting line follows more than the normal one).
        public static List<Vector2> Trace(Vector2 origin,Vector2 direction,float length,ShotBounds bounds,IReadOnlyList<Vector2> spheres,float radius,List<Vector2> points,ShotField field=null,IReadOnlyList<ShotBlocker> blockers=null,IReadOnlyList<ShotPortal> portals=null,List<Vector2> beyond=null,ShotTraceEnd end=null,int contacts=MaximumContacts)
        {
            points.Clear();points.Add(origin);beyond?.Clear();direction.Normalize();
            if(end!=null){end.Contact=new ShotContact(ShotContactKind.None,0,Vector2.zero,-1);end.Direction=direction;}
            if(direction.sqrMagnitude<.5f)return points;
            var line=points;
            bool bending=field!=null && !field.IsEmpty;
            for(int bounce=0;bounce<contacts && length>.00001f;)
            {
                float step=bending ? Mathf.Min(length,ShotField.StepLength) : length;
                if(bending)direction=field.Bend(direction,origin,step);
                var contact=Sweep(origin,direction,step,bounds,spheres,radius,blockers,portals);
                origin+=direction*contact.Distance;line.Add(origin);length-=contact.Distance;
                if(end!=null){end.Contact=contact;end.Direction=direction;}
                if(contact.Kind==ShotContactKind.None)continue;
                if(contact.Kind==ShotContactKind.Portal)
                {
                    if(beyond==null || line==beyond)break;
                    origin=ShotPortal.Through(portals,contact.SphereIndex,origin,ref direction);line=beyond;line.Add(origin);bounce++;continue;
                }
                if(contact.Kind!=ShotContactKind.Wall && contact.Kind!=ShotContactKind.Blocker)break;
                direction=BoardRules.Reflect(direction,contact.Normal).normalized;bounce++;
            }
            return points;
        }
    }
    // Cache transformed centers until the cluster moves. Membership is refreshed from board data,
    // including same-count edits, without relying on scene objects or mutation notifications.
    public sealed class BoardCollisionSnapshot
    {
        readonly Dictionary<Vector2Int,Vector2> positions=new Dictionary<Vector2Int,Vector2>();
        readonly List<Vector2> centers=new List<Vector2>();
        readonly List<Vector2Int> cells=new List<Vector2Int>();
        Matrix4x4 previousMatrix;
        public IReadOnlyList<Vector2> Centers=>centers;
        public Vector2Int CellAt(int index)=>cells[index];
        public int TransformCount {get;private set;}
        // core: the core's centre, or null on a board without one (Starfall).
        public void Refresh(Dictionary<Vector2Int,int>.KeyCollection occupied,Matrix4x4 localToWorld,Vector2? core)
        {
            Begin(localToWorld,core);foreach(var cell in occupied)Add(cell,localToWorld);
        }
        public void Refresh(IReadOnlyList<Vector2Int> occupied,Matrix4x4 localToWorld,Vector2? core)
        {
            Begin(localToWorld,core);for(int i=0;i<occupied.Count;i++)Add(occupied[i],localToWorld);
        }
        void Begin(Matrix4x4 localToWorld,Vector2? core)
        {
            if(!previousMatrix.Equals(localToWorld)){positions.Clear();previousMatrix=localToWorld;}
            centers.Clear();cells.Clear();if(core.HasValue){centers.Add(core.Value);cells.Add(Vector2Int.zero);}
        }
        void Add(Vector2Int cell,Matrix4x4 localToWorld)
        {
            if(!positions.TryGetValue(cell,out var position))
            {position=localToWorld.MultiplyPoint3x4(BoardRules.Position(cell));positions.Add(cell,position);TransformCount++;}
            centers.Add(position);cells.Add(cell);
        }
    }
}
