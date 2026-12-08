using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
namespace EcoSphere
{
    // Depletion in play (definition: DepletionModifierDefinition). The level starts with a set number of shots, counted down on
    // a display panel at the bottom of the cannon, under scanlines. Every sphere that breaks away (BreakAway, any cause, snowballs included) gives shots back to the reload
    // sound with a rising "+N". A power-up sphere never uses a shot. Once a turn has fully resolved with no shots left and the
    // level isn't complete, it is lost.
    public sealed partial class EcoSpherePrototype
    {
        internal const string DepletedMessage = "OUT OF SHOTS · NO REWARDS · R TO RESTART";
        DepletionModifierDefinition depletion;
        TextMeshPro shotCounter;
        SpriteRenderer shotPanel, shotScanlines;
        Coroutine counterPulse;
        internal int ShotsLeft { get; private set; }
        internal int StartingShots { get; private set; }
        internal int ShotsGivenBack { get; private set; }
        internal TextMeshPro ShotCounter => shotCounter;
        internal SpriteRenderer ShotPanel => shotPanel;
        internal SpriteRenderer ShotScanlines => shotScanlines;
        bool OutOfShots => depletion && ShotsLeft <= 0 && !complete && !failed;

        // The Depletion definition this catalog uses, whether or not this world has it (the DEV readout compares every level).
        static DepletionModifierDefinition CatalogDepletion()
        {
            foreach (var modifier in WorldCatalog.Current.proceduralModifiers) if (modifier is DepletionModifierDefinition definition) return definition;
            return null;
        }

        // The shots a level of this world would start with under Depletion.
        int DepletionBudget(DepletionModifierDefinition definition) =>
            definition.StartingShots(preparedWorld.rules.StartingCells, new HashSet<string>(preparedWorld.modifiers));

        void ApplyDepletion()
        {
            if (preparedWorld == null) return;
            foreach (var modifier in preparedWorld.ModifierDefinitions) if (modifier is DepletionModifierDefinition definition) depletion = definition;
            if (!depletion) return;
            depletion.Validate();
            StartingShots = ShotsLeft = DepletionBudget(depletion);
            // The panel sits at the bottom centre of the cannon on its stationary mount, over the cannon's foreground; the count shows
            // on it and the scanlines go over the count.
            float panelHeight = depletion.panelWidth * depletion.panel.rect.height / depletion.panel.rect.width;
            Vector2 at = new Vector2(chamberStyle.cradleOffset.x, chamberStyle.CradleCenter.y) + depletion.panelOffset;   // centred under the cannon (the cradle sprite's own centre is off to one side)
            shotPanel = SpritePart("Shot counter panel", depletion.panel, chamberRoot, new Vector3(at.x, at.y, -.8f), depletion.panelWidth, CannonForegroundOrder + 1);
            var counter = new GameObject("Shot counter");
            counter.transform.SetParent(chamberRoot, false);
            counter.transform.localPosition = new Vector3(at.x, at.y, -.82f);
            shotCounter = counter.AddComponent<TextMeshPro>();
            shotCounter.font = uiFont; shotCounter.fontSize = depletion.counterFontSize; shotCounter.alignment = TextAlignmentOptions.Center; shotCounter.fontStyle = FontStyles.Bold;
            shotCounter.textWrappingMode = TextWrappingModes.NoWrap; shotCounter.rectTransform.sizeDelta = new Vector2(depletion.panelWidth, panelHeight);
            counter.GetComponent<MeshRenderer>().sortingOrder = CannonForegroundOrder + 2;
            shotScanlines = SpritePart("Shot counter scanlines", depletion.scanlines, chamberRoot, new Vector3(at.x, at.y, -.84f), depletion.panelWidth, CannonForegroundOrder + 3);
            ShowShots();
        }

        // Fire() spends one, unless the cannon holds a power-up sphere.
        void SpendShot()
        {
            if (!depletion || IsPowerupAmmo(loadedType)) return;
            ShotsLeft = Mathf.Max(0, ShotsLeft - 1);
            ShowShots();
        }

        bool IsPowerupAmmo(int type) => powerupCatalog && powerupCatalog.powerups.Exists(powerup => powerup && powerup.ammo && powerup.ammo.id == type);

        // Time Warp: the count as a shot is fired, and putting it back.
        System.Action CaptureDepletion()
        {
            int left = ShotsLeft, given = ShotsGivenBack;
            return () => { ShotsLeft = left; ShotsGivenBack = given; ShowShots(); };
        }

        // Spheres that broke away give shots back (BreakAway, the one path for every breakaway).
        void RefillShots(int spheres)
        {
            if (depletion && spheres > 0) GiveShots(spheres * depletion.shotsPerBreakaway, depletion.reloadSound);
        }

        // Shots given back (breakaways, a Resupply), shown on the counter with a rising "+N" to `sound`. Nothing without Depletion.
        void GiveShots(int given, AudioClip sound)
        {
            if (!depletion || given <= 0 || failed) return;
            ShotsLeft += given; ShotsGivenBack += given;
            if (levelAudio && sound) levelAudio.PlayEffect(sound);
            ShowShots();
            StartCoroutine(RefillCallout(given));
        }

        void ShowShots()
        {
            if (!shotCounter) return;
            shotCounter.text = ShotsLeft.ToString();
            bool low = ShotsLeft <= depletion.lowShots;
            shotCounter.color = low ? depletion.lowColor : depletion.counterColor;
            if (low && counterPulse == null) counterPulse = StartCoroutine(PulseCounter());
        }

        // A low count pulses gently until it rises again.
        IEnumerator PulseCounter()
        {
            var t = shotCounter.transform;
            while (shotCounter && ShotsLeft <= depletion.lowShots)
            {
                t.localScale = Vector3.one * (1 + .08f * Mathf.Sin(Time.time * 7));
                yield return null;
            }
            if (shotCounter) t.localScale = Vector3.one;
            counterPulse = null;
        }

        // "+N" rises from the counter and fades.
        IEnumerator RefillCallout(int given)
        {
            if (!shotCounter) yield break;
            var callout = Instantiate(shotCounter.gameObject, shotCounter.transform.parent).GetComponent<TextMeshPro>();
            callout.name = "Shot refill"; callout.transform.localScale = Vector3.one;
            callout.text = "+" + given; callout.fontSize = depletion.counterFontSize * .75f; callout.color = depletion.refillColor;
            Vector3 start = shotCounter.transform.localPosition + new Vector3(depletion.panelWidth * .5f + .35f, 0, -.05f);
            for (float t = 0; t < depletion.refillSeconds && callout; t += Time.deltaTime)
            {
                float p = t / depletion.refillSeconds;
                callout.transform.localPosition = start + Vector3.up * (.7f * p);
                var c = depletion.refillColor; c.a = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, 1, p)); callout.color = c;
                yield return null;
            }
            if (callout) Destroy(callout.gameObject);
        }

        // For the DEV readout: what Depletion would have given this level, and how it would have ended.
        string DepletionBreakdown()
        {
            var definition = depletion ? depletion : CatalogDepletion();
            if (!definition || preparedWorld == null) return "";
            int budget = DepletionBudget(definition), givenBack = depletion ? ShotsGivenBack : breakawaySpheres * definition.shotsPerBreakaway;
            return "\nDepletion " + (depletion ? "on" : "off") + ": " + budget + " shots to start, " + givenBack + " given back, " +
                (budget + givenBack - shots) + " left after " + shots + " shots";
        }
    }
}
