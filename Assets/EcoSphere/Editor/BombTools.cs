using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSphere.Editor
{
    // The Bomb power-up's sphere and its explosion. The explosion (Data/Effects/explosion.asset) is seeded once from the 3 x 3 sheet of
    // 84 px frames and the explosion sound, sized so the first frame's fireball is a little smaller than a sphere; later Inspector
    // edits stay. The Bomb sphere itself is seeded by SphereCatalogTools (SphereSeeds), and its power-up by PowerupTools.
    public static class BombTools
    {
        const string Sheet = "Assets/EcoSphere/Art/Effects/explosion-sheet-v1.png", Sound = "Assets/EcoSphere/Audio/explosion.mp3";
        // The Landmine's lit gold face, drawn over its badge as it is set off (the badge's framing, 256 px).
        const string LandmineFlash = "Assets/EcoSphere/Art/Powerups/landmine-flash-v1.png";
        const string EffectFolder = "Assets/EcoSphere/Data/Effects/", EffectPath = EffectFolder + "explosion.asset";
        const int CellSize = 84, FrameCount = 9;
        // The first frame's fireball spans this share of a sphere's width; alpha above the threshold counts as fireball.
        const float FirstFireballDiameters = .9f; const byte FireballAlpha = 40;

        // The explosion, created on first use (by the Bomb sphere's seed).
        internal static BlastEffect Explosion()
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet) ?? throw new Exception("Missing " + Sheet);
            if (importer.textureType != TextureImporterType.Default || importer.mipmapEnabled || importer.maxTextureSize != 256 || !importer.alphaIsTransparency)
            {
                importer.textureType = TextureImporterType.Default; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
                importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 256; importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            var effect = AssetDatabase.LoadAssetAtPath<BlastEffect>(EffectPath);
            if (effect) return effect;
            Directory.CreateDirectory(EffectFolder);
            effect = ScriptableObject.CreateInstance<BlastEffect>();
            effect.sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet); effect.sound = AssetDatabase.LoadAssetAtPath<AudioClip>(Sound);
            effect.cellSize = CellSize; effect.frameCount = FrameCount; effect.framesPerSecond = 18;
            effect.diameters = FirstFireballDiameters * CellSize / FirstFireballPixels();
            AssetDatabase.CreateAsset(effect, EffectPath); AssetDatabase.SaveAssets();
            return effect;
        }

        internal static Sprite FuseFlash()
        {
            AnomalyTools.ImportImage(LandmineFlash);   // a 256 px transparent sprite
            return AssetDatabase.LoadAssetAtPath<Sprite>(LandmineFlash) ?? throw new Exception("Missing " + LandmineFlash);
        }

        // The width in pixels of the fireball in the sheet's first (top-left) frame, read from the file.
        static int FirstFireballPixels()
        {
            var image = new Texture2D(2, 2); image.LoadImage(File.ReadAllBytes(Sheet));
            var pixels = image.GetPixels32(); int width = image.width, top = image.height - CellSize;
            int minX = CellSize, maxX = -1, minY = CellSize, maxY = -1;
            for (int y = 0; y < CellSize; y++)
                for (int x = 0; x < CellSize; x++)
                    if (pixels[(top + y) * width + x].a > FireballAlpha) { minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x); minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
            UnityEngine.Object.DestroyImmediate(image);
            if (maxX < 0) throw new Exception("The explosion's first frame is empty");
            return Mathf.Max(maxX - minX, maxY - minY) + 1;
        }

        public static void Validate()
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Bomb: " + message); }
            var bomb = SphereCatalog.Current.Get(SphereIds.Bomb);
            Expect(bomb.role == SphereRole.Bomb && !bomb.Matchable && !bomb.selectable && bomb.flatBadge && bomb.icon && bomb.icon.name == "bomb-ammo-v1", "the Bomb sphere is a flat-badge power-up sphere");
            Expect(bomb.blastRange == 1, "the Bomb destroys the spheres touching it");
            var effect = bomb.blast; Expect(effect && AssetDatabase.GetAssetPath(effect) == EffectPath, "the Bomb uses the explosion");
            effect.Validate();
            Expect(effect.sheet.name == "explosion-sheet-v1" && effect.sound && effect.sound.name == "explosion" && effect.cellSize == CellSize && effect.frameCount == FrameCount && effect.Frames.Length == FrameCount,
                "the explosion plays its nine 84 px frames with the explosion sound");
            float fireball = effect.diameters * FirstFireballPixels() / CellSize;
            Expect(fireball > .75f && fireball < 1, "the first frame's fireball is a little smaller than a sphere (" + fireball.ToString("0.00") + " spheres)");
            Expect(bomb.blastTrigger == BlastTrigger.OnAttach && !bomb.fuseSound, "the Bomb goes off as it attaches, with no fuse");
            var mine = SphereCatalog.Current.Get(SphereIds.Landmine);
            Expect(mine.role == SphereRole.Bomb && mine.blastTrigger == BlastTrigger.WhenTouched && !mine.Matchable && !mine.selectable && mine.flatBadge &&
                mine.icon && mine.icon.name == "landmine-ammo-v1" && mine.badgeSpin == 0, "the Landmine is an upright flat-badge bomb that waits to be touched");
            Expect(mine.blast == effect && mine.blastRange == bomb.blastRange, "the Landmine explodes like the Bomb");
            Expect(mine.fuseSound && mine.fuseSound.name == "landmine" && mine.fuseSound.length < 1.5f, "the Landmine's fuse is the landmine sound");
            Expect(mine.fuseFlash && mine.fuseFlash.name == "landmine-flash-v1" && mine.fuseFlashes == 4 && mine.fuseFlash.texture.width <= 256 && mine.fuseFlash.texture.height <= 256 &&
                mine.fuseFlash.rect.size == mine.icon.rect.size, "its gold face flashes four times, framed like its badge");
            Expect(mine.resistsSmash, "a Brick shot sets it off instead of smashing it");
            var powerup = PowerupCatalog.Current.Get("landmine");
            Expect(powerup && powerup.category == PowerupCategory.Ammo && powerup.ammo == mine, "the Landmine is an Ammo power-up loading the Landmine sphere");
            Expect(SphereCatalog.Current.Get(SphereIds.Swamp).powerup == powerup && SphereCatalog.Current.Get(SphereIds.Reptile).powerup == powerup, "Swamp and Reptile award the Landmine");
            var timeBomb = SphereCatalog.Current.Get(SphereIds.TimeBomb);
            Expect(timeBomb.role == SphereRole.Bomb && timeBomb.blastTrigger == BlastTrigger.AfterTurns && timeBomb.HasCountdown && !timeBomb.Matchable && !timeBomb.selectable &&
                timeBomb.flatBadge && timeBomb.icon && timeBomb.icon.name == "timebomb-ammo-v1" && timeBomb.badgeSpin == 0, "the Time Bomb is an upright flat-badge bomb that counts down");
            Expect(timeBomb.countdownTurns == 3 && timeBomb.blast == effect && timeBomb.blastRange == 2 && !timeBomb.fuseSound, "it explodes like the Bomb three turns after attaching, two rings wide");
            Color orange = timeBomb.countdownColor;
            Expect(orange.r > .9f && orange.g > .4f && orange.g < .7f && orange.b < .3f, "its countdown is orange");
            Expect(!bomb.HasCountdown && !mine.HasCountdown && SphereCatalog.Current.Get(SphereIds.Laser).HasCountdown, "only the Laser and the Time Bomb count down");
            var timed = PowerupCatalog.Current.Get("time-bomb");
            Expect(timed && timed.category == PowerupCategory.Ammo && timed.ammo == timeBomb, "the Time Bomb is an Ammo power-up loading the Time Bomb sphere");
            Expect(SphereCatalog.Current.Get(SphereIds.Oil).powerup == timed && SphereCatalog.Current.Get(SphereIds.Coal).powerup == timed, "Oil and Coal award the Time Bomb");
            var countdown = new GameObject("Countdown check").AddComponent<TurnCountdown>();
            countdown.turns = 3; countdown.placedTurn = 5;
            Expect(!countdown.Tick(5) && countdown.turns == 3, "the turn it attaches on doesn't count");
            Expect(!countdown.Tick(6) && !countdown.Tick(7) && countdown.Tick(8) && countdown.turns == 0, "it runs out on the third turn after");
            UnityEngine.Object.DestroyImmediate(countdown.gameObject);
            Debug.Log("ECOSPHERE_BOMB_DATA_PASSED: the Bomb, Landmine and Time Bomb spheres and their explosion");
        }
    }
}
