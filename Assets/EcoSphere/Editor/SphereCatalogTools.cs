using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    public static class SphereCatalogTools
    {
        const string Folder = "Assets/EcoSphere/Data/Spheres";
        const string CatalogPath = "Assets/EcoSphere/Resources/SphereCatalog.asset";

        [MenuItem("EcoSphere/Configure Sphere Catalog")]
        public static void Configure()
        {
            Directory.CreateDirectory(Folder);
            Directory.CreateDirectory("Assets/EcoSphere/Resources");
            AssetDatabase.Refresh();
            var catalog = AssetDatabase.LoadAssetAtPath<SphereCatalog>(CatalogPath);
            if (!catalog)
            {
                catalog = ScriptableObject.CreateInstance<SphereCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }
            foreach (var seed in SphereSeeds.All) Add(catalog, seed);
            if (!catalog.recipeBook)
            {
                var book = AssetDatabase.LoadAssetAtPath<ElementRecipeBook>("Assets/EcoSphere/Data/ElementRecipes.asset");
                if (!book)
                {
                    book = ScriptableObject.CreateInstance<ElementRecipeBook>();
                    // Existing Sunlight artwork represents the solar discovery; no duplicate Sun type.
                    book.recipes.Add(new ElementRecipe { first = ElementId.Fire, second = ElementId.Void, output = catalog.Get(SphereIds.Sunlight) });
                    AssetDatabase.CreateAsset(book, "Assets/EcoSphere/Data/ElementRecipes.asset");
                }
                catalog.recipeBook = book;
            }
            SeedRecipe(catalog,ElementId.Ice,ElementId.Fire,SphereIds.Water);
            SeedRecipe(catalog,ElementId.Stone,ElementId.Water,SphereIds.Mud);
            RetireRecipe(catalog,ElementId.Water,ElementId.Mud);   // Life comes from Mud + Lightning or Mud + Spirit
            SeedRecipe(catalog,ElementId.Mud,ElementId.Lightning,SphereIds.Life);   // a spark in the primordial mud
            SeedRecipe(catalog,ElementId.Mud,ElementId.Spirit,SphereIds.Life);      // spirit breathed into the mud
            SeedRecipe(catalog,ElementId.Stone,ElementId.Magic,SphereIds.Crystal);
            SeedRecipe(catalog,ElementId.Human,ElementId.Void,SphereIds.Magic);
            // Plant + Spirit stood in for Forest + Spirit while Forest was not an element.
            RetireRecipe(catalog,ElementId.Plant,ElementId.Spirit);
            SeedRecipe(catalog,ElementId.Forest,ElementId.Spirit,SphereIds.Magic);
            RetireRecipe(catalog,ElementId.Air,ElementId.Life);   // the earlier Spirit recipe; Spirit now occurs naturally (SphereDefinition.naturalWeight)
            SeedRecipe(catalog,ElementId.Life,ElementId.Air,SphereIds.Bird);
            SeedRecipe(catalog,ElementId.Life,ElementId.Wind,SphereIds.Bird);
            SeedRecipe(catalog,ElementId.Lava,ElementId.Stone,SphereIds.Metal);
            SeedRecipe(catalog,ElementId.Air,ElementId.Air,SphereIds.Wind);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Air,SphereIds.Wind);
            SeedRecipe(catalog,ElementId.Fire,ElementId.Stone,SphereIds.Lava);
            SeedRecipe(catalog,ElementId.Stone,ElementId.Stone,SphereIds.Mountain);
            SeedRecipe(catalog,ElementId.Lava,ElementId.Water,SphereIds.Obsidian);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Lava,SphereIds.Volcano);
            SeedRecipe(catalog,ElementId.Air,ElementId.Fire,SphereIds.Lightning);
            SeedRecipe(catalog,ElementId.Wind,ElementId.Fire,SphereIds.Lightning);
            SeedRecipe(catalog,ElementId.Human,ElementId.Metal,SphereIds.Tools);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Void,SphereIds.Moon);
            SeedRecipe(catalog,ElementId.Fish,ElementId.Stone,SphereIds.Reptile);
            SeedRecipe(catalog,ElementId.Fish,ElementId.Mud,SphereIds.Reptile);
            SeedRecipe(catalog,ElementId.Reptile,ElementId.Life,SphereIds.Mammal);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Fire,SphereIds.Human);
            SeedRecipe(catalog,ElementId.Moon,ElementId.Void,SphereIds.Gravity);
            SeedRecipe(catalog,ElementId.Metal,ElementId.Lightning,SphereIds.Magnet);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Forest,SphereIds.Beast);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Human,SphereIds.Livestock);
            SeedRecipe(catalog,ElementId.Beast,ElementId.Human,SphereIds.Livestock);
            // Civilization is built from Brick now (the catalog blueprint); Human + Livestock makes Farm, and Human + Tools is
            // left for Mining.
            RetireRecipe(catalog,ElementId.Human,ElementId.Tools);
            RetireRecipe(catalog,ElementId.Human,ElementId.Livestock);
            SeedRecipe(catalog,ElementId.Brick,ElementId.Human,SphereIds.Civilization);
            SeedRecipe(catalog,ElementId.Farm,ElementId.Brick,SphereIds.Civilization);
            // Spheres from the catalog blueprint. Recipes whose ingredients have no element yet (Oil from Plankton or Fossil + Time,
            // Flower from Cactus + Water, Glacier from Island + Ice) wait for those spheres.
            SeedRecipe(catalog,ElementId.Sand,ElementId.Fire,SphereIds.Glass);
            SeedRecipe(catalog,ElementId.Sand,ElementId.Lightning,SphereIds.Glass);
            SeedRecipe(catalog,ElementId.Ice,ElementId.Storm,SphereIds.Blizzard);
            SeedRecipe(catalog,ElementId.Water,ElementId.Plant,SphereIds.Algae);
            SeedRecipe(catalog,ElementId.Mud,ElementId.Fire,SphereIds.Brick);
            SeedRecipe(catalog,ElementId.Plant,ElementId.Rainbow,SphereIds.Flower);
            SeedRecipe(catalog,ElementId.Water,ElementId.Water,SphereIds.Ocean);
            SeedRecipe(catalog,ElementId.Mud,ElementId.Plant,SphereIds.Swamp);
            SeedRecipe(catalog,ElementId.Human,ElementId.Plant,SphereIds.Farm);
            SeedRecipe(catalog,ElementId.Human,ElementId.Livestock,SphereIds.Farm);
            SeedRecipe(catalog,ElementId.Civilization,ElementId.Coal,SphereIds.Industry);
            SeedRecipe(catalog,ElementId.Civilization,ElementId.Oil,SphereIds.Industry);
            SeedRecipe(catalog,ElementId.Steam,ElementId.Tools,SphereIds.Industry);
            SeedRecipe(catalog,ElementId.Magic,ElementId.Crystal,SphereIds.LeyLines);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Ice,SphereIds.Glacier);
            SeedRecipe(catalog,ElementId.Insect,ElementId.Magic,SphereIds.Firefly);
            SeedRecipe(catalog,ElementId.Insect,ElementId.Fire,SphereIds.Firefly);
            SeedRecipe(catalog,ElementId.Insect,ElementId.Lightning,SphereIds.Firefly);
            SeedRecipe(catalog,ElementId.Magic,ElementId.LeyLines,SphereIds.Portal);
            SeedRecipe(catalog,ElementId.Void,ElementId.Gravity,SphereIds.Portal);
            // Robot is built from Technology with Metal, Industry or Spark (the revised catalog); Human + Technology no longer makes it.
            RetireRecipe(catalog,ElementId.Human,ElementId.Technology);
            SeedRecipe(catalog,ElementId.Metal,ElementId.Technology,SphereIds.Robot);
            SeedRecipe(catalog,ElementId.Industry,ElementId.Technology,SphereIds.Robot);
            SeedRecipe(catalog,ElementId.Spark,ElementId.Technology,SphereIds.Robot);
            // Foundations reachable from the starting spheres: Ice, Air and Plant had no source.
            SeedRecipe(catalog,ElementId.Void,ElementId.Stone,SphereIds.Ice);
            SeedRecipe(catalog,ElementId.Fire,ElementId.Sunlight,SphereIds.Air);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Water,SphereIds.Plant);
            SeedRecipe(catalog,ElementId.Life,ElementId.Sunlight,SphereIds.Plant);
            SeedRecipe(catalog,ElementId.Tools,ElementId.Lightning,SphereIds.Technology);
            SeedRecipe(catalog,ElementId.Wind,ElementId.Water,SphereIds.Storm);
            SeedRecipe(catalog,ElementId.Wind,ElementId.Lightning,SphereIds.Storm);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Storm,SphereIds.Rainbow);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Crystal,SphereIds.Rainbow);
            SeedRecipe(catalog,ElementId.Plant,ElementId.Plant,SphereIds.Forest);
            // Life + Water now makes Plankton, and Fish eats Plankton (the catalog blueprint).
            RetireRecipe(catalog,ElementId.Life,ElementId.Water);
            SeedRecipe(catalog,ElementId.Water,ElementId.Life,SphereIds.Plankton);
            SeedRecipe(catalog,ElementId.Plankton,ElementId.Plankton,SphereIds.Fish);
            SeedRecipe(catalog,ElementId.Plankton,ElementId.Life,SphereIds.Fish);
            SeedRecipe(catalog,ElementId.Life,ElementId.Plant,SphereIds.Insect);
            SeedRecipe(catalog,ElementId.Flower,ElementId.Life,SphereIds.Insect);
            SeedRecipe(catalog,ElementId.Swamp,ElementId.Life,SphereIds.Insect);
            SeedRecipe(catalog,ElementId.Sand,ElementId.Glass,SphereIds.Time);
            SeedRecipe(catalog,ElementId.Fire,ElementId.Water,SphereIds.Steam);
            SeedRecipe(catalog,ElementId.Plankton,ElementId.Time,SphereIds.Oil);
            SeedRecipe(catalog,ElementId.Stone,ElementId.Gravity,SphereIds.Meteor);
            SeedRecipe(catalog,ElementId.Ice,ElementId.Void,SphereIds.Meteor);
            SeedRecipe(catalog,ElementId.Lava,ElementId.Ocean,SphereIds.Island);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Ocean,SphereIds.Island);
            SeedRecipe(catalog,ElementId.Volcano,ElementId.Water,SphereIds.Island);
            SeedRecipe(catalog,ElementId.Island,ElementId.Ice,SphereIds.Glacier);
            SeedRecipe(catalog,ElementId.Plant,ElementId.Sand,SphereIds.Cactus);
            SeedRecipe(catalog,ElementId.Cactus,ElementId.Water,SphereIds.Flower);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Stone,SphereIds.Fossil);
            SeedRecipe(catalog,ElementId.Reptile,ElementId.Stone,SphereIds.Fossil);
            SeedRecipe(catalog,ElementId.Fossil,ElementId.Time,SphereIds.Oil);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Void,SphereIds.Starlight);
            SeedRecipe(catalog,ElementId.Human,ElementId.Starlight,SphereIds.Constellation);
            SeedRecipe(catalog,ElementId.Forest,ElementId.Time,SphereIds.Coal);
            SeedRecipe(catalog,ElementId.Forest,ElementId.Fire,SphereIds.Coal);
            SeedRecipe(catalog,ElementId.Mining,ElementId.Stone,SphereIds.Coal);
            SeedRecipe(catalog,ElementId.Human,ElementId.Tools,SphereIds.Mining);
            SeedRecipe(catalog,ElementId.Human,ElementId.Mining,SphereIds.Stone);
            SeedRecipe(catalog,ElementId.Water,ElementId.Magnet,SphereIds.Navigation);
            SeedRecipe(catalog,ElementId.Human,ElementId.Constellation,SphereIds.Navigation);
            SeedRecipe(catalog,ElementId.Navigation,ElementId.Metal,SphereIds.Magnet);
            SeedRecipe(catalog,ElementId.Meteor,ElementId.Civilization,SphereIds.UFO);
            SeedRecipe(catalog,ElementId.Portal,ElementId.Meteor,SphereIds.UFO);
            SeedRecipe(catalog,ElementId.Wind,ElementId.Stone,SphereIds.Sand);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Stone,SphereIds.Sand);   // restored: sun-baked stone
            // Spark: struck from Metal and Stone. Spark + Spark gathers into Lightning (Spark's sphere leads with Spark), and it
            // stands in for Lightning in three of Lightning's pairings: Oil catches Fire, Mud wakes into Life, Metal turns Magnet.
            SeedRecipe(catalog,ElementId.Metal,ElementId.Stone,SphereIds.Spark);
            SeedRecipe(catalog,ElementId.Spark,ElementId.Spark,SphereIds.Lightning);
            SeedRecipe(catalog,ElementId.Spark,ElementId.Oil,SphereIds.Fire);
            SeedRecipe(catalog,ElementId.Spark,ElementId.Mud,SphereIds.Life);
            SeedRecipe(catalog,ElementId.Spark,ElementId.Metal,SphereIds.Magnet);
            // Plasma: Fire past its limit (Fire + Lightning, Fire + Fire, Sunlight + Sunlight). It gathers back into Sunlight (Plasma +
            // Plasma, Plasma + Void) and discharges as Lightning in Air.
            SeedRecipe(catalog,ElementId.Fire,ElementId.Lightning,SphereIds.Plasma);
            SeedRecipe(catalog,ElementId.Fire,ElementId.Fire,SphereIds.Plasma);
            SeedRecipe(catalog,ElementId.Sunlight,ElementId.Sunlight,SphereIds.Plasma);
            SeedRecipe(catalog,ElementId.Plasma,ElementId.Plasma,SphereIds.Sunlight);
            SeedRecipe(catalog,ElementId.Plasma,ElementId.Void,SphereIds.Sunlight);
            SeedRecipe(catalog,ElementId.Plasma,ElementId.Air,SphereIds.Lightning);
            // Diamond: Coal pressed by Gravity, or Ice set by Magic. It cuts into Crystal (Magic), splits Sunlight into a Rainbow and
            // tips Metal into Tools.
            SeedRecipe(catalog,ElementId.Coal,ElementId.Gravity,SphereIds.Diamond);
            SeedRecipe(catalog,ElementId.Ice,ElementId.Magic,SphereIds.Diamond);
            SeedRecipe(catalog,ElementId.Diamond,ElementId.Magic,SphereIds.Crystal);
            SeedRecipe(catalog,ElementId.Diamond,ElementId.Sunlight,SphereIds.Rainbow);
            SeedRecipe(catalog,ElementId.Diamond,ElementId.Metal,SphereIds.Tools);
            // Dust: Stone or Sand worn by Air. It settles back into Stone, wets into Mud, drifts into Sand under Sunlight or in the
            // Ocean; Sand wets into Mud too.
            SeedRecipe(catalog,ElementId.Stone,ElementId.Air,SphereIds.Dust);
            SeedRecipe(catalog,ElementId.Sand,ElementId.Air,SphereIds.Dust);
            SeedRecipe(catalog,ElementId.Dust,ElementId.Water,SphereIds.Mud);
            SeedRecipe(catalog,ElementId.Dust,ElementId.Ocean,SphereIds.Sand);
            SeedRecipe(catalog,ElementId.Dust,ElementId.Dust,SphereIds.Stone);
            SeedRecipe(catalog,ElementId.Dust,ElementId.Sunlight,SphereIds.Sand);
            SeedRecipe(catalog,ElementId.Sand,ElementId.Water,SphereIds.Mud);
            // The revised catalog (Docs/EcoSphere Sphere Catalog Revised.xlsx): extra recipes, mostly looping back into existing spheres.
            SeedRecipe(catalog,ElementId.Spark,ElementId.Coal,SphereIds.Fire);
            SeedRecipe(catalog,ElementId.Ice,ElementId.Lava,SphereIds.Water);
            SeedRecipe(catalog,ElementId.Tools,ElementId.Spark,SphereIds.Technology);
            SeedRecipe(catalog,ElementId.Life,ElementId.Magic,SphereIds.Spirit);      // Spirit still occurs naturally too
            SeedRecipe(catalog,ElementId.Life,ElementId.LeyLines,SphereIds.Spirit);
            SeedRecipe(catalog,ElementId.Fossil,ElementId.Magic,SphereIds.Spirit);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Fire,SphereIds.Volcano);
            SeedRecipe(catalog,ElementId.Mountain,ElementId.Mountain,SphereIds.Moon);
            SeedRecipe(catalog,ElementId.Swamp,ElementId.Fish,SphereIds.Reptile);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Tools,SphereIds.Human);
            SeedRecipe(catalog,ElementId.Mammal,ElementId.Technology,SphereIds.Human);
            SeedRecipe(catalog,ElementId.Moon,ElementId.Moon,SphereIds.Gravity);
            SeedRecipe(catalog,ElementId.Obsidian,ElementId.Spark,SphereIds.Magnet);
            SeedRecipe(catalog,ElementId.Forest,ElementId.Life,SphereIds.Beast);
            SeedRecipe(catalog,ElementId.Insect,ElementId.Plant,SphereIds.Flower);
            SeedRecipe(catalog,ElementId.Starlight,ElementId.LeyLines,SphereIds.Constellation);
            // Stand-in visualizer colors are only for elements without a sphere; drop any whose element has gained one.
            catalog.InvalidateIndexes();catalog.elementColors.RemoveAll(entry=>catalog.ElementAppearance(entry.element));
            // Bursts when lost without points: sand crumbles in its own color, crystal shatters in purple.
            SeedLostBurst(catalog,SphereIds.Sand,SphereBurst.Crumble,Color.clear);
            SeedLostBurst(catalog,SphereIds.Crystal,SphereBurst.Shatter,new Color32(155,90,235,255));
            SeedLostBurst(catalog,SphereIds.Glass,SphereBurst.Shatter,Color.clear);
            SeedSmashing(catalog);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            catalog.Validate();
            Debug.Log($"ECOSPHERE_SPHERE_CATALOG_CONFIGURED: {catalog.spheres.Count} definitions, shared artwork, contributions and colors");
        }

        // Shared import settings for a sphere's art folder: the icon is a transparent sprite, the surface a repeating texture.
        // Sphere art that does not follow Art/Spheres/<Label>/<label>-{surface,icon}-v1.png (paths relative to Art/).
        static readonly Dictionary<int,(string surface,string icon)> ArtOverrides=new Dictionary<int,(string,string)>
        {
            {SphereIds.Stone,("Spheres/Stone/stone-surface-v2.png","Spheres/Stone/stone-icon-v3.png")},
            {SphereIds.Fish,("Spheres/Water/water-surface-v1.png","Spheres/Fish/fish-icon-v2.png")},   // Fish swims in Water's surface
            {SphereIds.Glacier,("Spheres/Glacier/glacier-surface-v1.png","Spheres/Glacier/glacier-icon-v2.png")},
            {SphereIds.Plankton,("Spheres/Water/water-surface-v1.png","Spheres/Plankton/plankton-icon-v1.png")},   // drifting in Water's surface
            {SphereIds.Insect,("Spheres/Flower/flower-surface-v1.png","Spheres/Insect/insect-icon-v1.png")},     // in Flower's grass
            {SphereIds.Time,("Spheres/Sand/sand-surface-v1.png","Spheres/Time/time-icon-v1.png")},              // the sands of time
            {SphereIds.Steam,("Spheres/Fire/fire-surface-v1.png","Spheres/Steam/steam-icon-v1.png")},
            {SphereIds.Meteor,("Spheres/Void/void-surface-v1.png","Spheres/Meteor/meteor-icon-v1.png")},
            {SphereIds.Island,("Spheres/Ocean/ocean-surface-v1.png","Spheres/Island/island-icon-v1.png")},
            {SphereIds.Cactus,("Spheres/Sand/sand-surface-v1.png","Spheres/Cactus/cactus-icon-v1.png")},
            {SphereIds.Fossil,("Spheres/Stone/stone-surface-v1.png","Spheres/Fossil/fossil-icon-v1.png")},   // Stone's original brown dirt
            {SphereIds.Starlight,("Spheres/Void/void-surface-v1.png","Spheres/Starlight/starlight-icon-v1.png")},
            {SphereIds.Constellation,("Spheres/Void/void-surface-v1.png","Spheres/Constellation/constellation-icon-v1.png")},
            {SphereIds.Coal,("Spheres/Stone/stone-surface-v2.png","Spheres/Coal/coal-icon-v1.png")},
            {SphereIds.Mining,("Spheres/Metal/metal-surface-v2.png","Spheres/Mining/mining-icon-v1.png")},
            {SphereIds.Navigation,("Spheres/Ocean/ocean-surface-v1.png","Spheres/Navigation/navigation-icon-v1.png")},
            {SphereIds.UFO,("Spheres/Void/void-surface-v1.png","Spheres/UFO/ufo-icon-v1.png")},
            {SphereIds.Civilization,("Spheres/Civilization/civilization-surface-v1.png","Spheres/Civilization/civilization-icon-v2.png")},   // house icon, distinct from Sand
            {SphereIds.Bird,("Spheres/Bird/bird-surface-v1.png","Spheres/Bird/bird-icon-v2.png")},   // the red bird (v2) icon
            {SphereIds.Mountain,("Spheres/Stone/stone-surface-v2.png","Spheres/Mountain/mountain-icon-v1.png")},   // Stone's surface, tinted pale purple (surfaceTint)
            {SphereIds.Rainbow,("Spheres/Rainbow/rainbow-surface-v1.png","Spheres/Rainbow/rainbow-icon-v2.png")},   // the v2 icon
            {SphereIds.Lava,("Spheres/Lava/lava-surface-v1.png","Spheres/Lava/lava-icon-v2.png")},   // the v2 icon
            {SphereIds.Metal,("Spheres/Metal/metal-surface-v2.png","Spheres/Metal/metal-icon-v1.png")},   // the v2 surface
            {SphereIds.Spark,("Spheres/Spark/spark-surface-v1.png","Spheres/Spark/spark-icon-v2.png")},   // surface: Lightning's, lightened 30% toward white
            // Power-up spheres keep their art with the other power-ups'.
            {SphereIds.Laser,("Powerups/laser-surface-v1.png","Powerups/laser-icon-v3.png")},
            {SphereIds.Bomb,("Spheres/Fire/fire-surface-v1.png","Powerups/bomb-ammo-v1.png")},   // a flat badge: the surface stays hidden
            {SphereIds.Prismatic,("Spheres/Rainbow/rainbow-surface-v1.png","Powerups/prismatic-shot-ammo-v1.png")},   // a flat badge too
            {SphereIds.Morph,("Spheres/Spirit/spirit-surface-v1.png","Powerups/morph-ammo-v1.png")},   // a flat badge too
            {SphereIds.Landmine,("Spheres/Fire/fire-surface-v1.png","Powerups/landmine-ammo-v1.png")},   // a flat badge too
            {SphereIds.TimeBomb,("Spheres/Fire/fire-surface-v1.png","Powerups/timebomb-ammo-v1.png")},   // a flat badge too
            {SphereIds.PlasmaBeam,("Spheres/Technology/technology-surface-v1.png","Powerups/plasma-beam-ammo-v1.png")},   // a flat badge too
            {SphereIds.ArcBeam,("Spheres/Lightning/lightning-surface-v1.png","Powerups/arc-beam-ammo-frame-1-v1.png")},   // a flat badge flickering through its frames
        };

        // Flickering badges (SphereDefinition.badgeFrames): every picture, the icon first (paths relative to Art/).
        static readonly Dictionary<int,string[]> BadgeFrameArt=new Dictionary<int,string[]>
        {
            {SphereIds.ArcBeam,new[]{"Powerups/arc-beam-ammo-frame-1-v1.png","Powerups/arc-beam-ammo-frame-2-v1.png","Powerups/arc-beam-ammo-frame-3-v1.png"}},
        };

        // The one place that picks a sphere's surface and icon: the default folder files, Core's art, or an ArtOverrides entry; and a
        // flickering badge's pictures (BadgeFrameArt).
        static void AssignArt(SphereDefinition definition,int id,string label,SphereRole role)
        {
            string stem="Spheres/"+label+"/"+FileStem(label);
            string surfacePath=stem+"-surface-v1.png",iconPath=stem+"-icon-v1.png";
            if(role==SphereRole.Core){surfacePath="Core/core-surface-v2.png";iconPath="Core/core-halo-v1.png";}
            else if(ArtOverrides.TryGetValue(id,out var overrideArt)){surfacePath=overrideArt.surface;iconPath=overrideArt.icon;}
            // An icon not yet imported as a sprite (new art) imports as a 256 px transparent one.
            if(AssetImporter.GetAtPath("Assets/EcoSphere/Art/"+iconPath) is TextureImporter icon && icon.textureType!=TextureImporterType.Sprite)AnomalyTools.ImportImage("Assets/EcoSphere/Art/"+iconPath);
            definition.surface=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/EcoSphere/Art/"+surfacePath);
            definition.icon=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/EcoSphere/Art/"+iconPath);
            if(!BadgeFrameArt.TryGetValue(id,out var frames))return;
            definition.badgeFrames=new Sprite[frames.Length];
            for(int i=0;i<frames.Length;i++)
            {
                string path="Assets/EcoSphere/Art/"+frames[i];
                if(AssetImporter.GetAtPath(path) is TextureImporter frame && frame.textureType!=TextureImporterType.Sprite)AnomalyTools.ImportImage(path);
                definition.badgeFrames[i]=AssetDatabase.LoadAssetAtPath<Sprite>(path) ?? throw new System.Exception("Missing badge frame "+path);
            }
        }
        internal const string CrystalCracksArt="Assets/EcoSphere/Art/Spheres/Crystal/crystal-cracks-v1.png";
        // Crystal cracks on its first hit (showing its cracks overlay) and shatters on the next.
        public static void ConfigureCrystalDamage()
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(CrystalCracksArt) ?? throw new Exception("Missing crystal cracks art");
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;
            importer.mipmapEnabled=false;importer.maxTextureSize=256;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            var crystal=SphereCatalog.Current.Get(SphereIds.Crystal);
            crystal.deflectedHits=1;crystal.damagedOverlay=AssetDatabase.LoadAssetAtPath<Sprite>(CrystalCracksArt);
            EditorUtility.SetDirty(crystal);AssetDatabase.SaveAssets();
        }
        // A flickering badge with a picture lost (not yet imported as a sprite, say), or none assigned.
        static bool MissingBadgeFrame(int id,SphereDefinition definition)=>BadgeFrameArt.ContainsKey(id) && (definition.badgeFrames==null || Array.Exists(definition.badgeFrames,frame=>!frame));
        // Re-applies the art table to an existing sphere asset (seeding only fills new ones), e.g. after its icon changes.
        public static void ReapplyArt(int id)
        {
            var sphere=SphereCatalog.Current.Get(id);
            AssignArt(sphere,id,sphere.name,sphere.role);
            if(!sphere.surface || !sphere.icon)throw new Exception(sphere.name+": art missing after re-applying the art table");
            EditorUtility.SetDirty(sphere);AssetDatabase.SaveAssets();
        }

        // A folder may hold only some of the art (Fish has an icon and borrows Water's surface); at least one file must exist.
        // A sphere's art file prefix: its folder label in lower case, except where the files spell it out (Ley Lines).
        static readonly Dictionary<string,string> FileStems=new Dictionary<string,string>{{"LeyLines","ley-lines"}};
        static string FileStem(string label)=>FileStems.TryGetValue(label,out var stem) ? stem : label.ToLowerInvariant();
        public static void ImportSphereArt(string label,string version="v1")
        {
            AssetDatabase.Refresh();
            string stem="Assets/EcoSphere/Art/Spheres/"+label+"/"+FileStem(label)+"-";
            int imported=0;
            foreach(string kind in new[]{"surface","icon"})
            {
                var importer=(TextureImporter)AssetImporter.GetAtPath(stem+kind+"-"+version+".png");
                if(!importer)continue;
                imported++;
                importer.textureType=kind=="icon" ? TextureImporterType.Sprite : TextureImporterType.Default;
                importer.spriteImportMode=SpriteImportMode.Single;importer.maxTextureSize=256;
                importer.alphaIsTransparency=kind=="icon";importer.mipmapEnabled=kind=="surface";
                importer.wrapMode=kind=="surface" ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            if(imported==0)throw new Exception("Missing "+label+" art ("+version+")");
        }

        // A stand-in visualizer color for an element without a sphere. Skipped once the element has a namesake sphere.
        static void SeedElementColor(SphereCatalog catalog,ElementId element,Color color)
        {
            catalog.InvalidateIndexes();
            if(catalog.ElementAppearance(element) || catalog.elementColors.Exists(entry=>entry.element==element))return;
            catalog.elementColors.Add(new ElementColorEntry{element=element,color=color});
        }

        // Gives an existing sphere asset its authored natural weight while it has none (later Inspector edits stay).
        public static void SeedNaturalWeight(int id)
        {
            var sphere=SphereCatalog.Current.Get(id);float weight=SphereSeeds.Get(id).naturalWeight;
            if(sphere.naturalWeight>0 || weight<=0)return;
            sphere.naturalWeight=weight;EditorUtility.SetDirty(sphere);AssetDatabase.SaveAssets();
        }
        // Re-applies the authored namesake and contributions to an existing sphere asset (seeding only fills new ones).
        // Re-applies a sphere's seeded extras (glow, shape, behaviour) to an existing asset, e.g. after a glow is added to its seed.
        // A sphere's voice moved to another clip (Lightning to electrosphere): re-apply its seed's voice over the stored one.
        public static void ReapplyVoice(int id)
        {
            var sphere=SphereCatalog.Current.Get(id);string voice=SphereSeeds.Get(id).voice;
            sphere.resourceVoice=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/Voice/"+voice+".mp3");
            if(!sphere.resourceVoice)throw new Exception(sphere.name+": voice "+voice+" missing from Audio/Voice");
            EditorUtility.SetDirty(sphere);AssetDatabase.SaveAssets();
        }
        public static void ReapplyExtras(int id)
        {
            var sphere=SphereCatalog.Current.Get(id);
            SphereSeeds.Get(id).extra?.Invoke(sphere);EditorUtility.SetDirty(sphere);AssetDatabase.SaveAssets();
        }
        public static void ReseedSphere(int id,ElementId namesake)
        {
            var sphere=SphereCatalog.Current.Get(id);
            sphere.namesakeElement=namesake;SphereSeeds.Get(id).ApplyContributions(sphere);
            SphereCatalog.Current.InvalidateIndexes();EditorUtility.SetDirty(sphere);AssetDatabase.SaveAssets();
        }

        public const string BrickDescription = "Sturdy fired brick that smashes through most anything it hits.";
        const string OldBrickDescription = "Fired mud hardens into brick, laying the groundwork for the first great walls and cities. Smashes most spheres it hits.";
        // Brick smashes the first sphere it hits; Brick and Metal resist it; Crystal and Glass shatter and Sand slips away with their
        // own sounds. Seeded once, while Brick has no smash sound yet, so later Inspector edits stay.
        static void SeedSmashing(SphereCatalog catalog)
        {
            var brick = catalog.Get(SphereIds.Brick);
            if (brick.description == OldBrickDescription) { brick.description = BrickDescription; EditorUtility.SetDirty(brick); }
            if (brick.smashSound) return;
            AudioClip Clip(string file) => AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/" + file) ?? throw new Exception("Missing sound " + file);
            brick.smashesOnImpact = true; brick.smashSound = Clip("brick-break.mp3"); brick.smashBurst = SphereBurst.Crumble;
            foreach (int id in new[] { SphereIds.Brick, SphereIds.Metal }) catalog.Get(id).resistsSmash = true;
            catalog.Get(SphereIds.Crystal).smashedSound = catalog.Get(SphereIds.Glass).smashedSound = Clip("crystal-breaking.mp3");
            catalog.Get(SphereIds.Sand).smashedSound = Clip("sandfall.mp3");
            foreach (int id in new[] { SphereIds.Brick, SphereIds.Metal, SphereIds.Crystal, SphereIds.Glass, SphereIds.Sand }) EditorUtility.SetDirty(catalog.Get(id));
        }

        // Sets an authored lost-sphere burst on an existing sphere only while it is still unset, so later Inspector edits stay.
        static void SeedLostBurst(SphereCatalog catalog,int id,SphereBurst burst,Color color)
        {
            var sphere=catalog.Get(id);if(sphere.lostBurst!=SphereBurst.None)return;
            sphere.lostBurst=burst;sphere.lostBurstColor=color;EditorUtility.SetDirty(sphere);
        }

        static void RetireRecipe(SphereCatalog catalog,ElementId first,ElementId second)
        {
            var pair=new ElementPair(first,second);
            if(catalog.recipeBook.recipes.RemoveAll(recipe=>new ElementPair(recipe.first,recipe.second).Equals(pair))==0)return;
            catalog.recipeBook.InvalidateIndex();EditorUtility.SetDirty(catalog.recipeBook);
        }

        static void SeedRecipe(SphereCatalog catalog,ElementId first,ElementId second,int output)
        {
            if(catalog.recipeBook.TryCombine(first,second,out _))return;
            catalog.recipeBook.recipes.Add(new ElementRecipe{first=first,second=second,output=catalog.Get(output)});
            catalog.recipeBook.InvalidateIndex();EditorUtility.SetDirty(catalog.recipeBook);
        }

        // Seeds a new sphere asset from its SphereSeeds entry; an existing asset keeps its Inspector edits.
        static void Add(SphereCatalog catalog, SphereSeed seed)
        {
            string path = Folder + "/" + seed.label + ".asset";
            var definition = AssetDatabase.LoadAssetAtPath<SphereDefinition>(path);
            if (!definition)
            {
                definition = ScriptableObject.CreateInstance<SphereDefinition>();
                definition.id = seed.id; definition.namesakeElement = seed.element; definition.displayName = seed.displayName ?? seed.label; definition.color = seed.color;
                definition.category = seed.category; definition.description = seed.description; definition.naturalWeight = seed.naturalWeight;
                definition.role = seed.role; definition.selectable = seed.role == SphereRole.Element;
                definition.availableAtStart = seed.starter;
                seed.extra?.Invoke(definition);
                seed.ApplyContributions(definition);
                AssignArt(definition, seed.id, seed.label, seed.role);
                AssetDatabase.CreateAsset(definition, path);
            }
            // Art replaced by a newer version (the old file deleted): pick it up again from the art table.
            else if (!definition.surface || !definition.icon || MissingBadgeFrame(seed.id, definition)) { AssignArt(definition, seed.id, seed.label, seed.role); EditorUtility.SetDirty(definition); }
            if (!catalog.spheres.Contains(definition)) catalog.spheres.Add(definition);
            // Seed missing assignments without replacing designer-authored clips.
            if (!definition.resourceVoice && seed.voice != null)
            {
                definition.resourceVoice = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EcoSphere/Audio/Voice/" + seed.voice + ".mp3");
                EditorUtility.SetDirty(definition);
            }
        }

        static double TotalWeight(SphereDefinition sphere)
        { double sum=sphere.unallocatedWeight; foreach(var entry in sphere.contributions) sum+=entry.amount; return sum; }

        [MenuItem("EcoSphere/Validate Sphere Catalog")]
        public static void Validate()
        {
            var catalog = SphereCatalog.Current;
            catalog.Validate();
            void Expect(bool value, string message) { if (!value) throw new Exception("Sphere catalog: " + message); }
            var audio=GameAudioSettings.Current;audio.Validate();
            int voiceMinimum=audio.minimumMatchedSpheresForVoice;
            try
            {
                foreach(int minimum in new[]{voiceMinimum,voiceMinimum+2})
                {
                    audio.minimumMatchedSpheresForVoice=minimum;
                    foreach(var sphere in catalog.spheres)if(sphere.AmmoEligible && sphere.resourceVoice)
                    {
                        Expect(!LevelAudio.MatchVoice(sphere.id,minimum-1),sphere.displayName+" voice below minimum");
                        Expect(LevelAudio.MatchVoice(sphere.id,minimum)==sphere.resourceVoice,sphere.displayName+" voice at adjustable minimum");
                    }
                }
            }
            finally{audio.minimumMatchedSpheresForVoice=voiceMinimum;}
            int voicePoints=LevelAudio.SphereVoiceMinimumPoints;
            var candidates=new Dictionary<int,int>{{SphereIds.Fire,voicePoints},{SphereIds.Void,voicePoints-1}};
            Expect(LevelAudio.ResolutionVoice(candidates)==catalog.Get(SphereIds.Fire).resourceVoice,"one qualifying type must keep its voice");
            candidates[SphereIds.Void]=voicePoints;
            Expect(LevelAudio.ResolutionVoice(candidates)==audio.ecosphere,"two qualifying types must replace individual voices with EcoSphere");
            candidates.Clear();candidates[SphereIds.Mud]=voicePoints*3;
            Expect(LevelAudio.ResolutionVoice(candidates)==catalog.Get(SphereIds.Mud).resourceVoice,"mixed contributions must not invent multiple qualifying sphere types");
            foreach (var sphere in catalog.spheres)
            {
                Expect(sphere.surface.width <= 256 && sphere.surface.height <= 256 && sphere.icon.texture.width <= 256 && sphere.icon.texture.height <= 256,
                    sphere.displayName + " exceeds the imported 256px limit");
                var totals = new double[Enum.GetValues(typeof(ElementId)).Length];
                sphere.AddContributions(totals, ElementScoring.Breakaway);
                foreach (var entry in sphere.contributions)
                    Expect(totals[(int)entry.element] == (!sphere.Contributes ? 0 : ElementScoring.Breakaway * (entry.amount / TotalWeight(sphere))), sphere.displayName + " breakaway amount");
            }
            // Readable yields come from contributions: largest share first, unallocated units omitted, Core empty.
            Expect(catalog.Get(SphereIds.Ice).ContributionSummary()=="Ice 50% · Water 25%","Ice contribution summary");
            Expect(catalog.Get(SphereIds.Mud).ContributionSummary()=="Mud 50% · Water 25% · Stone 25%","Mud contribution summary");
            Expect(catalog.Get(SphereIds.Core).ContributionSummary()=="","Core must not list contributions");
            var crystal=catalog.Get(SphereIds.Crystal);
            Expect(crystal.shape==SphereShape.Crystal && crystal.AmmoEligible && !crystal.availableAtStart && crystal.TotalContributionUnits==4 &&
                crystal.ContributionSummary()=="Crystal 50% · Stone 25% · Magic 25%","Crystal identity, shape and 1 Stone / 1 Magic / 2 Crystal");
            Expect(crystal.resourceVoice && crystal.resourceVoice.name=="latisphere" && LevelAudio.MatchVoice(SphereIds.Crystal,voiceMinimum)==crystal.resourceVoice && !LevelAudio.MatchVoice(SphereIds.Crystal,voiceMinimum-1),"Crystal must use latisphere at the shared large-match threshold");
            Expect(crystal.deflectedHits==1 && crystal.damagedOverlay && crystal.damagedOverlay.texture.name=="crystal-cracks-v1" && crystal.deflectSound && crystal.deflectSound.name=="crystal-hit" && crystal.breakSound && crystal.breakSound.name=="crystal-breaking","Crystal deflects (and cracks on) one hit with crystal-hit, then breaks with crystal-breaking");
            Expect(ShotDeflection.Resolve(crystal,SphereIds.Fire,0)==ShotImpact.Deflect && ShotDeflection.Resolve(crystal,SphereIds.Fire,1)==ShotImpact.Break &&
                ShotDeflection.Resolve(crystal,SphereIds.Crystal,0)==ShotImpact.Attach && ShotDeflection.Resolve(catalog.Get(SphereIds.Stone),SphereIds.Fire,5)==ShotImpact.Attach,"deflection rule: one deflection, the next hit breaks, same type and ordinary spheres attach");
            Expect(catalog.recipeBook.TryCombine(ElementId.Magic,ElementId.Stone,out var crystalRecipe) && crystalRecipe==crystal,"Stone + Magic must unlock Crystal");
            var magic=catalog.Get(SphereIds.Magic);
            Expect(catalog.ElementAppearance(ElementId.Magic)==magic && catalog.ElementColor(ElementId.Magic)==magic.color && !catalog.elementColors.Exists(entry=>entry.element==ElementId.Magic) &&
                catalog.ElementColor(ElementId.Crystal)==crystal.color,"element colors: namesake Magic and Crystal, no stale stand-in color");
            var civilization=catalog.Get(SphereIds.Civilization);
            Expect(civilization.namesakeElement==ElementId.Civilization && civilization.color==(Color)new Color32(232,183,114,255) && civilization.category==SphereCategory.Technology &&
                civilization.AmmoEligible && !civilization.availableAtStart && civilization.surface && civilization.icon &&
                civilization.ContributionSummary()=="Civilization 50% · Human 25%" && civilization.unallocatedWeight==1 && civilization.TotalContributionUnits==4,
                "Civilization identity: sandstone, Technology category, 2 Civilization / 1 Human / 1 Null, art");
            Expect(civilization.icon.texture.name=="civilization-icon-v2" && civilization.surface.name=="civilization-surface-v1","Civilization must use its house icon (v2) and v1 surface");
            Expect(civilization.resourceVoice && civilization.resourceVoice.name=="politosphere" && LevelAudio.MatchVoice(SphereIds.Civilization,voiceMinimum)==civilization.resourceVoice,"Civilization must use politosphere");
            var stone=catalog.Get(SphereIds.Stone);Expect(stone.icon.texture.name=="stone-icon-v3" && stone.surface.name=="stone-surface-v2","Stone must use its v3 icon");
            Expect(catalog.recipeBook.TryCombine(ElementId.Brick,ElementId.Human,out var civilizationFromBrick) && civilizationFromBrick==civilization &&
                catalog.recipeBook.TryCombine(ElementId.Farm,ElementId.Brick,out var civilizationFromFarm) && civilizationFromFarm==civilization &&
                catalog.recipeBook.TryCombine(ElementId.Tools,ElementId.Human,out var mining) && mining.id==SphereIds.Mining,"Brick + Human and Farm + Brick must unlock Civilization; Human + Tools makes Mining");
            // Spheres from the catalog blueprint: art (256 px at most), voice, and the namesake leading its own sphere (Blizzard and
            // Algae are boosters with none); each is made by the recipes below.
            var blueprint=new (int id,string voice,(ElementId,ElementId)[] recipes)[]
            {
                (SphereIds.Glass,"latisphere",new[]{(ElementId.Sand,ElementId.Fire),(ElementId.Sand,ElementId.Lightning)}),
                (SphereIds.Blizzard,"cryosphere",new[]{(ElementId.Ice,ElementId.Storm)}),
                (SphereIds.Algae,"florasphere",new[]{(ElementId.Water,ElementId.Plant)}),
                (SphereIds.Oil,"chronosphere",new[]{(ElementId.Plankton,ElementId.Time),(ElementId.Fossil,ElementId.Time)}),
                (SphereIds.Brick,"politosphere",new[]{(ElementId.Mud,ElementId.Fire)}),
                (SphereIds.Flower,"florasphere",new[]{(ElementId.Plant,ElementId.Rainbow),(ElementId.Cactus,ElementId.Water)}),
                (SphereIds.Cactus,"florasphere",new[]{(ElementId.Plant,ElementId.Sand)}),
                (SphereIds.Fossil,"lithosphere",new[]{(ElementId.Mammal,ElementId.Stone),(ElementId.Reptile,ElementId.Stone)}),
                (SphereIds.Starlight,"heliosphere",new[]{(ElementId.Sunlight,ElementId.Void)}),
                (SphereIds.Constellation,"stellarsphere",new[]{(ElementId.Human,ElementId.Starlight),(ElementId.Starlight,ElementId.LeyLines)}),
                (SphereIds.Coal,"lithosphere",new[]{(ElementId.Forest,ElementId.Time),(ElementId.Forest,ElementId.Fire),(ElementId.Mining,ElementId.Stone)}),
                (SphereIds.Mining,"ferrosphere",new[]{(ElementId.Human,ElementId.Tools)}),
                (SphereIds.Navigation,"stellarsphere",new[]{(ElementId.Water,ElementId.Magnet),(ElementId.Human,ElementId.Constellation)}),
                (SphereIds.UFO,"stellarsphere",new[]{(ElementId.Meteor,ElementId.Civilization),(ElementId.Portal,ElementId.Meteor)}),
                (SphereIds.Ocean,"hydrosphere",new[]{(ElementId.Water,ElementId.Water)}),
                (SphereIds.Swamp,"pelitosphere",new[]{(ElementId.Mud,ElementId.Plant)}),
                (SphereIds.Farm,"politosphere",new[]{(ElementId.Human,ElementId.Plant),(ElementId.Human,ElementId.Livestock)}),
                (SphereIds.Industry,"ferrosphere",new[]{(ElementId.Civilization,ElementId.Coal),(ElementId.Civilization,ElementId.Oil),(ElementId.Steam,ElementId.Tools)}),
                (SphereIds.LeyLines,"arcanosphere",new[]{(ElementId.Magic,ElementId.Crystal)}),
                (SphereIds.Glacier,"cryosphere",new[]{(ElementId.Mountain,ElementId.Ice),(ElementId.Island,ElementId.Ice)}),
                (SphereIds.Firefly,"biosphere",new[]{(ElementId.Insect,ElementId.Magic),(ElementId.Insect,ElementId.Fire),(ElementId.Insect,ElementId.Lightning)}),
                (SphereIds.Portal,"arcanosphere",new[]{(ElementId.Magic,ElementId.LeyLines),(ElementId.Void,ElementId.Gravity)}),
                (SphereIds.Robot,"technosphere",new[]{(ElementId.Metal,ElementId.Technology),(ElementId.Industry,ElementId.Technology),(ElementId.Spark,ElementId.Technology)}),
                (SphereIds.Plankton,"biosphere",new[]{(ElementId.Water,ElementId.Life)}),
                (SphereIds.Time,"chronosphere",new[]{(ElementId.Sand,ElementId.Glass)}),
                (SphereIds.Steam,"atmosphere",new[]{(ElementId.Fire,ElementId.Water)}),
                (SphereIds.Meteor,"stellarsphere",new[]{(ElementId.Stone,ElementId.Gravity),(ElementId.Ice,ElementId.Void)}),
                (SphereIds.Island,"lithosphere",new[]{(ElementId.Lava,ElementId.Ocean),(ElementId.Mountain,ElementId.Ocean),(ElementId.Volcano,ElementId.Water)}),
                (SphereIds.Insect,"biosphere",new[]{(ElementId.Life,ElementId.Plant),(ElementId.Flower,ElementId.Life),(ElementId.Swamp,ElementId.Life)}),
            };
            foreach(var entry in blueprint)
            {
                var sphere=catalog.Get(entry.id);
                Expect(sphere && sphere.surface && sphere.icon && sphere.surface.width<=256 && sphere.icon.texture.width<=256 && sphere.resourceVoice && sphere.resourceVoice.name==entry.voice && sphere.AmmoEligible && !sphere.availableAtStart,
                    "blueprint sphere "+entry.id+" needs its art, "+entry.voice+" voice and a place in setup");
                if(sphere.HasNamesake)
                {
                    int lead=sphere.contributions.Find(c=>c.element==sphere.namesakeElement).amount;
                    Expect(sphere.contributions.TrueForAll(c=>c.element==sphere.namesakeElement || c.amount<lead),sphere.displayName+" must give most of its own element");
                }
                foreach(var (first,second) in entry.recipes)Expect(catalog.recipeBook.TryCombine(first,second,out var made) && made==sphere,first+" + "+second+" must make "+sphere.displayName);
            }
            Expect(magic.namesakeElement==ElementId.Magic && magic.color==(Color)new Color32(53,203,182,255) && magic.category==SphereCategory.Beyond && magic.AmmoEligible && !magic.availableAtStart &&
                magic.ContributionSummary()=="Magic 75% · Void 25%" && magic.unallocatedWeight==0 && magic.resourceVoice && magic.resourceVoice.name=="arcanosphere","Magic identity: turquoise, Beyond, 3 Magic / 1 Void, arcanosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Void,ElementId.Human,out var magicRecipe) && magicRecipe==magic &&
                catalog.recipeBook.TryCombine(ElementId.Spirit,ElementId.Forest,out var spiritRecipe) && spiritRecipe==magic && !catalog.recipeBook.TryCombine(ElementId.Plant,ElementId.Spirit,out _),
                "Human + Void and Forest + Spirit must both unlock Magic; the Plant + Spirit stand-in is retired");
            var technology=catalog.Get(SphereIds.Technology);
            Expect(technology.namesakeElement==ElementId.Technology && technology.color==(Color)new Color32(13,152,237,255) && technology.category==SphereCategory.Technology && technology.AmmoEligible && !technology.availableAtStart &&
                technology.ContributionSummary()=="Technology 50% · Civilization 25%" && technology.unallocatedWeight==1 && technology.resourceVoice && technology.resourceVoice.name=="technosphere","Technology identity: electric blue, Technology, 1 Civilization / 2 Technology / 1 Null, technosphere");
            foreach(var recipe in catalog.recipeBook.recipes)if(recipe.output==technology)Expect(recipe.first==ElementId.Tools || recipe.second==ElementId.Tools,"Technology is made from Tools (with Lightning or Spark)");
            Expect(catalog.recipeBook.TryCombine(ElementId.Lightning,ElementId.Tools,out var techLightning) && techLightning==technology && catalog.recipeBook.TryCombine(ElementId.Spark,ElementId.Tools,out var techSpark) && techSpark==technology,"Tools + Lightning and Tools + Spark must unlock Technology");
            var spirit=catalog.Get(SphereIds.Spirit);
            Expect(spirit.namesakeElement==ElementId.Spirit && spirit.color==(Color)new Color32(168,230,194,255) && spirit.category==SphereCategory.Beyond && spirit.AmmoEligible && !spirit.availableAtStart &&
                spirit.ContributionSummary()=="Spirit 50% · Magic 25% · Void 25%" && spirit.unallocatedWeight==0 && spirit.resourceVoice && spirit.resourceVoice.name=="ectosphere","Spirit identity: mint, Beyond, 1 Magic / 2 Spirit / 1 Void, ectosphere");
            foreach (var (first, second) in new[] { (ElementId.Life, ElementId.Magic), (ElementId.Life, ElementId.LeyLines), (ElementId.Fossil, ElementId.Magic) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var spiritFrom) && spiritFrom == spirit, first + " + " + second + " must unlock Spirit (it also occurs naturally)");
            Expect(!catalog.recipeBook.TryCombine(ElementId.Life,ElementId.Air,out var lifeAir) || lifeAir!=spirit,"Air + Life no longer unlocks Spirit");
            Expect(spirit.OccursNaturally,"Spirit must be able to occur naturally");
            foreach(var other in catalog.spheres)Expect(other.naturalWeight==0 || other.AmmoEligible,other.displayName+": only collectable spheres can occur naturally");
            var bird=catalog.Get(SphereIds.Bird);
            Expect(bird.namesakeElement==ElementId.Bird && bird.color==(Color)new Color32(120,190,245,255) && bird.category==SphereCategory.Life && bird.AmmoEligible && !bird.availableAtStart &&
                bird.surface && bird.surface.name=="bird-surface-v1" && bird.icon && bird.icon.texture.name=="bird-icon-v2" &&
                bird.ContributionSummary()=="Bird 50% · Life 25% · Air 25%" && bird.unallocatedWeight==0 && bird.resourceVoice && bird.resourceVoice.name=="biosphere",
                "Bird identity: light blue, Life, v2 bird icon, 2 Bird / 1 Life / 1 Air, biosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Air,ElementId.Life,out var birdFromAir) && birdFromAir==bird &&
                catalog.recipeBook.TryCombine(ElementId.Wind,ElementId.Life,out var birdFromWind) && birdFromWind==bird,"Life + Air and Life + Wind must unlock Bird");
            var metal=catalog.Get(SphereIds.Metal);
            Expect(metal.namesakeElement==ElementId.Metal && metal.color==(Color)new Color32(90,97,112,255) && metal.category==SphereCategory.Basic && metal.AmmoEligible && !metal.availableAtStart &&
                metal.surface && metal.surface.name=="metal-surface-v2" && metal.icon && metal.icon.texture.name=="metal-icon-v1" &&
                metal.ContributionSummary()=="Metal 50%" && metal.unallocatedWeight==2 && metal.resourceVoice && metal.resourceVoice.name=="ferrosphere" && metal.OccursNaturally,
                "Metal identity: dark gray, Basic, 2 Metal / 2 Null, ferrosphere, occurs naturally");
            Expect(catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Lava,out var metalFrom) && metalFrom==metal,"Lava + Stone must unlock Metal");
            var wind=catalog.Get(SphereIds.Wind);
            Expect(wind.namesakeElement==ElementId.Wind && wind.color==(Color)new Color32(220,214,245,255) && wind.category==SphereCategory.Weather && wind.AmmoEligible && !wind.availableAtStart &&
                wind.surface && wind.surface.name=="wind-surface-v1" && wind.icon && wind.icon.texture.name=="wind-icon-v1" &&
                wind.ContributionSummary()=="Wind 50% · Air 25%" && wind.unallocatedWeight==1 && wind.resourceVoice && wind.resourceVoice.name=="atmosphere" && !wind.OccursNaturally,
                "Wind identity: pale lavender-white, Weather, 2 Wind / 1 Air / 1 Null, atmosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Air,ElementId.Air,out var windFrom) && windFrom==wind && catalog.recipeBook.TryCombine(ElementId.Air,ElementId.Sunlight,out var windFromSun) && windFromSun==wind,"Air + Air and Sunlight + Air must unlock Wind");
            Expect(catalog.ElementAppearance(ElementId.Wind)==wind && !catalog.elementColors.Exists(entry=>entry.element==ElementId.Wind),"Wind's sphere must supply its element color");
            var lava=catalog.Get(SphereIds.Lava);
            Expect(lava.namesakeElement==ElementId.Lava && lava.color==(Color)new Color32(204,42,20,255) && lava.category==SphereCategory.Basic && lava.AmmoEligible && !lava.availableAtStart &&
                lava.surface && lava.surface.name=="lava-surface-v1" && lava.icon && lava.icon.texture.name=="lava-icon-v2" && lava.unlit && lava.glowStrength>0 &&
                lava.ContributionSummary()=="Lava 50% · Fire 25%" && lava.unallocatedWeight==1 && lava.resourceVoice && lava.resourceVoice.name=="pyrosphere",
                "Lava identity: deep red-orange, Basic, self-lit with an orange glow, 2 Lava / 1 Fire / 1 Null, pyrosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Fire,out var lavaFrom) && lavaFrom==lava,"Fire + Stone must unlock Lava");
            Expect(catalog.ElementAppearance(ElementId.Lava)==lava && !catalog.elementColors.Exists(entry=>entry.element==ElementId.Lava),"Lava's sphere must supply its element color");
            var mountain=catalog.Get(SphereIds.Mountain);
            Expect(mountain.namesakeElement==ElementId.Mountain && mountain.color==(Color)new Color32(168,147,214,255) && mountain.category==SphereCategory.Basic && mountain.AmmoEligible && !mountain.availableAtStart &&
                mountain.surface==stone.surface && mountain.surfaceTint==(Color)new Color32(255,222,255,255) && mountain.icon && mountain.icon.texture.name=="mountain-icon-v1" &&
                mountain.ContributionSummary()=="Mountain 50% · Stone 25%" && mountain.unallocatedWeight==1 && mountain.resourceVoice && mountain.resourceVoice.name=="lithosphere",
                "Mountain identity: pale purple, Basic, Stone's surface tinted pale purple, 2 Mountain / 1 Stone / 1 Null, lithosphere");
            foreach(var other in catalog.spheres)Expect(other==mountain || other.surfaceTint==Color.white,other.displayName+": only Mountain tints its surface for now");
            Expect(catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Stone,out var mountainFrom) && mountainFrom==mountain,"Stone + Stone must unlock Mountain");
            var mountainProfile=PlanetStatCatalog.Current.elements.Find(x=>x.element==ElementId.Mountain);
            Expect(mountainProfile!=null && mountainProfile.effects.Exists(e=>e.stat==PlanetStat.TerrainRuggedness && e.amount>0) && mountainProfile.effects.Exists(e=>e.stat==PlanetStat.SurfaceWater && e.amount<0),"Mountain must raise the land out of the sea and make it rugged");
            {
                double[] World(ElementId land){var totals=new double[ElementComposition.Capacity];totals[(int)ElementId.Water]=400;totals[(int)land]=400;return totals;}
                var withStone=PlanetStatCalculator.Evaluate(World(ElementId.Stone));var withMountain=PlanetStatCalculator.Evaluate(World(ElementId.Mountain));
                Expect(withMountain.SurfaceWater<withStone.SurfaceWater-.1f && withMountain.Ruggedness>0,
                    "Mountain must raise more land out of the sea than Stone (sea cover "+withMountain.SurfaceWater.ToString("0.00")+" vs "+withStone.SurfaceWater.ToString("0.00")+")");
                UnityEngine.Debug.Log("ECOSPHERE_MOUNTAIN_LAND: sea cover with Water+Stone "+withStone.SurfaceWater.ToString("0.00")+", with Water+Mountain "+withMountain.SurfaceWater.ToString("0.00"));
            }
            var obsidian=catalog.Get(SphereIds.Obsidian);
            Expect(obsidian.namesakeElement==ElementId.Obsidian && obsidian.color==(Color)new Color32(35,28,46,255) && obsidian.category==SphereCategory.Basic && obsidian.AmmoEligible && !obsidian.availableAtStart &&
                obsidian.surface && obsidian.surface.name=="obsidian-surface-v1" && obsidian.icon && obsidian.icon.texture.name=="obsidian-icon-v1" &&
                obsidian.glowStrength>0 && obsidian.glowColor.b>obsidian.glowColor.g && !obsidian.unlit &&
                obsidian.ContributionSummary()=="Obsidian 50% · Void 25% · Stone 25%" && obsidian.unallocatedWeight==0 && obsidian.resourceVoice && obsidian.resourceVoice.name=="lithosphere",
                "Obsidian identity: near-black, Basic, purple glow, 2 Obsidian / 1 Void / 1 Stone, its own element, lithosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Water,ElementId.Lava,out var obsidianFrom) && obsidianFrom==obsidian,"Lava + Water must unlock Obsidian");
            var volcano=catalog.Get(SphereIds.Volcano);
            Expect(volcano.namesakeElement==ElementId.Volcano && volcano.color==(Color)new Color32(245,150,40,255) && volcano.category==SphereCategory.Basic && volcano.AmmoEligible && !volcano.availableAtStart &&
                volcano.surface && volcano.surface.name=="volcano-surface-v1" && volcano.icon && volcano.icon.texture.name=="volcano-icon-v1" && volcano.glowStrength>0 &&
                volcano.ContributionSummary()=="Volcano 67% · Mountain 33%" && volcano.contributions.Exists(c=>c.element==ElementId.Lava && c.amount==0) && volcano.unallocatedWeight==0 && volcano.resourceVoice && volcano.resourceVoice.name=="lithosphere",
                "Volcano identity: amber-orange, Basic, glowing cracks, 2 Volcano / 1 Mountain / 0 Lava (shown for its eruptions), lithosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Lava,ElementId.Mountain,out var volcanoFrom) && volcanoFrom==volcano,"Mountain + Lava must unlock Volcano");
            var volcanoProfile=PlanetStatCatalog.Current.elements.Find(x=>x.element==ElementId.Volcano);
            Expect(volcanoProfile!=null && volcanoProfile.effects.Exists(e=>e.stat==PlanetStat.Magma && e.amount>0) && volcanoProfile.effects.Exists(e=>e.stat==PlanetStat.CloudCover && e.amount>0),"Volcano must draw magma fissures and add clouds");
            var lightning=catalog.Get(SphereIds.Lightning);
            Expect(lightning.namesakeElement==ElementId.Lightning && lightning.color==(Color)new Color32(176,200,255,255) && lightning.category==SphereCategory.Weather && lightning.AmmoEligible && !lightning.availableAtStart &&
                lightning.surface && lightning.surface.name=="lightning-surface-v1" && lightning.icon && lightning.icon.texture.name=="lightning-icon-v1" && lightning.glowStrength>0 &&
                lightning.ContributionSummary()=="Lightning 75%" && lightning.unallocatedWeight==1 && lightning.resourceVoice && lightning.resourceVoice.name=="electrosphere",
                "Lightning identity: blue-white, Weather, 3 Lightning / 1 Null, electrosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Fire,ElementId.Air,out var lightningFromAir) && lightningFromAir==lightning &&
                catalog.recipeBook.TryCombine(ElementId.Fire,ElementId.Wind,out var lightningFromWind) && lightningFromWind==lightning,"Air + Fire and Wind + Fire must unlock Lightning");
            Expect(catalog.ElementAppearance(ElementId.Lightning)==lightning && !catalog.elementColors.Exists(entry=>entry.element==ElementId.Lightning),"Lightning's sphere must supply its element color");
            // Spark: a lighter Lightning, sharing its electrosphere voice and its Arc Beam award (PowerupTools checks the award).
            var spark=catalog.Get(SphereIds.Spark);
            Expect(spark.namesakeElement==ElementId.Spark && spark.color==(Color)new Color32(214,226,255,255) && spark.category==SphereCategory.Weather && spark.AmmoEligible && !spark.availableAtStart &&
                spark.surface && spark.surface.name=="spark-surface-v1" && spark.icon && spark.icon.texture.name=="spark-icon-v2" && spark.glowStrength>0 && spark.glowStrength<lightning.glowStrength &&
                spark.ContributionSummary()=="Spark 50% · Lightning 25%" && spark.unallocatedWeight==1 && spark.resourceVoice==lightning.resourceVoice &&
                catalog.ElementAppearance(ElementId.Spark)==spark,"Spark identity: lighter blue-white, Weather, 2 Spark / 1 Lightning / 1 Null, electrosphere ("+spark.ContributionSummary()+")");
            // Plasma: pink-violet, Forces, 2 Plasma / 1 Fire / 1 Null, pyrosphere (shared with Fire); it awards the Plasma Beam (PowerupTools checks the award).
            var plasma=catalog.Get(SphereIds.Plasma);
            Expect(plasma.namesakeElement==ElementId.Plasma && plasma.color==(Color)new Color32(186,72,230,255) && plasma.category==SphereCategory.Forces && plasma.AmmoEligible && !plasma.availableAtStart &&
                plasma.surface && plasma.surface.name=="plasma-surface-v1" && plasma.icon && plasma.icon.texture.name=="plasma-icon-v1" &&
                plasma.ContributionSummary()=="Plasma 50% · Fire 25%" && plasma.unallocatedWeight==1 && plasma.resourceVoice && plasma.resourceVoice.name=="pyrosphere" &&
                catalog.ElementAppearance(ElementId.Plasma)==plasma,"Plasma identity: pink-violet, Forces, 2 Plasma / 1 Fire / 1 Null, pyrosphere ("+plasma.ContributionSummary()+")");
            foreach (var (first, second, output) in new[] { (ElementId.Fire, ElementId.Lightning, SphereIds.Plasma), (ElementId.Fire, ElementId.Fire, SphereIds.Plasma),
                (ElementId.Sunlight, ElementId.Sunlight, SphereIds.Plasma), (ElementId.Plasma, ElementId.Plasma, SphereIds.Sunlight), (ElementId.Plasma, ElementId.Void, SphereIds.Sunlight),
                (ElementId.Plasma, ElementId.Air, SphereIds.Lightning) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var made) && made.id == output, first + " + " + second + " must unlock " + catalog.Get(output).displayName);
            // Diamond: white, Basic, 2 Diamond / 2 Null, lithosphere; its element sparkles on land (PlanetStatChecks).
            var diamond=catalog.Get(SphereIds.Diamond);
            Expect(diamond.namesakeElement==ElementId.Diamond && diamond.color==(Color)new Color32(242,246,252,255) && diamond.category==SphereCategory.Basic && diamond.AmmoEligible && !diamond.availableAtStart &&
                diamond.surface && diamond.surface.name=="diamond-surface-v1" && diamond.icon && diamond.icon.texture.name=="diamond-icon-v1" &&
                diamond.ContributionSummary()=="Diamond 50%" && diamond.unallocatedWeight==2 && diamond.resourceVoice && diamond.resourceVoice.name=="lithosphere" &&
                catalog.ElementAppearance(ElementId.Diamond)==diamond,"Diamond identity: white, Basic, 2 Diamond / 2 Null, lithosphere ("+diamond.ContributionSummary()+")");
            foreach (var (first, second, output) in new[] { (ElementId.Coal, ElementId.Gravity, SphereIds.Diamond), (ElementId.Ice, ElementId.Magic, SphereIds.Diamond),
                (ElementId.Diamond, ElementId.Magic, SphereIds.Crystal), (ElementId.Diamond, ElementId.Sunlight, SphereIds.Rainbow), (ElementId.Diamond, ElementId.Metal, SphereIds.Tools) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var made) && made.id == output, first + " + " + second + " must unlock " + catalog.Get(output).displayName);
            // Dust: pale purple-gray, Weather, 2 Dust / 1 Air / 1 Null, atmosphere; its shot crumbles against other types with the dust
            // sound; its element draws the planet ring (PlanetRingTools).
            var dust=catalog.Get(SphereIds.Dust);
            Expect(dust.namesakeElement==ElementId.Dust && dust.color==(Color)new Color32(196,184,206,255) && dust.category==SphereCategory.Weather && dust.AmmoEligible && !dust.availableAtStart &&
                dust.surface && dust.surface.name=="dust-surface-v1" && dust.icon && dust.icon.texture.name=="dust-icon-v1" &&
                dust.ContributionSummary()=="Dust 50% · Air 25%" && dust.unallocatedWeight==1 && dust.resourceVoice && dust.resourceVoice.name=="atmosphere" &&
                catalog.ElementAppearance(ElementId.Dust)==dust,"Dust identity: pale purple-gray, Weather, 2 Dust / 1 Air / 1 Null, atmosphere ("+dust.ContributionSummary()+")");
            Expect(dust.crumblesOnOtherContact && dust.crumbleSound && dust.crumbleSound.name=="dust" && dust.lostBurst!=SphereBurst.None,"Dust shots must crumble against other types with the dust sound and a burst");
            foreach (var sphere in catalog.spheres) Expect(!sphere || !sphere.crumblesOnOtherContact || sphere==dust, sphere?.displayName + " must not crumble: only Dust's shot does");
            foreach (var (first, second, output) in new[] { (ElementId.Stone, ElementId.Air, SphereIds.Dust), (ElementId.Sand, ElementId.Air, SphereIds.Dust),
                (ElementId.Dust, ElementId.Water, SphereIds.Mud), (ElementId.Dust, ElementId.Ocean, SphereIds.Sand), (ElementId.Dust, ElementId.Dust, SphereIds.Stone),
                (ElementId.Dust, ElementId.Sunlight, SphereIds.Sand), (ElementId.Sand, ElementId.Water, SphereIds.Mud) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var made) && made.id == output, first + " + " + second + " must unlock " + catalog.Get(output).displayName);
            Color.RGBToHSV(lightning.color,out float lightningHue,out _,out float lightningValue);Color.RGBToHSV(spark.color,out float sparkHue,out _,out float sparkValue);
            Expect(Mathf.Abs(sparkHue-lightningHue)<.03f && spark.color.r>lightning.color.r && spark.color.g>lightning.color.g && sparkValue>=lightningValue,"Spark must be Lightning's hue, a little lighter");
            foreach (var (first, second, output) in new[] { (ElementId.Metal, ElementId.Stone, SphereIds.Spark), (ElementId.Spark, ElementId.Spark, SphereIds.Lightning),
                (ElementId.Spark, ElementId.Oil, SphereIds.Fire), (ElementId.Spark, ElementId.Mud, SphereIds.Life), (ElementId.Spark, ElementId.Metal, SphereIds.Magnet) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var made) && made.id == output, first + " + " + second + " must unlock " + catalog.Get(output).displayName);
            var tools=catalog.Get(SphereIds.Tools);
            Expect(tools.namesakeElement==ElementId.Tools && tools.color==(Color)new Color32(170,175,184,255) && tools.category==SphereCategory.Technology && tools.AmmoEligible && !tools.availableAtStart &&
                tools.surface && tools.surface.name=="tools-surface-v1" && tools.icon && tools.icon.texture.name=="tools-icon-v1" &&
                tools.ContributionSummary()=="Tools 50% · Civilization 25%" && tools.unallocatedWeight==1 && tools.resourceVoice && tools.resourceVoice.name=="technosphere",
                "Tools identity: light gray, Technology, 2 Tools / 1 Civilization / 1 unallocated, technosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Metal,ElementId.Human,out var toolsFrom) && toolsFrom==tools,"Human + Metal must unlock Tools");
            var moon=catalog.Get(SphereIds.Moon);
            Expect(moon.namesakeElement==ElementId.Moon && moon.color==(Color)new Color32(230,224,138,255) && moon.category==SphereCategory.Forces && moon.AmmoEligible && !moon.availableAtStart &&
                moon.surface && moon.surface.name=="moon-surface-v1" && moon.icon && moon.icon.texture.name=="moon-icon-v1" && moon.glowStrength==0 &&
                moon.ContributionSummary()=="Moon 75% · Gravity 25%" && moon.unallocatedWeight==0 && moon.resourceVoice && moon.resourceVoice.name=="stellarsphere",
                "Moon identity: pale yellow, Forces, no glow of its own, 1 Gravity / 3 Moon, stellarsphere");
            Expect(moon.staysWhenFreed && moon.freedGlowStrength>0 && moon.freedGlowColor.b>moon.freedGlowColor.r,"Moon must stay when freed, with a pale blue freed glow");
            foreach(var other in catalog.spheres)Expect(other==moon || !other.staysWhenFreed,"only Moon stays when freed for now: "+other.displayName);
            Expect(catalog.recipeBook.TryCombine(ElementId.Void,ElementId.Mountain,out var moonFrom) && moonFrom==moon,"Mountain + Void must unlock Moon");
            // The animal chain: Fish -> Reptile -> Mammal -> Human. Each sphere supplies its own element's color and art.
            foreach(var (id,label,rgb,summary,voice,unallocated) in new[]{
                (SphereIds.Reptile,"reptile",new Color32(141,184,58,255),"Reptile 50% · Life 25%","biosphere",1),
                (SphereIds.Mammal,"mammal",new Color32(165,90,42,255),"Mammal 50% · Life 25%","biosphere",1),
                (SphereIds.Human,"human",new Color32(247,196,165,255),"Human 75%","politosphere",1),
                (SphereIds.Beast,"beast",new Color32(126,122,120,255),"Beast 50% · Life 25% · Mammal 25%","biosphere",0),
                (SphereIds.Livestock,"livestock",new Color32(244,239,228,255),"Livestock 50% · Mammal 25%","biosphere",1)})
            {
                var animal=catalog.Get(id);
                Expect(animal.color==(Color)rgb && animal.category==SphereCategory.Life && animal.AmmoEligible && !animal.availableAtStart &&
                    animal.surface && animal.surface.name==label+"-surface-v1" && animal.icon && animal.icon.texture.name==label+"-icon-v1" &&
                    animal.ContributionSummary()==summary && animal.unallocatedWeight==unallocated && animal.resourceVoice && animal.resourceVoice.name==voice &&
                    catalog.ElementAppearance(animal.namesakeElement)==animal && !catalog.elementColors.Exists(entry=>entry.element==animal.namesakeElement),
                    animal.displayName+" identity: "+summary+", "+voice);
            }
            Expect(catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Fish,out var reptileFromStone) && reptileFromStone.id==SphereIds.Reptile &&
                catalog.recipeBook.TryCombine(ElementId.Mud,ElementId.Fish,out var reptileFromMud) && reptileFromMud.id==SphereIds.Reptile,"Fish + Stone and Fish + Mud must unlock Reptile");
            Expect(catalog.recipeBook.TryCombine(ElementId.Life,ElementId.Reptile,out var mammalFrom) && mammalFrom.id==SphereIds.Mammal,"Reptile + Life must unlock Mammal");
            Expect(catalog.recipeBook.TryCombine(ElementId.Fire,ElementId.Mammal,out var humanFrom) && humanFrom.id==SphereIds.Human,"Mammal + Fire must unlock Human");
            Expect(catalog.recipeBook.TryCombine(ElementId.Forest,ElementId.Mammal,out var beastFrom) && beastFrom.id==SphereIds.Beast,"Mammal + Forest must unlock Beast");
            Expect(catalog.recipeBook.TryCombine(ElementId.Human,ElementId.Mammal,out var livestockFromMammal) && livestockFromMammal.id==SphereIds.Livestock &&
                catalog.recipeBook.TryCombine(ElementId.Human,ElementId.Beast,out var livestockFromBeast) && livestockFromBeast.id==SphereIds.Livestock,"Mammal + Human and Beast + Human must unlock Livestock");
            // The foundations and Technology are reachable from the starting spheres (see ProgressionTools).
            foreach (var (first, second, output) in new[] { (ElementId.Void, ElementId.Stone, SphereIds.Ice), (ElementId.Fire, ElementId.Sunlight, SphereIds.Air),
                (ElementId.Sunlight, ElementId.Water, SphereIds.Plant), (ElementId.Life, ElementId.Sunlight, SphereIds.Plant), (ElementId.Tools, ElementId.Lightning, SphereIds.Technology),
                (ElementId.Brick, ElementId.Human, SphereIds.Civilization), (ElementId.Mud, ElementId.Lightning, SphereIds.Life), (ElementId.Mud, ElementId.Spirit, SphereIds.Life), (ElementId.Sunlight, ElementId.Stone, SphereIds.Sand) })
                Expect(catalog.recipeBook.TryCombine(second, first, out var made) && made.id == output, first + " + " + second + " must unlock " + catalog.Get(output).displayName);
            // Weather: Storm (Wind + Water or Wind + Lightning) and Rainbow (Sunlight + Storm or Sunlight + Crystal), with a spectrum.
            var storm=catalog.Get(SphereIds.Storm);
            Expect(storm.namesakeElement==ElementId.Storm && storm.color==(Color)new Color32(112,118,130,255) && storm.category==SphereCategory.Weather && storm.AmmoEligible && !storm.availableAtStart &&
                storm.surface && storm.surface.name=="storm-surface-v1" && storm.icon && storm.icon.texture.name=="storm-icon-v1" && !storm.HasGradient &&
                storm.ContributionSummary()=="Storm 50% · Wind 25%" && storm.unallocatedWeight==1 && storm.resourceVoice && storm.resourceVoice.name=="atmosphere" &&
                catalog.ElementAppearance(ElementId.Storm)==storm,"Storm identity: gray, Weather, 2 Storm / 1 Wind / 1 Null, atmosphere (" + storm.ContributionSummary() + ")");
            Expect(catalog.recipeBook.TryCombine(ElementId.Water,ElementId.Wind,out var stormFromWater) && stormFromWater==storm &&
                catalog.recipeBook.TryCombine(ElementId.Lightning,ElementId.Wind,out var stormFromLightning) && stormFromLightning==storm,"Wind + Water and Wind + Lightning must unlock Storm");
            var rainbow=catalog.Get(SphereIds.Rainbow);
            Expect(rainbow.namesakeElement==ElementId.Rainbow && rainbow.category==SphereCategory.Weather && rainbow.AmmoEligible && !rainbow.availableAtStart &&
                rainbow.surface && rainbow.surface.name=="rainbow-surface-v1" && rainbow.icon && rainbow.icon.texture.name=="rainbow-icon-v2" &&
                rainbow.ContributionSummary()=="Rainbow 50% · Magic 25% · Sunlight 25%" && rainbow.unallocatedWeight==0 && rainbow.resourceVoice && rainbow.resourceVoice.name=="chromasphere",
                "Rainbow identity: Weather, 1 Magic / 1 Sunlight / 2 Rainbow, chromasphere (" + rainbow.ContributionSummary() + ")");
            Expect(rainbow.HasGradient && rainbow.colorGradient.colorKeys.Length>=6 && catalog.ElementGradient(ElementId.Rainbow)==rainbow.colorGradient &&
                rainbow.ColorAt(0).r>rainbow.ColorAt(0).b && rainbow.ColorAt(1).b>rainbow.ColorAt(1).g && catalog.ElementGradient(ElementId.Storm)==null,
                "Rainbow carries a red-to-violet spectrum for its visualizer bar and aiming line; plain spheres have none");
            Expect(catalog.recipeBook.TryCombine(ElementId.Storm,ElementId.Sunlight,out var rainbowFromStorm) && rainbowFromStorm==rainbow &&
                catalog.recipeBook.TryCombine(ElementId.Crystal,ElementId.Sunlight,out var rainbowFromCrystal) && rainbowFromCrystal==rainbow,"Sunlight + Storm and Sunlight + Crystal must unlock Rainbow");
            var gravity=catalog.Get(SphereIds.Gravity);
            Expect(gravity.namesakeElement==ElementId.Gravity && gravity.color==(Color)new Color32(123,63,228,255) && gravity.category==SphereCategory.Forces && gravity.AmmoEligible && !gravity.availableAtStart &&
                gravity.surface && gravity.surface.name=="gravity-surface-v1" && gravity.icon && gravity.icon.texture.name=="gravity-icon-v1" &&
                gravity.ContributionSummary()=="Gravity 75% · Void 25%" && gravity.unallocatedWeight==0 && gravity.resourceVoice && gravity.resourceVoice.name=="stellarsphere" &&
                catalog.ElementAppearance(ElementId.Gravity)==gravity,"Gravity identity: violet, Forces, 3 Gravity / 1 Void, stellarsphere, supplies the Gravity element's color");
            Expect(gravity.fieldStrength>0 && gravity.fieldRange>1 && gravity.fieldGroupBonus>0 && gravity.fieldIgnoresShotsContributing.Count==0 && gravity.FieldActsOn(catalog.Get(SphereIds.Fire)) && gravity.FieldActsOn(gravity),
                "Gravity must pull every shot");
            foreach(var other in catalog.spheres)Expect(other==gravity || other.id==SphereIds.Magnet || !other.HasField,"only Gravity and Magnet have shot fields for now: "+other.displayName);
            Expect(catalog.recipeBook.TryCombine(ElementId.Void,ElementId.Moon,out var gravityFrom) && gravityFrom==gravity,"Moon + Void must unlock Gravity");
            var magnet=catalog.Get(SphereIds.Magnet);
            Expect(magnet.namesakeElement==ElementId.Magnet && magnet.color==(Color)new Color32(58,79,208,255) && magnet.category==SphereCategory.Forces && magnet.AmmoEligible && !magnet.availableAtStart &&
                magnet.surface && magnet.surface.name=="magnet-surface-v1" && magnet.icon && magnet.icon.texture.name=="magnet-icon-v1" &&
                magnet.ContributionSummary()=="Magnet 50% · Metal 25%" && magnet.unallocatedWeight==1 && magnet.resourceVoice && magnet.resourceVoice.name=="magnetosphere" &&
                catalog.ElementAppearance(ElementId.Magnet)==magnet,"Magnet identity: cobalt, Forces, 2 Magnet / 1 Metal / 1 Null, magnetosphere");
            Expect(magnet.fieldStrength<0 && magnet.fieldStrength>-.25f && magnet.fieldGroupBonus>0 && magnet.fieldIgnoresShotsContributing.Contains(ElementId.Metal),"Magnet must mildly push, harder in groups, ignoring Metal");
            Expect(magnet.FieldActsOn(catalog.Get(SphereIds.Fire)) && !magnet.FieldActsOn(catalog.Get(SphereIds.Metal)) && !magnet.FieldActsOn(catalog.Get(SphereIds.Tools)) && !magnet.FieldActsOn(magnet),
                "Magnet pushes shots without Metal; Metal, Tools and Magnet shots pass freely");
            Expect(catalog.recipeBook.TryCombine(ElementId.Lightning,ElementId.Metal,out var magnetFrom) && magnetFrom==magnet,"Metal + Lightning must unlock Magnet");
            var forest=catalog.Get(SphereIds.Forest);
            Expect(forest.namesakeElement==ElementId.Forest && forest.color==(Color)new Color32(31,107,42,255) && forest.category==SphereCategory.Life && forest.AmmoEligible && !forest.availableAtStart &&
                forest.ContributionSummary()=="Forest 50% · Plant 25%" && forest.unallocatedWeight==1 && forest.resourceVoice && forest.resourceVoice.name=="florasphere",
                "Forest identity: Forest element, forest green, Life, 2 Forest / 1 Plant / 1 unallocated, florasphere");
            Expect(catalog.ElementColor(ElementId.Forest)==forest.color,"the Forest element must use the Forest sphere color");
            var fish=catalog.Get(SphereIds.Fish);var water=catalog.Get(SphereIds.Water);
            Expect(fish.namesakeElement==ElementId.Fish && fish.color==(Color)new Color32(247,107,13,255) && fish.category==SphereCategory.Life && fish.AmmoEligible && !fish.availableAtStart &&
                fish.surface==water.surface && fish.icon && fish.icon.texture.name=="fish-icon-v2" &&
                fish.ContributionSummary()=="Fish 50% · Life 25%" && fish.unallocatedWeight==1 && fish.resourceVoice && fish.resourceVoice.name=="biosphere",
                "Fish identity: orange, Life, Water's surface with the v2 fish icon, 2 Fish / 1 Life / 1 Null, biosphere");
            Expect(catalog.recipeBook.TryCombine(ElementId.Plankton,ElementId.Plankton,out var fishFrom) && fishFrom==fish &&
                catalog.recipeBook.TryCombine(ElementId.Plankton,ElementId.Life,out var fishFromLife) && fishFromLife==fish,"Plankton + Plankton and Plankton + Life must unlock Fish");
            var sand=catalog.Get(SphereIds.Sand);
            Expect(sand.namesakeElement==ElementId.Sand && sand.color==(Color)new Color32(250,222,155,255) && sand.category==SphereCategory.Basic && sand.AmmoEligible && !sand.availableAtStart &&
                sand.ContributionSummary()=="Sand 50% · Sunlight 25%" && sand.unallocatedWeight==1 && sand.resourceVoice && sand.resourceVoice.name=="lithosphere",
                "Sand identity: pale yellow, Basic, 1 Sunlight / 2 Sand / 1 Null, lithosphere");
            Expect(sand.erodesOnMiss && sand.erodeSound && sand.erodeSound.name=="sandfall" && sand.deflectedHits==0,"Sand must erode on a missed shot with sandfall");
            Expect(sand.lostBurst==SphereBurst.Crumble && sand.LostBurstColor==sand.color && crystal.lostBurst==SphereBurst.Shatter && crystal.LostBurstColor==(Color)new Color32(155,90,235,255),
                "Sand must crumble in its own color; Crystal must shatter in purple");
            foreach(var other in catalog.spheres)Expect(other==sand || !other.erodesOnMiss,"only Sand erodes for now: "+other.displayName);
            
            Expect(volcano.missEruption==catalog.Get(SphereIds.Lava) && volcano.eruptSound && volcano.eruptSound.name=="magma","Volcano must erupt Lava with magma on a miss");
            foreach(var other in catalog.spheres)Expect(other==volcano || !other.EruptsOnMiss,"only Volcano erupts for now: "+other.displayName);
            // Brick smashes the first sphere it hits, except Brick, Metal, the core and infested spheres; a snowball always smashes.
            var brick=catalog.Get(SphereIds.Brick);var glass=catalog.Get(SphereIds.Glass);var fire=catalog.Get(SphereIds.Fire);
            Expect(brick.smashesOnImpact && brick.smashSound && brick.smashSound.name=="brick-break" && brick.description==BrickDescription,"Brick smashes spheres with brick-break, and says so");
            foreach(var other in catalog.spheres)Expect(other==brick || !other.smashesOnImpact,"only Brick smashes for now: "+other.displayName);
            foreach(var other in catalog.spheres)Expect(other.resistsSmash==(other==brick || other==metal || (other.role==SphereRole.Bomb && other.blastTrigger==BlastTrigger.WhenTouched)),
                "only Brick, Metal and touch-set bombs (the Landmine, set off instead) resist smashing: "+other.displayName);
            Expect(crystal.smashedSound && crystal.smashedSound.name=="crystal-breaking" && glass.smashedSound==crystal.smashedSound && sand.smashedSound && sand.smashedSound.name=="sandfall" &&
                glass.lostBurst==SphereBurst.Shatter,"smashed Crystal and Glass shatter to crystal-breaking; smashed Sand slips away to sandfall");
            Expect(ShotSmash.Smashes(brick,fire,false,false,false) && ShotSmash.Smashes(brick,crystal,false,false,false) && !ShotSmash.Smashes(brick,brick,false,false,false) &&
                !ShotSmash.Smashes(brick,metal,false,false,false) && !ShotSmash.Smashes(brick,null,true,false,false) && !ShotSmash.Smashes(brick,fire,false,true,false) &&
                ShotSmash.Smashes(brick,metal,false,false,true) && !ShotSmash.Smashes(fire,crystal,false,false,false),
                "a Brick shot smashes Fire and Crystal but not Brick, Metal, the core or an infested sphere; a snowball always; other shots never"); 
            Expect(catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Wind,out var sandFrom) && sandFrom==sand && catalog.recipeBook.TryCombine(ElementId.Stone,ElementId.Sunlight,out var sandFromSun) && sandFromSun==sand,"Wind + Stone and Sunlight + Stone must unlock Sand");
            Expect(catalog.recipeBook.TryCombine(ElementId.Plant,ElementId.Plant,out var forestFrom) && forestFrom==forest,"Plant + Plant must unlock Forest");
            Expect(catalog.ElementAppearance(ElementId.Plant)==catalog.Get(SphereIds.Plant) && catalog.ElementColor(ElementId.Plant)==catalog.Get(SphereIds.Plant).color,"Forest must not take over Plant's color or art");
            // Generated body: every corner stays inside the round footprint, faces point outward, front table stays behind the icon.
            var gem=SphereShapes.Mesh(SphereShape.Crystal);var gemVertices=gem.vertices;var gemNormals=gem.normals;var gemTriangles=gem.triangles;
            foreach(var vertex in gemVertices)Expect(new Vector2(vertex.x,vertex.y).magnitude<=.5001f && vertex.z>-.47f && vertex.z<.5f,"crystal vertex outside the sphere footprint");
            for(int i=0;i<gemTriangles.Length;i+=3)
            {
                Vector3 a=gemVertices[gemTriangles[i]],b=gemVertices[gemTriangles[i+1]],c=gemVertices[gemTriangles[i+2]];
                Expect(Vector3.Dot(Vector3.Cross(b-a,c-a),(a+b+c)/3)>0 && Vector3.Dot(gemNormals[gemTriangles[i]],(a+b+c)/3)>0,"crystal facet faces inward");
            }
            var constrained=UnityEngine.Object.Instantiate(catalog.Get(SphereIds.Fire));
            try
            {
                constrained.contributions=new List<ElementContribution>{new ElementContribution(ElementId.Fire,4)};
                constrained.unallocatedWeight=0; constrained.Validate();
                constrained.contributions[0]=new ElementContribution(ElementId.Fire,1);
                constrained.unallocatedWeight=3; constrained.Validate();
                constrained.contributions[0]=new ElementContribution(ElementId.Fire,2);
                bool rejected=false;
                try { constrained.Validate(); } catch(InvalidOperationException) { rejected=true; }
                Expect(rejected,"real and unused units must share the four-unit limit");
                constrained.unallocatedWeight=0; constrained.contributions[0]=new ElementContribution(ElementId.Fire,5);
                rejected=false;
                try { constrained.Validate(); } catch(InvalidOperationException) { rejected=true; }
                Expect(rejected,"five repeated units must be rejected");
                constrained.contributions=new List<ElementContribution>{new ElementContribution(ElementId.Fire,3),new ElementContribution(ElementId.Lava,0)};
                constrained.unallocatedWeight=0; constrained.Validate();   // a 0-unit line only shows its element
                Expect(!constrained.ContributionSummary().Contains("Lava") && !catalog.ContributionLine(constrained).Contains("Lava"),"a 0-unit line isn't listed as a yield");
                constrained.contributions=new List<ElementContribution>{new ElementContribution(ElementId.Lava,0)};
                rejected=false;
                try { constrained.Validate(); } catch(InvalidOperationException) { rejected=true; }
                Expect(rejected,"a sphere must give at least one unit");
            }
            finally { UnityEngine.Object.DestroyImmediate(constrained); }
            var mixed = ScriptableObject.CreateInstance<SphereDefinition>();
            mixed.contributions = new List<ElementContribution> {
                new ElementContribution(ElementId.Fire, 1), new ElementContribution(ElementId.Water, 1),
                new ElementContribution(ElementId.Stone, 1), new ElementContribution(ElementId.Void, 1) };
            var gains = new double[Enum.GetValues(typeof(ElementId)).Length];
            mixed.AddContributions(gains, 16);
            Expect(gains[(int)ElementId.Fire] == 4 && gains[(int)ElementId.Water] == 4 && gains[(int)ElementId.Stone] == 4 && gains[(int)ElementId.Void] == 4,
                "four distinct contributions must share the sphere score");
            mixed.contributions = new List<ElementContribution> {
                new ElementContribution(ElementId.Void,1), new ElementContribution(ElementId.Fire,3) };
            Array.Clear(gains,0,gains.Length);
            mixed.AddContributions(gains,12);
            Expect(gains[(int)ElementId.Void] == 3 && gains[(int)ElementId.Fire] == 9, "12-point weighted match");
            mixed.AddContributions(gains,50);
            Expect(gains[(int)ElementId.Void] == 15.5 && gains[(int)ElementId.Fire] == 46.5, "fractional breakaway accumulation");
            Expect(Math.Truncate(gains[(int)ElementId.Void]) == 15 && gains[(int)ElementId.Void] == 15.5, "display truncation must preserve stored fractions");
            mixed.contributions = new List<ElementContribution> { new ElementContribution(ElementId.Fire,1) };
            mixed.unallocatedWeight = 1;
            Array.Clear(gains,0,gains.Length); mixed.AddContributions(gains,12);
            Expect(gains[(int)ElementId.Fire] == 6, "unallocated weight must consume half a 12-point match");
            mixed.AddContributions(gains,50);
            Expect(gains[(int)ElementId.Fire] == 31, "unallocated weight applies to breakaways too");
            mixed.contributions[0] = new ElementContribution(ElementId.Fire,2); mixed.unallocatedWeight = 0;
            Array.Clear(gains,0,gains.Length); mixed.AddContributions(gains,12);
            Expect(gains[(int)ElementId.Fire] == 12, "upgraded sphere must deliver twice the elemental yield");
            UnityEngine.Object.DestroyImmediate(mixed);
            Expect(catalog.recipeBook.TryCombine(ElementId.Fire, ElementId.Void, out var forward) && forward.id == SphereIds.Sunlight, "opening recipe");
            Expect(catalog.recipeBook.TryCombine(ElementId.Void, ElementId.Fire, out var reverse) && reverse == forward, "recipe order independence");
            Expect(!catalog.recipeBook.TryCombine(ElementId.Core, ElementId.Core, out _), "unknown recipe must not create an element");   // Core is never an ingredient
            Debug.Log("ECOSPHERE_SPHERE_CATALOG_CHECKS_PASSED");
        }

        public static void ConfigureAndValidate()
        {
            Configure(); Validate(); TestLevelTools.Validate();
        }
        public static void FirstTutorialSmoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(FirstTutorialTools.ScenePath);
            EditorApplication.isPlaying = true;
        }

        public static void TutorialTwoNavigationSmoke()
        {
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(SystemSceneTools.ScenePath);
            EditorApplication.isPlaying = true;
        }
    }
}
