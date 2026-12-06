using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace EcoSphere
{
    // A level holding a naturally occurring sphere (authored or rolled; see NaturalOccurrence) opens by showing it: the sphere
    // large in the middle of the screen under a title while the natural-element voice plays, then it shrinks into its cell
    // and the cannon becomes ready. Tuning lives in WorldCatalog.naturalElementIntro.
    public sealed partial class EcoSpherePrototype
    {
        internal bool NaturalIntroPlaying { get; private set; }
        TextMeshPro naturalIntroTitle;
        GameObject naturalIntroSphere;

        // Starts the intro when this level holds a natural sphere; `then` runs once the sphere has settled (or at once if
        // there is no intro). Automated gameplay checks keep their immediate start, as with tutorials.
        void StartLevel(Action then)
        {
            if (!smoke && preparedWorld != null)
                foreach (var natural in preparedWorld.naturalSpheres)
                    if (IsNaturalPlacement(NaturalCell(natural), natural.sphereId) && visuals.TryGetValue(NaturalCell(natural), out var visual))
                    { StartCoroutine(NaturalElementIntroRun(visual, then)); return; }
            then?.Invoke();
        }

        IEnumerator NaturalElementIntroRun(GameObject visual, Action then)
        {
            var settings = WorldCatalog.Current.naturalElementIntro;
            NaturalIntroPlaying = true; ready = false; naturalIntroSphere = visual;
            var body = visual.transform;
            Vector3 home = body.localPosition, homeScale = body.localScale;
            // The middle of the screen, in the cluster's space, in front of every other sphere.
            Vector3 middle = view.ViewportToWorldPoint(new Vector3(.5f, .5f, -view.transform.position.z));
            // Halfway between the board and the camera, so it sits in front of the whole board.
            float frontDepth = (cluster.position.z + view.transform.position.z) * .5f;
            Vector3 large = cluster.InverseTransformPoint(new Vector3(middle.x, middle.y, frontDepth));
            body.localPosition = large; body.localScale = homeScale * settings.scale;

            naturalIntroTitle = new GameObject("Natural element title").AddComponent<TextMeshPro>();
            naturalIntroTitle.font = uiFont; naturalIntroTitle.fontSize = settings.titleFontSize;
            naturalIntroTitle.text = settings.title; naturalIntroTitle.alignment = TextAlignmentOptions.Center;
            naturalIntroTitle.textWrappingMode = TextWrappingModes.NoWrap; naturalIntroTitle.color = new Color(.85f, .91f, 1);
            naturalIntroTitle.rectTransform.sizeDelta = new Vector2(Right - Left, settings.titleFontSize * .2f);
            float largeRadius = Radius * settings.scale * Mathf.Abs(cluster.lossyScale.y);
            naturalIntroTitle.transform.position = body.position + Vector3.up * (largeRadius + settings.titleGap + naturalIntroTitle.rectTransform.sizeDelta.y * .5f) + Vector3.back * .1f;
            naturalIntroTitle.GetComponent<MeshRenderer>().sortingOrder = 10;
            // The shared outlined notice look (dark outline and drop shadow; same shader variant, so builds include it), with a lighter
            // outline and a bolder face for this large world-space title, keeps it readable over the cluster.
            var titleMaterial = new Material(OutlinedTextMaterial(naturalIntroTitle)) { name = "Natural element title" }; materials.Add(titleMaterial);
            titleMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, settings.titleOutline);
            titleMaterial.SetFloat(ShaderUtilities.ID_FaceDilate, settings.titleDilate);
            naturalIntroTitle.fontSharedMaterial = titleMaterial;
            if (levelAudio) levelAudio.Announce(GameAudioSettings.Current.naturalElement);

            yield return new WaitForSeconds(settings.holdSeconds);
            Destroy(naturalIntroTitle.gameObject); naturalIntroTitle = null;
            for (float t = 0; t < settings.settleSeconds && visual; t += Time.deltaTime)
            {
                float p = Mathf.SmoothStep(0, 1, t / settings.settleSeconds);
                body.localPosition = Vector3.Lerp(large, home, p);
                body.localScale = homeScale * Mathf.Lerp(settings.scale, 1, p);
                yield return null;
            }
            if (visual) { body.localPosition = home; body.localScale = homeScale; }
            NaturalIntroPlaying = false; naturalIntroSphere = null;
            // A level already over (e.g. finished by a check) keeps its state and skips the opening tutorial.
            if (complete || failed) yield break;
            if (loaded) ready = true;
            then?.Invoke();
        }

        // The saved outlined notice material (VisualizerStyle.noticeMaterial) for this label's font, or a runtime copy for another font.
        Material OutlinedTextMaterial(TMP_Text label)
        {
            var saved = visualizerStyle.noticeMaterial;
            if (saved && label.font && saved.mainTexture == label.font.atlasTexture) return saved;
            var copy = new Material(label.fontSharedMaterial) { name = "Outlined notice text" };
            visualizerStyle.ApplyNoticeLook(copy); materials.Add(copy);
            return copy;
        }

        // Checks, through the real level start: the sphere shown large in the middle under the title with the voice playing,
        // and a real click firing nothing until it has settled.
        internal IEnumerator CheckNaturalIntro(int sphereId, Vector2Int cell)
        {
            void Expect(bool value, string message) { if (!value) throw new Exception("Natural element intro: " + message); }
            var settings = WorldCatalog.Current.naturalElementIntro;
            var visual = visuals[cell];
            Expect(NaturalIntroPlaying && naturalIntroSphere == visual, "a level holding a natural sphere must open by showing it");
            Vector3 onScreen = view.WorldToViewportPoint(visual.transform.position);
            Expect(Mathf.Abs(onScreen.x - .5f) < .01f && Mathf.Abs(onScreen.y - .5f) < .01f, "the sphere must sit in the middle of the screen (" + onScreen + ")");
            Expect(Mathf.Abs(visual.transform.localScale.x - settings.scale) < .01f, "the sphere must be shown large");
            Expect(naturalIntroTitle && naturalIntroTitle.text == settings.title && naturalIntroTitle.transform.position.y > visual.transform.position.y,
                "\"" + settings.title + "\" must show above the sphere");
            Expect(naturalIntroTitle.fontSharedMaterial.IsKeywordEnabled(ShaderUtilities.Keyword_Outline), "the title must use the shared outlined notice look");
            var voice = GameAudioSettings.Current.naturalElement;
            Expect(voice && voice.name == "natural-element" && levelAudio.CurrentVoice == voice, "the natural-element voice must play");
            Expect(!ready && !aim.enabled, "the cannon must wait for the intro");
            CaptureGameplay("Natural-intro.png");
            // A real click during the intro fires nothing.
            int before = shots;
            var mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            Vector2 pointer = view.WorldToScreenPoint(cluster.position + Vector3.up * 2);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer, buttons = 1 }); yield return null; yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = pointer }); yield return null;
            Expect(shots == before && !projectile, "a click during the intro must not fire");
            float deadline = Time.realtimeSinceStartup + settings.holdSeconds + settings.settleSeconds + 3;
            bool titleGoneBeforeSettled = false;
            while (NaturalIntroPlaying && Time.realtimeSinceStartup < deadline) { if (!naturalIntroTitle) titleGoneBeforeSettled = true; yield return null; }
            Expect(!NaturalIntroPlaying && titleGoneBeforeSettled, "the title must go and the sphere settle after the hold");
            Expect((Vector2)visual.transform.localPosition == BoardRules.Position(cell) && Mathf.Abs(visual.transform.localPosition.z) < 1e-4f && visual.transform.localScale == Vector3.one, "the sphere must settle into its cell at board size");
            Expect(ready && board.Cells[cell] == sphereId, "the level must start once the sphere has settled");
        }
    }
}
