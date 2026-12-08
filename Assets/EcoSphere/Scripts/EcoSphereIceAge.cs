using System.Collections;
using UnityEngine;
namespace EcoSphere
{
    // Ice Age in play (definition: IceAgeModifierDefinition; rules: IceAgeRules). The step comes once the shot has resolved,
    // before Chaos shuffles and the cluster turns. A snowball doesn't count as its type (IsHazarded), so fields, erosion,
    // deflector cracks and staying when freed ignore it, and it never matches (BoardRules.CanMatch).
    public sealed partial class EcoSpherePrototype
    {
        IceAgeModifierDefinition iceAge;
        System.Random iceAgeRandom;
        Material snowballMaterial;
        internal float snowballChance;   // from the definition; checks may set it to force a step
        internal int Frostings {get;private set;}
        internal int SnowballsFormed {get;private set;}
        internal int SnowballsBroken {get;private set;}
        internal Color LastSnowballBurstColor {get;private set;}
        const string FrostName="Frost";

        void ApplyIceAge()
        {
            if(preparedWorld==null)return;
            foreach(var modifier in preparedWorld.ModifierDefinitions)if(modifier is IceAgeModifierDefinition definition)iceAge=definition;
            if(!iceAge)return;
            iceAge.Validate();iceAgeRandom=new System.Random(preparedWorld.seed^0x1ce);snowballChance=iceAge.snowballChance;
            snowballMaterial=Surface(iceAge.snowballSurface);SphereShapes.ApplyFinish(snowballMaterial,SphereShape.Sphere);
        }

        bool IsSnowball(Vector2Int cell)=>board.Snowballs.Contains(cell);

        // After a round with no match (lost shots and an Orbit included), one sphere frosts over or freezes into a snowball.
        IEnumerator IceAgeTurn(bool matched)
        {
            if(!iceAge || matched)yield break;
            if(!IceAgeRules.TryAdvance(board,iceAgeRandom,snowballChance,cell=>IsNaturalPlacement(cell,board.Cells[cell]),out var cell,out bool snowball))yield break;
            if(levelAudio)levelAudio.PlayEffect(iceAge.freezeSound);
            if(snowball){FreezeIntoSnowball(cell);SnowballsFormed++;}
            else{yield return Frost(cell);Frostings++;}
        }

        // Frost spreads over the sphere (overlay fades in), above its icon.
        IEnumerator Frost(Vector2Int cell)
        {
            if(!visuals.TryGetValue(cell,out var visual) || !visual)yield break;
            var frost=FrostOverlay(visual);
            var color=frost.color;
            for(float t=0;t<iceAge.frostSeconds && frost;t+=Time.deltaTime){color.a=t/iceAge.frostSeconds;frost.color=color;yield return null;}
            if(frost){color.a=1;frost.color=color;}
        }

        SpriteRenderer FrostOverlay(GameObject visual)=>SpritePart(FrostName,iceAge.frostOverlay,visual.transform,new Vector3(0,0,-.5f*VisualScale),Radius*2*iceAge.frostSize,6);

        // The frosted sphere is replaced by a typeless snowball in the same cell.
        void FreezeIntoSnowball(Vector2Int cell)
        {
            if(visuals.TryGetValue(cell,out var old) && old)Destroy(old);
            visuals[cell]=MakeSnowball(cell);
        }
        GameObject MakeSnowball(Vector2Int cell)=>MakeSphereModel("Snowball "+cell,cluster,BoardRules.Position(cell),SphereShape.Sphere,snowballMaterial,iceAge.snowballSurface,iceAge.snowballTint,12);

        // A snowball breaks: white shards, its sound, no points or elements.
        void ShatterSnowball(Vector2Int cell)
        {
            SnowballsBroken++;
            LoseSphere(cell,iceAge ? iceAge.snowballSound : null);
        }

        // How a lost sphere bursts: a snowball in the Ice Age's colors, anything else as its definition says.
        (SphereBurst burst,Color color) LostBurst(Vector2Int cell,SphereDefinition definition)
        {
            if(iceAge && IsSnowball(cell)){LastSnowballBurstColor=iceAge.snowballBurstColor;return (iceAge.snowballBurst,iceAge.snowballBurstColor);}
            return (definition.lostBurst,definition.LostBurstColor);
        }

        void ClearIceForTest(){board.Frosted.Clear();board.Snowballs.Clear();}
    }
}
