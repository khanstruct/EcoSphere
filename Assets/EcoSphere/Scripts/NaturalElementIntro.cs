using System;
using UnityEngine;

namespace EcoSphere
{
    // Tuning for the opening of a level that holds a naturally occurring sphere (WorldCatalog.naturalElementIntro). The voice is
    // GameAudioSettings.naturalElement; EcoSphereNaturalIntro plays it.
    [Serializable]
    public sealed class NaturalElementIntro
    {
        public string title = "Natural Element";
        [Min(1), Tooltip("Size of the shown sphere relative to its board size.")] public float scale = 5;
        [Min(0), Tooltip("Seconds the large sphere and its title stay up.")] public float holdSeconds = 1;
        [Min(.05f), Tooltip("Seconds for the sphere to shrink into its cell.")] public float settleSeconds = .6f;
        [Tooltip("Title distance above the large sphere's top, in world units.")] public float titleGap = .35f;
        public float titleFontSize = 7;
        [Range(0, 1), Tooltip("Dark outline width (TMP units) around the title.")] public float titleOutline = .15f;
        [Range(0, 1), Tooltip("How much bolder the title face is drawn.")] public float titleDilate = .2f;
    }
}
