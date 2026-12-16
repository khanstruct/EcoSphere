using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSphere
{
    // The power-ups the level awarded (WorldResult.powerupAwards, recorded by the level's one award path), shown compactly: a small
    // Powerups bin beside Continue. Once the discoveries settle each award's picture drops into the open bin in turn, in front of
    // its lid and behind its front, so it seems to go inside. At the first award storage turned away the bin turns to its closed
    // picture, and that award and every one after it strikes the shut lid and bounces away.
    // Everything it looks, sounds and moves like is PowerupBinStyle. A revisited world and a level that awarded nothing show no bin.
    // Once the drops and bounces finish, the bin's one-time lessons (PowerupBinStyle.lessons) the visit earned point at the bin in turn:
    // the first power-up a profile stores, and the first one storage turns away.
    public sealed partial class ResultsView
    {
        PowerupBinStyle binStyle;
        RectTransform powerupBin, binDrops, binBounces;
        Image binLid, binFront, binClosed;
        AudioSource binAudio;
        bool binStarted;
        Vector2 binSize, closedRest;
        float binFrontTop, binStrikeY;
        public RectTransform PowerupBin => powerupBin;
        public TMP_Text PowerupBinLabel { get; private set; }
        public bool PowerupBinClosed { get; private set; }
        public bool PowerupBinFinished { get; private set; }
        // For the checks: awards landed in the bin and bounced away, and those still moving.
        public int PowerupsDropped { get; private set; }
        public int PowerupsBounced { get; private set; }
        public int DropsInFlight { get; private set; }
        public int BouncesInFlight { get; private set; }
        public int BinSoundsPlayed { get; private set; }
        public IReadOnlyList<PowerupAward> PowerupBinAwards => result.powerupAwards;
        // The pictures shown: the open lid and front, or the closed bin.
        public TutorialPopup PowerupLesson { get; private set; }
        // The lesson showing (or last shown).
        public PowerupBinLesson ShownPowerupLesson { get; private set; }
        readonly Queue<PowerupBinLesson> pendingLessons = new Queue<PowerupBinLesson>();
        int lessonDismissFrame = -1;
        // Continue waits while a lesson is open, and ignores the click that closed it.
        bool PowerupLessonBlocking => (PowerupLesson && PowerupLesson.IsOpen) || Time.frameCount <= lessonDismissFrame;
        public bool PowerupBinShowsOpen => binLid.gameObject.activeSelf && binFront.gameObject.activeSelf && !binClosed.gameObject.activeSelf;

        void BuildPowerupBin()
        {
            if (result.revisiting || result.powerupAwards.Count == 0) return;
            binStyle = PowerupBinStyle.Current;
            if (!binStyle) throw new System.InvalidOperationException("Missing Resources/PowerupBinStyle");
            binStyle.Validate();
            float scale = binStyle.artScale;
            Vector2 lidSize = binStyle.openLid.rect.size * scale, frontSize = binStyle.front.rect.size * scale;
            binSize = new Vector2(Mathf.Max(lidSize.x, frontSize.x), lidSize.y + frontSize.y - binStyle.frontOverlap * scale);
            float bottom = -binSize.y * .5f; binFrontTop = bottom + frontSize.y;
            powerupBin = Rect("Powerup bin", Root, binSize, Vector2.zero);
            // Open: the lid above the front, the falling power-ups between them.
            binLid = Image("Bin lid", powerupBin, binStyle.openLid, lidSize, new Vector2(0, binSize.y * .5f - lidSize.y * .5f), Color.white);
            binDrops = Rect("Dropping powerups", powerupBin, binSize, Vector2.zero);
            binFront = Image("Bin front", powerupBin, binStyle.front, frontSize, new Vector2(0, bottom + frontSize.y * .5f), Color.white);
            // Closed: one picture, scaled and placed so its front covers the open front.
            var art = binStyle.closed.rect.size; var front = binStyle.closedFront;
            float closedScale = frontSize.x / front.width;
            closedRest = new Vector2(-frontSize.x * .5f + (art.x * .5f - front.x) * closedScale, bottom + (art.y * .5f - front.y) * closedScale);
            binClosed = Image("Bin closed", powerupBin, binStyle.closed, art * closedScale, closedRest, Color.white);
            binClosed.gameObject.SetActive(false);
            binStrikeY = bottom + (binStyle.strikeY - front.y) * closedScale;
            binBounces = Rect("Bouncing powerups", powerupBin, binSize, Vector2.zero);
            if (!string.IsNullOrWhiteSpace(binStyle.label))
            {
                PowerupBinLabel = Text("Powerup bin label", powerupBin, binStyle.label, Mathf.RoundToInt(binStyle.labelSize),
                    new Vector2(binSize.x, binStyle.labelSize * 1.6f), new Vector2(0, bottom - binStyle.labelSize * .7f));
                PowerupBinLabel.enableAutoSizing = true; PowerupBinLabel.fontSizeMin = 14; PowerupBinLabel.fontSizeMax = binStyle.labelSize;
            }
            binAudio = GameServices.Audio.CreateSource(gameObject, "Powerup bin", AudioChannel.Effects, 1, true);
            binAudio.spatialBlend = 0;
        }

        // Beside Continue, below the frames, shrinking to fit a short screen.
        void LayoutPowerupBin(ScreenLayout.Metrics m)
        {
            if (!powerupBin) return;
            var continueRect = (RectTransform)ContinueButton.transform;
            float labelHeight = PowerupBinLabel ? binStyle.labelSize * 1.4f : 0, height = binSize.y + labelHeight;
            float bottom = -m.height * .5f + binStyle.margin;
            float top = collectionFrame.anchoredPosition.y - collectionFrame.sizeDelta.y * .5f - binStyle.margin;
            float scale = Mathf.Clamp((top - bottom) / height, binStyle.minimumScale, 1);
            float x = continueRect.anchoredPosition.x - continueRect.sizeDelta.x * .5f - binStyle.margin - binSize.x * scale * .5f;
            ScreenLayout.Place(powerupBin, binSize, new Vector2(x, bottom + (labelHeight + binSize.y * .5f) * scale));
            powerupBin.localScale = Vector3.one * scale;
        }

        void StartPowerupBin()
        {
            if (!powerupBin || binStarted) return;
            binStarted = true; StartCoroutine(PlayPowerupBin());
        }

        IEnumerator PlayPowerupBin()
        {
            yield return new WaitForSecondsRealtime(binStyle.startDelay);
            var awards = result.powerupAwards;
            float interval = Mathf.Min(binStyle.dropInterval, binStyle.longestSeconds / awards.Count);
            for (int i = 0; i < awards.Count; i++)
            {
                var award = awards[i];
                if (!award.stored && !PowerupBinClosed)
                {
                    while (DropsInFlight > 0) yield return null;   // the last ones in land before it closes
                    CloseBin();
                }
                StartCoroutine(award.stored ? DropIn(award.powerup, i) : BounceOff(award.powerup, PowerupsBounced + BouncesInFlight));
                yield return new WaitForSecondsRealtime(interval);
            }
            while (DropsInFlight > 0 || BouncesInFlight > 0) yield return null;
            PowerupBinFinished = true;
            if (DevelopmentMode.Enabled) yield break;
            foreach (var lesson in binStyle.lessons)
                if (LessonEarned(lesson.trigger) && !GameServices.Profile.LessonSeen(lesson.id)) pendingLessons.Enqueue(lesson);
            ShowNextPowerupLesson();
        }

        bool LessonEarned(PowerupBinLessonTrigger trigger) => trigger == PowerupBinLessonTrigger.Stored ? PowerupsDropped > 0 : PowerupsBounced > 0;

        // One lesson at a time; dismissing it records it seen and shows the next.
        void ShowNextPowerupLesson()
        {
            if (pendingLessons.Count == 0) return;
            var lesson = ShownPowerupLesson = pendingLessons.Dequeue();
            if (!PowerupLesson)
            {
                PowerupLesson = new GameObject("Powerup lesson").AddComponent<TutorialPopup>();
                PowerupLesson.transform.SetParent(transform, false); PowerupLesson.Initialize(frame, buttonPrefab, font);
            }
            PowerupLesson.Show(lesson.message, powerupBin, () => { GameServices.Profile.MarkLessonSeen(lesson.id); lessonDismissFrame = Time.frameCount; ShowNextPowerupLesson(); });
        }

        void CloseBin()
        {
            binLid.gameObject.SetActive(false); binFront.gameObject.SetActive(false); binClosed.gameObject.SetActive(true);
            PlayBinSound(binStyle.closeSound);
            PowerupBinClosed = true;
        }

        Image BinIcon(Transform layer, PowerupDefinition powerup, Vector2 position)
        {
            var icon = Image(powerup.displayName + " award", layer, powerup.Picture, Vector2.one * binStyle.iconSize, position, Color.white);
            icon.preserveAspect = true;
            return icon;
        }

        float Fall(float t) { float p = Mathf.Clamp01(t / binStyle.fallSeconds); return p * p; }   // speeding up as it falls
        float BinTop => binSize.y * .5f;

        // In front of the lid, past the front's top edge and out of sight.
        IEnumerator DropIn(PowerupDefinition powerup, int index)
        {
            DropsInFlight++;
            float x = Mathf.Sin(index * 2.4f) * binStyle.dropSpread * binFront.rectTransform.sizeDelta.x;   // a little to either side, the same every time
            float start = BinTop + binStyle.dropHeight, end = binFrontTop - binStyle.iconSize * .55f;
            var icon = BinIcon(binDrops, powerup, new Vector2(x, start));
            for (float t = 0; t < binStyle.fallSeconds; t += Time.unscaledDeltaTime)
            {
                icon.rectTransform.anchoredPosition = new Vector2(x, Mathf.Lerp(start, end, Fall(t)));
                icon.color = new Color(1, 1, 1, Mathf.Clamp01(t / (binStyle.fallSeconds * .2f)));
                yield return null;
            }
            Destroy(icon.gameObject);
            PlayBinSound(binStyle.gainedSound);
            DropsInFlight--; PowerupsDropped++;
        }

        // Onto the shut lid, then up and away to one side (alternating), turning and fading out.
        IEnumerator BounceOff(PowerupDefinition powerup, int bounce)
        {
            BouncesInFlight++;
            float side = bounce % 2 == 0 ? 1 : -1;
            float contact = binStrikeY + binStyle.iconSize * .5f, start = BinTop + binStyle.dropHeight;
            var icon = BinIcon(binBounces, powerup, new Vector2(0, start));
            var rect = icon.rectTransform;
            for (float t = 0; t < binStyle.fallSeconds; t += Time.unscaledDeltaTime)
            {
                rect.anchoredPosition = new Vector2(0, Mathf.Lerp(start, contact, Fall(t)));
                icon.color = new Color(1, 1, 1, Mathf.Clamp01(t / (binStyle.fallSeconds * .2f)));
                yield return null;
            }
            PlayBinSound(binStyle.deniedSound);
            StartCoroutine(JoltBin());
            for (float t = 0; t < binStyle.bounceSeconds; t += Time.unscaledDeltaTime)
            {
                float p = t / binStyle.bounceSeconds;
                rect.anchoredPosition = new Vector2(side * binStyle.bounceDistance * p, contact + binStyle.bounceHeight * 4 * p * (1 - p) - binStyle.bounceFall * p * p);
                rect.localRotation = Quaternion.Euler(0, 0, -side * binStyle.bounceSpinDegrees * p);
                icon.color = new Color(1, 1, 1, 1 - Mathf.SmoothStep(0, 1, (p - .55f) / .45f));
                yield return null;
            }
            Destroy(icon.gameObject);
            BouncesInFlight--; PowerupsBounced++;
        }

        // The closed bin jolts down as a power-up strikes it, and springs back.
        IEnumerator JoltBin()
        {
            const float seconds = .16f;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                binClosed.rectTransform.anchoredPosition = closedRest - new Vector2(0, binStyle.strikeJolt * Mathf.Sin(Mathf.PI * t / seconds));
                yield return null;
            }
            binClosed.rectTransform.anchoredPosition = closedRest;
        }

        void PlayBinSound(AudioClip clip)
        {
            if (!clip || !binAudio) return;
            binAudio.PlayOneShot(clip); BinSoundsPlayed++;
        }
    }
}
