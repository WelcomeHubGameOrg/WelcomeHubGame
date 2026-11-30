using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>References to everything <see cref="RecyclingUiBuilder"/> created.</summary>
    public sealed class RecyclingView
    {
        /// <summary>The canvas root.</summary>
        public RectTransform Root;
        /// <summary>Top bar.</summary>
        public HUDController Hud;
        /// <summary>Wrong / missed explanation card.</summary>
        public FeedbackCard Feedback;
        /// <summary>Intro + tutorial.</summary>
        public IntroScreen Intro;
        /// <summary>Pause overlay.</summary>
        public PauseMenu Pause;
        /// <summary>End screen.</summary>
        public EndScreen End;
        /// <summary>Conveyor item spawner.</summary>
        public ItemSpawner Spawner;
        /// <summary>Combo effects (null when no ComboFeedbackConfig is assigned).</summary>
        public ComboFeedback Combo;
        /// <summary>Drop targets, left to right.</summary>
        public readonly List<SortTarget> Targets = new List<SortTarget>();
    }

    /// <summary>
    /// Builds the whole minigame UI in code (placeholder look, §10) on a 1920×1080 reference canvas (§7.2).
    /// Art can be swapped later through the data assets without touching this class.
    /// </summary>
    public sealed class RecyclingUiBuilder
    {
        private const float TopBarHeight = 110f;
        private const float MessStripHeight = 60f;
        private const float ConveyorTop = TopBarHeight + MessStripHeight;
        private const float ConveyorHeight = 320f;
        private const float TargetRowHeight = 300f;
        private const float TargetRowBottom = 24f;
        private const float BinPictureHeight = 128f;
        private static readonly Vector2 ItemSize = new Vector2(230f, 230f);

        private static readonly Color Background = new Color(0.94f, 0.91f, 0.86f);
        private static readonly Color Floor = new Color(0.86f, 0.80f, 0.72f);
        private static readonly Color TopBar = new Color(0.17f, 0.21f, 0.25f);
        private static readonly Color Belt = new Color(0.29f, 0.33f, 0.38f);
        private static readonly Color BeltEdge = new Color(0.45f, 0.50f, 0.55f);
        private static readonly Color BeltEnd = new Color(0.85f, 0.30f, 0.25f, 0.55f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.6f);
        private static readonly Color PanelColor = new Color(0.99f, 0.98f, 0.95f);
        private static readonly Color TextDark = new Color(0.13f, 0.15f, 0.18f);
        private static readonly Color TextMuted = new Color(0.35f, 0.37f, 0.40f);
        private static readonly Color Primary = new Color(0.12f, 0.55f, 0.54f);
        private static readonly Color Secondary = new Color(0.30f, 0.35f, 0.40f);
        private static readonly Color Accent = new Color(1f, 0.80f, 0.25f);
        private static readonly Color FeedbackBg = new Color(1f, 0.95f, 0.93f);
        private static readonly Color FeedbackBar = new Color(0.86f, 0.25f, 0.22f);

        private readonly UiFactory _ui;
        private readonly RoundConfig _config;

        /// <summary>Creates a builder.</summary>
        public RecyclingUiBuilder(UiFactory ui, RoundConfig config)
        {
            _ui = ui;
            _config = config;
        }

        /// <summary>Builds the canvas and all screens under <paramref name="root"/>.</summary>
        public RecyclingView Build(Transform root)
        {
            EnsureEventSystem(root);

            var canvasGo = new GameObject("RecyclingCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(root, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            // Expand: the whole 1920×1080 reference layout always fits; other aspect ratios only add space at
            // the edges, so wide/short windows no longer overlap or clip (and narrow ones never squeeze the bins).
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var canvasRt = (RectTransform)canvasGo.transform;
            var view = new RecyclingView { Root = canvasRt };

            UiFactory.Stretch(_ui.CreateImage("Background", canvasRt, Background, false).rectTransform);

            // Everything that shakes on combo milestones lives under GameRoot (the plain background does not,
            // so a shake never reveals the camera colour at the edges).
            BuildFloor(canvasRt);
            var gameRoot = _ui.CreateRect("GameRoot", canvasRt);
            UiFactory.Stretch(gameRoot);

            view.Hud = BuildTopBar(gameRoot);
            var lane = BuildConveyor(gameRoot);
            BuildHint(gameRoot);
            BuildTargets(gameRoot, view.Targets);
            view.Feedback = BuildFeedback(gameRoot);

            var dragLayer = _ui.CreateRect("DragLayer", gameRoot);
            UiFactory.Stretch(dragLayer);
            view.Spawner = canvasGo.AddComponent<ItemSpawner>();
            view.Spawner.Setup(lane, dragLayer, _ui, ItemSize, 24f, _config.PanttiBadge);

            if (_config.ComboFeedback != null)
                view.Combo = BuildComboFeedback(canvasRt, gameRoot, _config.ComboFeedback);

            view.Intro = BuildIntro(canvasRt);
            view.Pause = BuildPause(canvasRt);
            view.End = BuildEnd(canvasRt);
            return view;
        }

        private static void EnsureEventSystem(Transform root)
        {
            if (EventSystem.current != null || Object.FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            go.transform.SetParent(root, false);
        }

        private void BuildFloor(RectTransform parent)
        {
            // Dark strip behind the top bar so a shake never shows the light background above it.
            var topBleed = _ui.CreateImage("TopBarBleed", parent, TopBar, false).rectTransform;
            TopStrip(topBleed, 0f, TopBarHeight);

            var floor = _ui.CreateImage("Floor", parent, Floor, false).rectTransform;
            floor.anchorMin = Vector2.zero;
            floor.anchorMax = new Vector2(1f, 0f);
            floor.pivot = new Vector2(0.5f, 0f);
            floor.offsetMin = Vector2.zero;
            floor.offsetMax = new Vector2(0f, TargetRowBottom + TargetRowHeight + 40f);
        }

        private HUDController BuildTopBar(RectTransform parent)
        {
            var bar = _ui.CreateImage("TopBar", parent, TopBar, false).rectTransform;
            TopStrip(bar, 0f, TopBarHeight);

            var timer = _ui.CreateText("Timer", bar, "Time 0:00", 50f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.Place(timer.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(40f, 0f), new Vector2(380f, 90f));

            var score = _ui.CreateText("Score", bar, "Score 0", 46f, Color.white, TextAlignmentOptions.Center,
                FontStyles.Bold);
            UiFactory.Place(score.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(700f, 60f));

            var combo = _ui.CreateText("Combo", bar, "", 30f, Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Place(combo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -32f), new Vector2(700f, 40f));

            var money = _ui.CreateText("Money", bar, "Pantti €0.00", 40f, Accent,
                TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            UiFactory.Place(money.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-180f, 0f), new Vector2(460f, 90f));

            var pause = _ui.CreateButton("PauseButton", bar, "Pause", Secondary, Color.white, 30f, null);
            UiFactory.Place((RectTransform)pause.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-30f, 0f), new Vector2(130f, 84f));

            var messFill = BuildMessBar((RectTransform)bar.parent);

            var hud = bar.gameObject.AddComponent<HUDController>();
            hud.Setup(timer, score, combo, money, pause, messFill);
            return hud;
        }

        private Image BuildMessBar(RectTransform parent)
        {
            var strip = _ui.CreateRect("MessStrip", parent);
            TopStrip(strip, TopBarHeight, MessStripHeight);

            var label = _ui.CreateText("MessLabel", strip, "Mess", 28f, TextDark, TextAlignmentOptions.MidlineRight,
                FontStyles.Bold);
            UiFactory.Place(label.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-370f, 0f), new Vector2(160f, 44f));

            var track = _ui.CreateImage("MessTrack", strip, new Color(0f, 0f, 0f, 0.18f));
            UiFactory.Place(track.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 0f), new Vector2(700f, 30f));

            var fill = _ui.CreateImage("MessFill", track.rectTransform, Color.green);
            var rt = fill.rectTransform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 0.5f);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return fill;
        }

        private RectTransform BuildConveyor(RectTransform parent)
        {
            var belt = _ui.CreateImage("Conveyor", parent, Belt, false).rectTransform;
            TopStrip(belt, ConveyorTop, ConveyorHeight);

            var top = _ui.CreateImage("EdgeTop", belt, BeltEdge, false).rectTransform;
            TopStrip(top, 0f, 12f);
            var bottom = _ui.CreateImage("EdgeBottom", belt, BeltEdge, false).rectTransform;
            bottom.anchorMin = Vector2.zero;
            bottom.anchorMax = new Vector2(1f, 0f);
            bottom.pivot = new Vector2(0.5f, 0f);
            bottom.offsetMin = Vector2.zero;
            bottom.offsetMax = new Vector2(0f, 12f);

            var end = _ui.CreateImage("EndZone", belt, BeltEnd, false).rectTransform;
            end.anchorMin = new Vector2(1f, 0f);
            end.anchorMax = Vector2.one;
            end.pivot = new Vector2(1f, 0.5f);
            end.offsetMin = new Vector2(-24f, 0f);
            end.offsetMax = Vector2.zero;
            return belt;
        }

        private void BuildHint(RectTransform parent)
        {
            var hint = _ui.CreateText("Hint", parent, _config.GameHint, 30f, TextMuted);
            var rt = hint.rectTransform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(40f, -(ConveyorTop + ConveyorHeight + 70f));
            rt.offsetMax = new Vector2(-40f, -(ConveyorTop + ConveyorHeight + 10f));
        }

        private void BuildTargets(RectTransform parent, List<SortTarget> output)
        {
            var row = _ui.CreateRect("Targets", parent);
            row.anchorMin = Vector2.zero;
            row.anchorMax = new Vector2(1f, 0f);
            row.pivot = new Vector2(0.5f, 0f);
            row.offsetMin = new Vector2(20f, TargetRowBottom);
            row.offsetMax = new Vector2(-20f, TargetRowBottom + TargetRowHeight);

            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 10f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = true;

            foreach (var data in _config.Targets)
            {
                if (data == null) continue;
                output.Add(BuildTarget(row, data));
            }
        }

        private SortTarget BuildTarget(RectTransform row, TargetData data)
        {
            var card = _ui.CreateImage("Target_" + data.Category, row, data.Color);
            card.raycastTarget = true;
            var rt = card.rectTransform;
            var textColor = UiFactory.ReadableTextOn(data.Color);

            var lid = _ui.CreateImage("Lid", rt, Color.Lerp(data.Color, Color.black, 0.25f)).rectTransform;
            TopStrip(lid, 0f, 44f);

            bool hasPicture = data.Icon != null;
            if (hasPicture)
            {
                // White plate under the lid strip with the bin photo (photos have a white background).
                var plate = _ui.CreateImage("PicturePlate", rt, Color.white).rectTransform;
                plate.anchorMin = new Vector2(0f, 1f);
                plate.anchorMax = Vector2.one;
                plate.pivot = new Vector2(0.5f, 1f);
                plate.offsetMin = new Vector2(8f, -(50f + BinPictureHeight));
                plate.offsetMax = new Vector2(-8f, -50f);

                var picture = _ui.CreateImage("Picture", plate, Color.white, false);
                picture.sprite = data.Icon;
                picture.preserveAspect = true;
                UiFactory.Stretch(picture.rectTransform, 4f, 4f, 4f, 4f);

                if (data.Category == WasteCategory.Pantti && _config.PanttiBadge != null)
                {
                    var badge = _ui.CreateImage("PanttiBadge", plate, Color.white, false);
                    badge.sprite = _config.PanttiBadge;
                    badge.preserveAspect = true;
                    UiFactory.Place(badge.rectTransform, Vector2.one, Vector2.one, new Vector2(6f, 6f),
                        new Vector2(54f, 54f));
                }
            }

            var finnish = _ui.CreateText("FinnishName", rt, data.FinnishName, 36f, textColor,
                TextAlignmentOptions.Center, FontStyles.Bold);
            finnish.enableAutoSizing = true;
            finnish.fontSizeMin = 24f;
            finnish.fontSizeMax = hasPicture ? 32f : 36f;
            finnish.textWrappingMode = TextWrappingModes.NoWrap;
            if (hasPicture) BottomStrip(finnish.rectTransform, 70f, 44f, 6f);
            else BottomStrip(finnish.rectTransform, 104f, 64f, 6f);

            var english = _ui.CreateText("EnglishName", rt, data.EnglishName, 28f, textColor);
            if (hasPicture) BottomStrip(english.rectTransform, 4f, 68f, 8f);
            else BottomStrip(english.rectTransform, 16f, 88f, 8f);

            var highlight = _ui.CreateImage("Highlight", rt, new Color(1f, 1f, 1f, 0.35f));
            UiFactory.Stretch(highlight.rectTransform);

            var flash = _ui.CreateImage("Flash", rt, new Color(1f, 1f, 1f, 0f));
            UiFactory.Stretch(flash.rectTransform);

            var target = card.gameObject.AddComponent<SortTarget>();
            target.Setup(data, highlight, flash);
            return target;
        }

        private FeedbackCard BuildFeedback(RectTransform parent)
        {
            var card = _ui.CreateImage("FeedbackCard", parent, FeedbackBg);
            var rt = card.rectTransform;
            UiFactory.Place(rt, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(0f, TargetRowBottom + TargetRowHeight + 24f), new Vector2(1400f, 120f));
            card.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -5f);

            var bar = _ui.CreateImage("Bar", rt, FeedbackBar).rectTransform;
            bar.anchorMin = Vector2.zero;
            bar.anchorMax = new Vector2(0f, 1f);
            bar.pivot = new Vector2(0f, 0.5f);
            bar.offsetMin = Vector2.zero;
            bar.offsetMax = new Vector2(18f, 0f);

            var text = _ui.CreateText("Text", rt, "", 32f, TextDark, TextAlignmentOptions.MidlineLeft);
            UiFactory.Stretch(text.rectTransform, 44f, 24f, 8f, 8f);

            var feedback = card.gameObject.AddComponent<FeedbackCard>();
            feedback.Setup(text, _config.FeedbackDuration);
            return feedback;
        }

        private ComboFeedback BuildComboFeedback(RectTransform canvasRt, RectTransform gameRoot, ComboFeedbackConfig cfg)
        {
            var effects = _ui.CreateRect("ComboEffects", gameRoot);
            UiFactory.Stretch(effects);

            // Counter to the right of the feedback card, above the bins.
            var counter = _ui.CreateText("ComboCounter", effects, "", 64f, Color.white, TextAlignmentOptions.Center,
                FontStyles.Bold);
            counter.textWrappingMode = TextWrappingModes.NoWrap;
            counter.outlineWidth = 0.2f;
            counter.outlineColor = new Color32(30, 30, 30, 255);
            UiFactory.Place(counter.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(-125f, TargetRowBottom + TargetRowHeight + 90f), new Vector2(230f, 140f));

            // Milestone banner over the middle of the belt.
            var banner = _ui.CreateText("ComboBanner", effects, "", 96f, Color.white, TextAlignmentOptions.Center,
                FontStyles.Bold);
            banner.textWrappingMode = TextWrappingModes.NoWrap;
            banner.outlineWidth = 0.25f;
            banner.outlineColor = new Color32(30, 30, 30, 255);
            UiFactory.Place(banner.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -(ConveyorTop + ConveyorHeight * 0.5f)), new Vector2(1400f, 160f));

            // Edge glow (does not shake): four thin strips around the screen.
            var glowColor = new Color(1f, 0.45f, 0.1f, 0f);
            var edges = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                edges[i] = _ui.CreateImage("EdgeGlow" + i, canvasRt, glowColor, false);
                var rt = edges[i].rectTransform;
                bool vertical = i >= 2;
                rt.anchorMin = vertical ? new Vector2(i == 2 ? 0f : 1f, 0f) : new Vector2(0f, i == 0 ? 1f : 0f);
                rt.anchorMax = vertical ? new Vector2(i == 2 ? 0f : 1f, 1f) : new Vector2(1f, i == 0 ? 1f : 0f);
                rt.pivot = vertical ? new Vector2(i == 2 ? 0f : 1f, 0.5f) : new Vector2(0.5f, i == 0 ? 1f : 0f);
                rt.sizeDelta = vertical ? new Vector2(18f, 0f) : new Vector2(0f, 18f);
                rt.anchoredPosition = Vector2.zero;
            }

            var combo = effects.gameObject.AddComponent<ComboFeedback>();
            combo.Setup(cfg, _ui, gameRoot, effects, counter, banner, edges);
            return combo;
        }

        private IntroScreen BuildIntro(RectTransform parent)
        {
            var overlay = _ui.CreateOverlay("IntroScreen", parent, Dim);

            var intro = _ui.CreatePanel("IntroPanel", overlay, new Vector2(1240f, 720f), PanelColor);
            Title(intro, _config.IntroTitle, 60f);
            Body(intro, _config.IntroStory, 34f, TextAlignmentOptions.Center);
            Spacer(intro, 20f);
            var startRow = _ui.CreateRow("Buttons", intro, 120f);
            var start = MakeButton(startRow, "Start", Primary, 400f, 120f, 48f);

            var tutorial = _ui.CreatePanel("TutorialPanel", overlay, new Vector2(1240f, 760f), PanelColor);
            Title(tutorial, "How to play", 56f);
            Body(tutorial, _config.TutorialText, 32f, TextAlignmentOptions.TopLeft);
            Spacer(tutorial, 10f);
            var gotItRow = _ui.CreateRow("Buttons", tutorial, 110f);
            var gotIt = MakeButton(gotItRow, "Got it!", Primary, 360f, 110f, 44f);

            var screen = overlay.gameObject.AddComponent<IntroScreen>();
            screen.Setup(intro.gameObject, tutorial.gameObject, start, gotIt);
            return screen;
        }

        private PauseMenu BuildPause(RectTransform parent)
        {
            var overlay = _ui.CreateOverlay("PauseMenu", parent, Dim);
            var panel = _ui.CreatePanel("PausePanel", overlay, new Vector2(760f, 760f), PanelColor, 48, 22f);
            Title(panel, "Paused", 60f);

            var resume = FullButton(panel, "Resume", Primary);
            var restart = FullButton(panel, "Restart", Secondary);
            var back = FullButton(panel, "Back to map", Secondary);

            var volumeRow = _ui.CreateRow("Volume", panel, 100f, 20f);
            var down = MakeButton(volumeRow, "-", Secondary, 100f, 100f, 50f);
            var label = _ui.CreateText("VolumeLabel", volumeRow, "Volume 100%", 34f, TextDark);
            UiFactory.SetLayout(label, 320f, 100f);
            var up = MakeButton(volumeRow, "+", Secondary, 100f, 100f, 50f);

            var menu = overlay.gameObject.AddComponent<PauseMenu>();
            menu.Setup(resume, restart, back, down, up, label, 1f);
            return menu;
        }

        private EndScreen BuildEnd(RectTransform parent)
        {
            var overlay = _ui.CreateOverlay("EndScreen", parent, Dim);
            var panel = _ui.CreatePanel("EndPanel", overlay, new Vector2(1480f, 1000f), PanelColor, 40, 16f);
            var title = Title(panel, _config.EndTitle, 58f);

            var starRow = _ui.CreateRow("Stars", panel, 100f, 24f);
            var stars = new Image[3];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = _ui.CreateImage("Star" + i, starRow, Color.white, false);
                stars[i].sprite = _ui.CircleSprite;
                UiFactory.SetLayout(stars[i], 90f, 90f);
            }

            var score = Body(panel, "", 44f, TextAlignmentOptions.Center);
            score.fontStyle = FontStyles.Bold;
            var stats = Body(panel, "", 30f, TextAlignmentOptions.Center);
            var money = Body(panel, "", 34f, TextAlignmentOptions.Center);
            var learned = Body(panel, "", 28f, TextAlignmentOptions.TopLeft);

            var buttons = _ui.CreateRow("Buttons", panel, 110f, 40f);
            var again = MakeButton(buttons, "Play again", Primary, 420f, 110f, 42f);
            var back = MakeButton(buttons, "Back to map", Secondary, 420f, 110f, 42f);

            var screen = overlay.gameObject.AddComponent<EndScreen>();
            screen.Setup(title, _config.EndTitle, _config.InspectionFailedTitle, stars, score, stats, money, learned,
                again, back, _config.StudentLunchPrice);
            return screen;
        }

        private TextMeshProUGUI Title(Transform parent, string text, float size) =>
            _ui.CreateText("Title", parent, text, size, TextDark, TextAlignmentOptions.Center, FontStyles.Bold);

        private TextMeshProUGUI Body(Transform parent, string text, float size, TextAlignmentOptions alignment) =>
            _ui.CreateText("Text", parent, text, size, TextDark, alignment);

        private void Spacer(Transform parent, float height) =>
            UiFactory.SetLayout(_ui.CreateRect("Spacer", parent), -1f, height);

        private Button MakeButton(Transform parent, string label, Color color, float width, float height, float fontSize)
        {
            var button = _ui.CreateButton(label + "Button", parent, label, color, Color.white, fontSize, null);
            UiFactory.SetLayout(button, width, height);
            return button;
        }

        private Button FullButton(Transform parent, string label, Color color)
        {
            var button = _ui.CreateButton(label + "Button", parent, label, color, Color.white, 40f, null);
            UiFactory.SetLayout(button, -1f, 100f);
            return button;
        }

        private static void TopStrip(RectTransform rt, float topOffset, float height)
        {
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = Vector2.one;
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(0f, -(topOffset + height));
            rt.offsetMax = new Vector2(0f, -topOffset);
        }

        private static void BottomStrip(RectTransform rt, float bottomOffset, float height, float sidePadding)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.offsetMin = new Vector2(sidePadding, bottomOffset);
            rt.offsetMax = new Vector2(-sidePadding, bottomOffset + height);
        }
    }
}
