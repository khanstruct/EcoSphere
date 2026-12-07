using System;
using UnityEngine;

namespace EcoSphere
{
    // An explosion: a sprite sheet played once where it goes off, with its sound (which may run on after the animation ends).
    // Frames run left to right, top to bottom, in square cells. Used by Bomb-role spheres (SphereDefinition.blast).
    [CreateAssetMenu(menuName = "EcoSphere/Blast Effect")]
    public sealed class BlastEffect : ScriptableObject
    {
        [Tooltip("The sprite sheet, 256 px at most.")] public Texture2D sheet;
        [Min(1), Tooltip("Width and height of one frame, in pixels.")] public int cellSize = 84;
        [Min(1)] public int frameCount = 9;
        [Min(1)] public float framesPerSecond = 18;
        [Min(.01f), Tooltip("Width of one frame in sphere diameters. BlastTools sets it so the first frame's fireball is a little smaller than a sphere.")]
        public float diameters = 1;
        public AudioClip sound;

        [NonSerialized] Sprite[] frames;
        // The frames, cut from the sheet once.
        public Sprite[] Frames
        {
            get
            {
                if (frames != null && frames.Length == frameCount && frames[0]) return frames;
                int columns = sheet.width / cellSize;
                frames = new Sprite[frameCount];
                for (int i = 0; i < frameCount; i++)
                {
                    var rect = new Rect(i % columns * cellSize, sheet.height - (i / columns + 1) * cellSize, cellSize, cellSize);   // rows from the top
                    frames[i] = Sprite.Create(sheet, rect, new Vector2(.5f, .5f), cellSize, 0, SpriteMeshType.FullRect);
                    frames[i].name = name + " " + (i + 1);
                }
                return frames;
            }
        }
        public float Duration => frameCount / framesPerSecond;

        public void Validate()
        {
            if (!sheet || !sound) throw new InvalidOperationException(name + ": a blast needs its sprite sheet and sound");
            if (Mathf.Max(sheet.width, sheet.height) > 256) throw new InvalidOperationException(name + ": the sheet exceeds 256 px");
            if (cellSize < 1 || frameCount < 1 || (sheet.width / cellSize) * (sheet.height / cellSize) < frameCount)
                throw new InvalidOperationException(name + ": the sheet does not hold " + frameCount + " frames of " + cellSize + " px");
        }
    }
}
