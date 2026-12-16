using System;
using System.Collections.Generic;
using UnityEngine;
namespace EcoSphere
{
    // What earns a bin lesson on a Results visit: an award landing in the bin, or one bouncing off it because storage is full.
    public enum PowerupBinLessonTrigger { Stored, Bounced }

    // A one-time lesson pointing at the bin (once per profile, by id, through ProfileService.LessonSeen; never in DEV).
    [Serializable] public sealed class PowerupBinLesson
    {
        [Tooltip("The profile's record of having seen it; keep it once players have seen the lesson.")] public string id;
        public PowerupBinLessonTrigger trigger;
        [TextArea] public string message;
    }

    // How Results shows the power-ups a level awarded (ResultsView, ResultsPowerupBin): a small bin that each award drops into in
    // turn. While storage has room the bin stands open: its lid (with the inside behind it) above its front, and a power-up falls
    // in front of the lid and behind the front, into the box. Once storage is full the bin turns to its closed picture, and each
    // award after that strikes the closed lid and bounces away. Sizes are in Results' layout units unless they say art pixels.
    [CreateAssetMenu(menuName = "EcoSphere/Powerup Bin Style")]
    public sealed class PowerupBinStyle : ScriptableObject
    {
        public const int MaximumArtPixels = 256;
        [Tooltip("Text shown under the bin; empty when the art carries its own label.")] public string label = "";
        [Header("Art (256 px at most)")]
        [Tooltip("The open lid and the inside of the box, drawn behind the falling power-ups.")] public Sprite openLid;
        [Tooltip("The box's front, drawn in front of them, so a power-up vanishes as it drops past its top edge.")] public Sprite front;
        [Tooltip("The whole bin with its lid shut, shown once storage is full.")] public Sprite closed;
        [Tooltip("Where the closed bin's front sits in its art, in art pixels from the bottom left: it is scaled and placed so " +
            "that front covers the open bin's front.")] public Rect closedFront = new Rect(17, 23, 223, 91);
        [Header("Layout")]
        [Min(.05f), Tooltip("Layout units per art pixel, at full scale.")] public float artScale = .8f;
        [Tooltip("Art pixels the front overlaps the open lid's bottom edge.")] public float frontOverlap = 2;
        [Range(0, .5f), Tooltip("How far to either side of the middle power-ups fall, as a share of the front's width.")] public float dropSpread = .22f;
        [Tooltip("Where power-ups strike the closed bin: the top of its shut lid, in art pixels from the bottom of the closed art.")] public float strikeY = 135;
        [Min(1), Tooltip("A falling power-up's size.")] public float iconSize = 56;
        [Min(1)] public float labelSize = 26;
        [Min(0), Tooltip("Space kept between the bin and the frames and Continue button beside it.")] public float margin = 16;
        [Range(.1f, 1), Tooltip("The smallest the bin shrinks to on short screens.")] public float minimumScale = .55f;
        [Header("Timing (seconds, unscaled)")]
        [Min(0), Tooltip("After the discoveries settle (or the screen opens, without any).")] public float startDelay = .35f;
        [Min(.02f), Tooltip("Between one power-up's drop and the next's.")] public float dropInterval = .32f;
        [Min(.1f), Tooltip("The drops start within this long, however many there are: the interval shrinks to fit.")] public float longestSeconds = 3.5f;
        [Min(.05f), Tooltip("A power-up's fall into the bin or onto the closed lid.")] public float fallSeconds = .5f;
        [Min(0), Tooltip("How far above the bin's top a power-up appears.")] public float dropHeight = 210;
        [Min(.05f), Tooltip("A bounce off the closed lid, up and away until it fades out.")] public float bounceSeconds = .75f;
        [Min(0)] public float bounceHeight = 70, bounceDistance = 190;
        [Tooltip("How far it falls below where it struck by the end of its bounce.")] public float bounceFall = 150;
        public float bounceSpinDegrees = 300;
        [Min(0), Tooltip("How far the closed bin jolts down as a power-up strikes it.")] public float strikeJolt = 4;
        [Header("Sounds")]
        [Tooltip("A power-up dropping into the bin.")] public AudioClip gainedSound;
        [Tooltip("A power-up bouncing off the closed bin.")] public AudioClip deniedSound;
        [Tooltip("The bin closing, once storage is full (optional).")] public AudioClip closeSound;
        [Header("Lessons")]
        [Tooltip("Shown once the bin's drops and bounces finish, in this order, each pointing at the bin: those the visit earned and the profile hasn't seen.")]
        public List<PowerupBinLesson> lessons = new List<PowerupBinLesson>
        {
            new PowerupBinLesson { id = "powerup-bin", trigger = PowerupBinLessonTrigger.Stored,
                message = "Clearing a large number of spheres in a single shot could grant you a powerup to use on future levels." },
            new PowerupBinLesson { id = "powerup-storage-full", trigger = PowerupBinLessonTrigger.Bounced,
                message = "Powerup storage is full. Unlock more storage by finding every combination to an element." },
        };

        public PowerupBinLesson Lesson(PowerupBinLessonTrigger trigger) => lessons.Find(lesson => lesson != null && lesson.trigger == trigger);

        static PowerupBinStyle current;
        public static PowerupBinStyle Current => current ? current : current = Resources.Load<PowerupBinStyle>("PowerupBinStyle");

        public void Validate()
        {
            foreach (var (name, sprite) in new[] { ("open lid", openLid), ("front", front), ("closed", closed) })
            {
                if (!sprite) throw new InvalidOperationException("PowerupBinStyle needs its " + name + " art");
                if (Mathf.Max(sprite.rect.width, sprite.rect.height) > MaximumArtPixels) throw new InvalidOperationException("PowerupBinStyle " + name + " art is over " + MaximumArtPixels + " px");
            }
            var ids = new HashSet<string>();
            foreach (var lesson in lessons)
                if (lesson == null || string.IsNullOrWhiteSpace(lesson.id) || !ids.Add(lesson.id) || string.IsNullOrWhiteSpace(lesson.message))
                    throw new InvalidOperationException("PowerupBinStyle's lessons need unique ids and messages");
            if (closedFront.width <= 0 || closedFront.height <= 0 || closedFront.xMax > closed.rect.width || closedFront.yMax > closed.rect.height)
                throw new InvalidOperationException("PowerupBinStyle's closed front must lie inside the closed art");
        }
    }
}
