using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EcoSphere
{
    // The Galaxy map: the player's journey as a trail of suns, the current system's sun at a fixed "here" point and, once it
    // is complete, three paths (left, straight, right) to candidate suns for the next system. The camera never moves; the
    // galaxy root is placed and turned so the focused sun sits at "here" heading straight up. Clicking a trail sun enters
    // its system; clicking a candidate saves it as the next system and bends its path into the straight-ahead direction.
    public sealed class GalaxyView : MonoBehaviour
    {
        public static int Announcements { get; private set; }
        public GalaxySettings Settings { get; private set; }
        public IReadOnlyList<GalaxySunNode> Trail => trailNodes;
        // Left, straight, right; empty until the newest system is complete.
        public IReadOnlyList<GalaxySunNode> Candidates => candidateNodes;
        public IReadOnlyList<GalaxyPathGraphic> CandidatePaths => candidatePaths;
        public bool Busy => revealing || choosing;
        public TMP_Text Subtitle { get; private set; }
        public Button ReturnToTitleButton { get; private set; }
        // Seconds since the system-complete voice started (for checks that the paths draw alongside it).
        public float RevealElapsed => Time.unscaledTime - voiceStarted;
        float voiceStarted;
        // True once a chosen sun has reached "here", just before its System scene opens.
        public bool Arrived { get; private set; }
        public bool CandidatesReady => candidateNodes.Count > 0 && !revealing;
        // The focused place along the trail (0 is System 1) and where scrolling is heading.
        public float Place => place;
        public float TargetPlace => target;
        public RectTransform Viewport => viewport;
        public RectTransform Root => root;
        // The "here" point in viewport space.
        public Vector2 Here => new Vector2(0, viewport.rect.height * ((layoutMetrics.wide ? Settings.hereHeightWide : Settings.hereHeightPortrait) - .5f));

        readonly List<GalaxySunNode> trailNodes = new List<GalaxySunNode>(), candidateNodes = new List<GalaxySunNode>();
        readonly List<GalaxyPathGraphic> trailPaths = new List<GalaxyPathGraphic>(), candidatePaths = new List<GalaxyPathGraphic>();
        readonly List<Vector2> samples = new List<Vector2>();
        List<GalaxyPose> poses = new List<GalaxyPose>();
        GalaxyLayout layout;
        Canvas canvas;
        RectTransform safeRoot, viewport, root, pathLayer, sunLayer;
        TMP_Text title, hint;
        ScreenLayout.Metrics layoutMetrics;
        Vector2 previousSize; Rect previousSafe;
        float place, target;
        bool revealing, choosing;

        void Awake()
        {
            GameServices.Session.Phase = GamePhase.Galaxy;
            Settings = GalaxySettings.Current; Settings.Validate();
            layout = new GalaxyLayout(Settings);
            canvas = GetComponent<Canvas>();
            var background = transform.Find("Starfield");
            if (background)
            {
                var image = background.GetComponent<Image>(); image.preserveAspect = false; image.raycastTarget = false;
                var fit = background.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectRatio = image.sprite.rect.width / image.sprite.rect.height; fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            }
            safeRoot = Stretch("Safe Layout", transform);
            viewport = Stretch("Galaxy Viewport", safeRoot);
            var surface = viewport.gameObject.AddComponent<Image>(); surface.color = Color.clear;   // takes drags and wheel anywhere
            viewport.gameObject.AddComponent<GalaxyScrollInput>().Initialize(this);
            root = Stretch("Galaxy Root", viewport); root.anchorMin = root.anchorMax = new Vector2(.5f, .5f); root.sizeDelta = Vector2.zero;
            pathLayer = Stretch("Paths", root); pathLayer.anchorMin = pathLayer.anchorMax = new Vector2(.5f, .5f); pathLayer.sizeDelta = Vector2.zero;
            sunLayer = Stretch("Suns", root); sunLayer.anchorMin = sunLayer.anchorMax = new Vector2(.5f, .5f); sunLayer.sizeDelta = Vector2.zero;
            title = HeaderLabel("Title", Settings.title.ToUpperInvariant(), 44, -90);
            Subtitle = HeaderLabel("Subtitle", Settings.subtitle, Settings.subtitleSize, -142);
            hint = HeaderLabel("Hint", Settings.chooseHint, 28, -200);
            // Back to the title from the lower left, with the title's own button.
            var made = Instantiate(TitleSettings.Current.buttonPrefab, safeRoot); made.name = "Return to Title Button";
            made.GetComponent<CelestialButton>().label.text = Settings.returnToTitleLabel;
            var back = (RectTransform)made.transform; back.anchorMin = back.anchorMax = back.pivot = Vector2.zero;
            back.sizeDelta = Settings.returnButtonSize; back.anchoredPosition = Settings.returnButtonMargin;
            ReturnToTitleButton = made.GetComponent<Button>();
            ReturnToTitleButton.onClick.AddListener(() => { if (!choosing && !PopupOpen) GameServices.UI.ShowTitle(); });
            Relayout();
        }

        void Start()
        {
            bool announce = GameServices.Session.NewSystemAvailable && GameServices.Progress.CanChooseNextSystem;
            GameServices.Session.NewSystemAvailable = false;
            Rebuild(!announce);
            // Open on the system last visited (the newest when new paths are being announced).
            place = target = announce ? trailNodes.Count - 1 : Mathf.Clamp(GameServices.Progress.CurrentSystem - 1, 0, trailNodes.Count - 1);
            ApplyFocus(layout.Along(poses, place));
            if (announce) StartCoroutine(Reveal());
        }

        // Builds the trail from the saved systems, and the candidates when the newest system is complete.
        void Rebuild(bool candidatesShown)
        {
            foreach (Transform child in pathLayer) Destroy(child.gameObject);
            foreach (Transform child in sunLayer) Destroy(child.gameObject);
            pathLayer.DetachChildren(); sunLayer.DetachChildren();
            trailNodes.Clear(); trailPaths.Clear(); candidateNodes.Clear(); candidatePaths.Clear();
            var trail = GameServices.Profile.Trail;
            poses = layout.Trail(trail);
            for (int i = 0; i < trail.Count; i++)
            {
                if (i > 0) trailPaths.Add(Path("Path to " + trail[i].displayName, poses[i - 1], poses[i], Settings.trailColor));
                int number = trail[i].number;
                var node = GalaxySunNode.Create(sunLayer, trail[i], Settings, () => Enter(number));
                node.Rect.anchoredPosition = poses[i].position;
                trailNodes.Add(node);
            }
            var candidates = GameServices.Progress.NextSystemCandidates;
            var from = poses[poses.Count - 1];
            for (int branch = 0; branch < candidates.Count; branch++)
            {
                int chosen = branch;
                var pose = layout.Step(from, candidates[branch].turn);
                var path = Path("Candidate path " + branch, from, pose, Settings.candidateColor);
                path.reveal = candidatesShown ? 1 : 0;
                candidatePaths.Add(path);
                var node = GalaxySunNode.Create(sunLayer, candidates[branch], Settings, () => Choose(chosen));
                node.name = "Candidate " + branch + " (" + candidates[branch].sunTypeId + ")";
                node.SetCandidateLabel(node.Sun.displayName);
                node.Rect.anchoredPosition = pose.position;
                node.Group.alpha = candidatesShown ? 1 : 0; node.Group.interactable = node.Group.blocksRaycasts = candidatesShown;
                candidateNodes.Add(node);
            }
            hint.gameObject.SetActive(candidatesShown && candidateNodes.Count > 0);
        }

        GalaxyPathGraphic Path(string name, GalaxyPose from, GalaxyPose to, Color color)
        {
            var path = Stretch(name, pathLayer).gameObject.AddComponent<GalaxyPathGraphic>();
            path.rectTransform.anchorMin = path.rectTransform.anchorMax = new Vector2(.5f, .5f); path.rectTransform.sizeDelta = Vector2.zero;
            path.color = color; path.thickness = Settings.pathThickness; path.raycastTarget = false;
            path.startGap = Settings.pathStartGap; path.endGap = Settings.pathEndGap;
            layout.Sample(from, to, samples); path.SetPoints(samples);
            return path;
        }

        // The system-complete voice, then the three paths draw forward from the current sun, then their suns appear.
        IEnumerator Reveal()
        {
            revealing = true;
            yield return new WaitForSecondsRealtime(Settings.revealDelay);
            // The system-complete voice plays while the paths draw; the reveal does not wait for it to finish.
            voiceStarted = Time.unscaledTime;
            var voice = GameAudioSettings.Current.newSystemAvailable;
            if (voice)
            {
                var audio = GameServices.Audio.CreateSource(gameObject, "System complete announcement", AudioChannel.Voice, 1, true);
                audio.spatialBlend = 0; audio.ignoreListenerPause = true; audio.PlayOneShot(voice); Announcements++;
            }
            for (float time = 0; time < Settings.pathDrawDuration; time += Time.unscaledDeltaTime)
            {
                foreach (var path in candidatePaths) path.reveal = Mathf.SmoothStep(0, 1, time / Settings.pathDrawDuration);
                yield return null;
            }
            foreach (var path in candidatePaths) path.reveal = 1;
            for (float time = 0; time < Settings.sunRevealDuration; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, time / Settings.sunRevealDuration);
                foreach (var node in candidateNodes) { node.Group.alpha = t; node.Rect.localScale = Vector3.one * Mathf.Lerp(.4f, 1, t); }
                yield return null;
            }
            foreach (var node in candidateNodes) { node.Group.alpha = 1; node.Rect.localScale = Vector3.one; node.Group.interactable = node.Group.blocksRaycasts = true; }
            hint.gameObject.SetActive(candidateNodes.Count > 0);
            revealing = false;
        }

        public void Enter(int system)
        {
            if (Busy || PopupOpen) return;
            GameServices.UI.ShowSystem(system);
        }

        public void Choose(int branch)
        {
            if (Busy || PopupOpen || branch < 0 || branch >= candidateNodes.Count) return;
            choosing = true;
            // Saved at once: leaving or reloading now can never offer the choice again.
            GameServices.Progress.ChooseNextSystem(branch);
            StartCoroutine(Transition(branch));
        }

        // The chosen path bends into the straight-ahead direction as its sun slides into "here"; the others curve away and fade.
        // The chosen system then opens by itself, so the player does not have to click it again.
        IEnumerator Transition(int branch)
        {
            int chosen = candidateNodes[branch].System.number;
            hint.gameObject.SetActive(false);
            var frontier = poses[poses.Count - 1];
            float start = place, end = poses.Count;   // one past the newest trail sun: the chosen candidate
            var chosenPose = layout.Step(frontier, candidateNodes[branch].System.turn);
            for (float time = 0; time < Settings.chooseDuration; time += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, time / Settings.chooseDuration);
                float at = Mathf.Lerp(start, end, t);
                ApplyFocus(at <= poses.Count - 1 ? layout.Along(poses, at) : layout.OnPath(frontier, chosenPose, at - (poses.Count - 1)));
                for (int other = 0; other < candidateNodes.Count; other++)
                {
                    if (other == branch) continue;
                    var away = layout.Step(frontier, candidateNodes[other].System.turn, 1 + Settings.rejectedBend * t);
                    candidateNodes[other].Rect.anchoredPosition = away.position;
                    candidateNodes[other].Group.alpha = 1 - t; candidateNodes[other].Group.blocksRaycasts = false;
                    layout.Sample(frontier, away, samples); candidatePaths[other].SetPoints(samples);
                    var color = Settings.candidateColor; color.a *= 1 - t; candidatePaths[other].color = color;
                }
                var blend = Color.Lerp(Settings.candidateColor, Settings.trailColor, t); candidatePaths[branch].color = blend;
                yield return null;
            }
            Rebuild(true);
            place = target = trailNodes.Count - 1;
            ApplyFocus(poses[poses.Count - 1]);
            Arrived = true;
            yield return new WaitForSecondsRealtime(Settings.enterChosenDelay);
            GameServices.UI.ShowSystem(chosen);   // still "choosing", so no other input lands while the scene loads
        }

        static bool PopupOpen => SunInfoPopup.Current && SunInfoPopup.Current.IsOpen;

        // Scrolling back (negative) or forward along the trail, in systems.
        public void ScrollBy(float systems)
        {
            if (choosing || PopupOpen) return;
            target = Mathf.Clamp(target + systems, 0, Mathf.Max(0, trailNodes.Count - 1));
        }
        public float SystemsPerLayoutUnit => 1 / (Settings.spacing * root.localScale.x);

        void Update()
        {
            if (previousSize != new Vector2(Screen.width, Screen.height) || previousSafe != Screen.safeArea) Relayout();
            if (choosing) return;
            place = Mathf.Lerp(place, target, 1 - Mathf.Exp(-Settings.scrollFollow * Time.unscaledDeltaTime));
            if (Mathf.Abs(place - target) < .001f) place = target;
            ApplyFocus(layout.Along(poses, place));
        }

        void LateUpdate()
        {
            // Suns, buttons and names stay upright while the map turns.
            foreach (var node in trailNodes) node.transform.rotation = viewport.rotation;
            foreach (var node in candidateNodes) node.transform.rotation = viewport.rotation;
        }

        void ApplyFocus(GalaxyPose pose)
        {
            GalaxyLayout.Focus(pose, Here, root.localScale.x, out var position, out float rotation);
            root.anchoredPosition = position; root.localRotation = Quaternion.Euler(0, 0, rotation);
        }

        public void Relayout(Camera capture = null)
        {
            previousSize = new Vector2(Screen.width, Screen.height); previousSafe = Screen.safeArea;
            layoutMetrics = ScreenLayout.Apply(canvas, safeRoot, capture);
            root.localScale = Vector3.one * (layoutMetrics.wide ? Settings.wideMapScale : 1);
            if (poses.Count > 0) ApplyFocus(layout.Along(poses, place));
        }

        // A sun's position on screen (for checks and pointer input).
        public Vector2 ScreenPoint(RectTransform rect)
        {
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.center));
        }
        public Vector2 HereScreenPoint
        {
            get { var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera; return RectTransformUtility.WorldToScreenPoint(camera, viewport.TransformPoint(viewport.rect.center + Here)); }
        }

        TMP_Text HeaderLabel(string name, string value, float size, float y)
        {
            var rect = Stretch(name, safeRoot); rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1); rect.sizeDelta = new Vector2(800, 60); rect.anchoredPosition = new Vector2(0, y);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            text.font = Settings.font; text.fontSize = size; text.text = value; text.color = Settings.labelColor;
            text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
            return text;
        }

        static RectTransform Stretch(string name, Transform parent)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }
    }
}
