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
    /// Builds the whole minigame UI in code on a 1920×1080 reference canvas (§7.2). The look is a HOAS-style
    /// waste room (§10): wooden slat wall, concrete floor, a rubber belt, bins standing under their sorting signs,
    /// and paper notices for the menus. Art can be swapped through the data assets without touching this class.
    /// </summary>
    public sealed class RecyclingUiBuilder
    {
        private const float TopBarHeight = 110f;
        private const float MessStripHeight = 60f;
        private const float ConveyorTop = TopBarHeight + MessStripHeight;
        private const float ConveyorHeight = 320f;
        private const float TargetRowHeight = 300f;
        private const float TargetRowBottom = 24f;
        private const float FloorHeight = 150f;
        private const float SignHeight = 96f;
        private const string BeltSurfaceName = "BeltSurface";
        private static readonly Vector2 ItemSize = new Vector2(230f, 230f);

        private static readonly Color TopBar = new Color(0.12f, 0.14f, 0.14f);
        private static readonly Color Rail = new Color(0.62f, 0.65f, 0.67f);
        private static readonly Color Dim = new Color(0f, 0f, 0f, 0.65f);
        private static readonly Color Paper = new Color(0.97f, 0.95f, 0.89f);
        private static readonly Color Tape = new Color(0.93f, 0.85f, 0.60f, 0.85f);
        private static readonly Color TextDark = new Color(0.12f, 0.14f, 0.15f);
        private static readonly Color TextMuted = new Color(0.36f, 0.37f, 0.36f);
        private static readonly Color TextOnWall = new Color(0.96f, 0.93f, 0.86f);
        private static readonly Color TextOnBarMuted = new Color(0.70f, 0.72f, 0.70f);
        private static readonly Color Primary = new Color(0.16f, 0.48f, 0.30f);
        private static readonly Color Secondary = new Color(0.27f, 0.30f, 0.32f);
        private static readonly Color Accent = new Color(0.98f, 0.78f, 0.16f);
        private static readonly Color FeedbackBar = new Color(0.82f, 0.22f, 0.20f);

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

            UiFactory.Stretch(CreateBackground("Wall", canvasRt, _config.WallSprite, _ui.WoodSprite).rectTransform);

            // Everything that shakes on combo milestones lives under GameRoot (the wall and floor do not,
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
            var beltSurface = lane.Find(BeltSurfaceName).GetComponent<Image>();
            view.Spawner.SetBeltSurface(beltSurface.rectTransform, TileWidth(beltSurface));

            if (_config.ComboFeedback != null)
                view.Combo = BuildComboFeedback(gameRoot, _config.ComboFeedback);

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

        // Tiled background: the artist's sprite from RoundConfig, or the one drawn in code when the slot is empty.
        private Image CreateBackground(string name, Transform parent, Sprite custom, Sprite generated)
        {
            return _ui.CreateTiled(name, parent, custom != null ? custom : generated);
        }

        // Width of one tile on the canvas, after which a tiled image repeats.
        private static float TileWidth(Image tiled)
        {
            return tiled.sprite.rect.width / tiled.pixelsPerUnit;
        }

        private void BuildFloor(RectTransform parent)
        {
            // Dark strip behind the top bar so a shake never shows the light background above it.
            var topBleed = _ui.CreateImage("TopBarBleed", parent, TopBar, false).rectTransform;
            TopStrip(topBleed, 0f, TopBarHeight);

            // Concrete floor the bins stand on, with a dark skirting line where it meets the wall.
            BottomStrip(CreateBackground("Floor", parent, _config.FloorSprite, _ui.ConcreteSprite).rectTransform,
                0f, FloorHeight, 0f);
            BottomStrip(_ui.CreateImage("Skirting", parent, new Color(0f, 0f, 0f, 0.45f), false).rectTransform,
                FloorHeight, 10f, 0f);
        }

        private HUDController BuildTopBar(RectTransform parent)
        {
            var bar = _ui.CreateImage("TopBar", parent, TopBar, false).rectTransform;
            TopStrip(bar, 0f, TopBarHeight);

            // Yellow line under the bar, the same paint as the hazard stripes at the end of the belt.
            BottomStrip(_ui.CreateImage("BarLine", bar, Accent, false).rectTransform, 0f, 5f, 0f);

            var timerLabel = _ui.CreateText("TimerLabel", bar, "Inspection in", 30f, TextOnBarMuted,
                TextAlignmentOptions.MidlineLeft);
            UiFactory.Place(timerLabel.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(40f, 0f), new Vector2(190f, 90f));

            var timer = _ui.CreateText("Timer", bar, "0:00", 60f, Color.white,
                TextAlignmentOptions.MidlineLeft, FontStyles.Bold);
            UiFactory.Place(timer.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(218f, 0f), new Vector2(240f, 90f));

            var score = _ui.CreateText("Score", bar, "Score 0", 46f, Color.white, TextAlignmentOptions.Center,
                FontStyles.Bold);
            UiFactory.Place(score.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, 14f), new Vector2(700f, 60f));

            var combo = _ui.CreateText("Combo", bar, "", 30f, Accent, TextAlignmentOptions.Center, FontStyles.Bold);
            UiFactory.Place(combo.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, -32f), new Vector2(700f, 40f));

            // Pantti money on a paper slip, like the receipt the return machine prints.
            var slip = _ui.CreateImage("PanttiSlip", bar, Paper).rectTransform;
            UiFactory.Place(slip, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-150f, 0f),
                new Vector2(330f, 84f));
            slip.localRotation = Quaternion.Euler(0f, 0f, -2f);
            slip.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -4f);

            var moneyLabel = _ui.CreateText("MoneyLabel", slip, "Pantti", 30f, TextMuted,
                TextAlignmentOptions.MidlineLeft);
            UiFactory.Stretch(moneyLabel.rectTransform, 20f, 20f, 4f, 4f);

            var money = _ui.CreateText("Money", slip, "€0.00", 46f, TextDark,
                TextAlignmentOptions.MidlineRight, FontStyles.Bold);
            UiFactory.Stretch(money.rectTransform, 20f, 20f, 4f, 4f);

            var pause = _ui.CreateButton("PauseButton", bar, "II", Secondary, Color.white, 40f, null);
            UiFactory.Place((RectTransform)pause.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f),
                new Vector2(-30f, 0f), new Vector2(90f, 84f));

            var messFill = BuildMessBar((RectTransform)bar.parent);

            var hud = bar.gameObject.AddComponent<HUDController>();
            hud.Setup(timer, score, combo, money, pause, messFill);
            return hud;
        }

        private Image BuildMessBar(RectTransform parent)
        {
            var strip = _ui.CreateRect("MessStrip", parent);
            TopStrip(strip, TopBarHeight, MessStripHeight);

            // A small paper plate on the wall holding the label and the bar.
            var plate = _ui.CreateImage("MessPlate", strip, Paper).rectTransform;
            UiFactory.Place(plate, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(900f, 48f));
            plate.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2f, -3f);

            var label = _ui.CreateText("MessLabel", plate, "Mess", 30f, TextDark, TextAlignmentOptions.MidlineLeft,
                FontStyles.Bold);
            UiFactory.Place(label.rectTransform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                new Vector2(24f, 0f), new Vector2(110f, 44f));

            var track = _ui.CreateImage("MessTrack", plate, new Color(0f, 0f, 0f, 0.22f));
            UiFactory.Stretch(track.rectTransform, 140f, 18f, 12f, 12f);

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
            var belt = _ui.CreateRect("Conveyor", parent);
            TopStrip(belt, ConveyorTop, ConveyorHeight);
            // The rubber surface is a child, so ItemSpawner can scroll it with the items.
            UiFactory.Stretch(CreateBackground(BeltSurfaceName, belt, _config.BeltSprite, _ui.BeltSprite)
                .rectTransform);

            // Steel side rails, each with a shadow line on the belt side.
            TopStrip(_ui.CreateImage("RailTop", belt, Rail, false).rectTransform, 0f, 14f);
            TopStrip(_ui.CreateImage("RailTopShade", belt, new Color(0f, 0f, 0f, 0.35f), false).rectTransform,
                14f, 5f);
            BottomStrip(_ui.CreateImage("RailBottom", belt, Rail, false).rectTransform, 0f, 14f, 0f);
            BottomStrip(_ui.CreateImage("RailBottomLight", belt, new Color(1f, 1f, 1f, 0.35f), false).rectTransform,
                11f, 3f, 0f);

            // Hazard stripes where items fall off the belt.
            var end = CreateBackground("EndZone", belt, _config.BeltEndSprite, _ui.HazardSprite).rectTransform;
            end.anchorMin = new Vector2(1f, 0f);
            end.anchorMax = Vector2.one;
            end.pivot = new Vector2(1f, 0.5f);
            end.offsetMin = new Vector2(-24f, 0f);
            end.offsetMax = Vector2.zero;
            return belt;
        }

        private void BuildHint(RectTransform parent)
        {
            var hint = _ui.CreateText("Hint", parent, _config.GameHint, 30f, TextOnWall);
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
            // Invisible drop area: the sorting sign hangs on the wall and the bin stands under it.
            var card = _ui.CreateImage("Target_" + data.Category, row, Color.clear);
            card.raycastTarget = true;
            var rt = card.rectTransform;
            var textColor = UiFactory.ReadableTextOn(data.Color);
            bool hasPicture = data.Icon != null;
            RectTransform pictureRect = null;

            var highlight = _ui.CreateImage("Highlight", rt, new Color(1f, 1f, 1f, 0.25f));
            UiFactory.Stretch(highlight.rectTransform);

            var sign = _ui.CreateImage("Sign", rt, data.Color).rectTransform;
            if (hasPicture) TopStrip(sign, 0f, SignHeight);
            else UiFactory.Stretch(sign);
            var signShadow = sign.gameObject.AddComponent<Shadow>();
            signShadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            signShadow.effectDistance = new Vector2(0f, -4f);

            var finnish = _ui.CreateText("FinnishName", sign, data.FinnishName, 36f, textColor,
                TextAlignmentOptions.Center, FontStyles.Bold);
            finnish.enableAutoSizing = true;
            finnish.fontSizeMin = 24f;
            finnish.fontSizeMax = 36f;
            finnish.textWrappingMode = TextWrappingModes.NoWrap;

            var english = _ui.CreateText("EnglishName", sign, data.EnglishName, 28f, textColor);

            if (hasPicture)
            {
                UiFactory.Stretch(finnish.rectTransform, 8f, 8f, 6f, 42f);
                UiFactory.Stretch(english.rectTransform, 6f, 6f, 50f, 6f);

                var picture = _ui.CreateImage("Picture", rt, Color.white, false);
                picture.sprite = data.Icon;
                picture.preserveAspect = true;
                // Pivot at the bottom: the bin squashes onto the floor, not around its middle.
                var prt = picture.rectTransform;
                prt.anchorMin = Vector2.zero;
                prt.anchorMax = Vector2.one;
                prt.pivot = new Vector2(0.5f, 0f);
                prt.offsetMin = new Vector2(6f, 0f);
                prt.offsetMax = new Vector2(-6f, -(SignHeight + 8f));
                pictureRect = prt;
                var pictureShadow = picture.gameObject.AddComponent<Shadow>();
                pictureShadow.effectColor = new Color(0f, 0f, 0f, 0.4f);
                pictureShadow.effectDistance = new Vector2(3f, -4f);

                if (data.Category == WasteCategory.Pantti && _config.PanttiBadge != null)
                {
                    var badge = _ui.CreateImage("PanttiBadge", picture.rectTransform, Color.white, false);
                    badge.sprite = _config.PanttiBadge;
                    badge.preserveAspect = true;
                    UiFactory.Place(badge.rectTransform, Vector2.one, Vector2.one, new Vector2(-6f, -4f),
                        new Vector2(56f, 56f));
                }
            }
            else
            {
                BottomStrip(finnish.rectTransform, 104f, 64f, 6f);
                BottomStrip(english.rectTransform, 16f, 88f, 8f);
            }

            var flash = _ui.CreateImage("Flash", rt, new Color(1f, 1f, 1f, 0f));
            UiFactory.Stretch(flash.rectTransform);

            var target = card.gameObject.AddComponent<SortTarget>();
            target.Setup(data, highlight, flash, pictureRect, sign);
            return target;
        }

        private FeedbackCard BuildFeedback(RectTransform parent)
        {
            var card = _ui.CreateImage("FeedbackCard", parent, Paper);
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

        private ComboFeedback BuildComboFeedback(RectTransform gameRoot, ComboFeedbackConfig cfg)
        {
            var effects = _ui.CreateRect("ComboEffects", gameRoot);
            UiFactory.Stretch(effects);

            // Combo sticker to the right of the feedback card, above the bins: caption on top, "xN" below.
            var tag = _ui.CreateImage("ComboTag", effects, Paper);
            UiFactory.Place(tag.rectTransform, new Vector2(1f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(-125f, TargetRowBottom + TargetRowHeight + 96f), new Vector2(170f, 124f));
            tag.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(3f, -5f);

            var caption = _ui.CreateText("Caption", tag.rectTransform, "Combo", 28f, TextDark,
                TextAlignmentOptions.Center);
            caption.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Place(caption.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(0f, -8f), new Vector2(160f, 36f));

            var counter = _ui.CreateText("Counter", tag.rectTransform, "", 64f, TextDark,
                TextAlignmentOptions.Center, FontStyles.Bold);
            counter.textWrappingMode = TextWrappingModes.NoWrap;
            UiFactory.Stretch(counter.rectTransform, 0f, 0f, 38f, 4f);

            // Milestone stamp: a paper slip slammed onto the wall between the belt and the signs (never over
            // the items), with a stamped frame and text in ink.
            const float slipWidth = 780f, slipHeight = 150f, inset = 14f, line = 6f;
            var slip = _ui.CreateImage("ComboStamp", effects, Paper);
            UiFactory.Place(slip.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f),
                new Vector2(0f, TargetRowBottom + TargetRowHeight + 134f), new Vector2(slipWidth, slipHeight));
            slip.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(4f, -7f);
            slip.gameObject.AddComponent<CanvasGroup>().blocksRaycasts = false;

            var ink = new List<Graphic>();
            float farX = slipWidth - inset - line, farY = slipHeight - inset - line;
            // Frame of the stamp as four lines: top, bottom, left, right (left, right, top, bottom insets).
            var frame = new[]
            {
                new Vector4(inset, inset, inset, farY), new Vector4(inset, inset, farY, inset),
                new Vector4(inset, farX, inset, inset), new Vector4(farX, inset, inset, inset)
            };
            foreach (var f in frame)
            {
                var edge = _ui.CreateImage("Frame", slip.rectTransform, TextDark, false);
                UiFactory.Stretch(edge.rectTransform, f.x, f.y, f.z, f.w);
                ink.Add(edge);
            }

            var stampText = _ui.CreateText("Text", slip.rectTransform, "", 76f, TextDark,
                TextAlignmentOptions.Center, FontStyles.Bold);
            stampText.textWrappingMode = TextWrappingModes.NoWrap;
            stampText.enableAutoSizing = true;
            stampText.fontSizeMin = 40f;
            stampText.fontSizeMax = 76f;
            stampText.characterSpacing = 4f;
            UiFactory.Stretch(stampText.rectTransform, 36f, 36f, 24f, 24f);
            ink.Add(stampText);

            var combo = effects.gameObject.AddComponent<ComboFeedback>();
            combo.Setup(cfg, _ui, gameRoot, effects, tag, caption, counter, slip.rectTransform, stampText,
                ink.ToArray());
            return combo;
        }

        private IntroScreen BuildIntro(RectTransform parent)
        {
            var overlay = _ui.CreateOverlay("IntroScreen", parent, Dim);

            var intro = _ui.CreatePanel("IntroPanel", overlay, new Vector2(1240f, 720f), Paper);
            AddTape(intro);
            Title(intro, _config.IntroTitle, 60f);
            Body(intro, _config.IntroStory, 34f, TextAlignmentOptions.Center);
            Spacer(intro, 20f);
            var startRow = _ui.CreateRow("Buttons", intro, 120f);
            var start = MakeButton(startRow, "Start", Primary, 400f, 120f, 48f);

            var tutorial = _ui.CreatePanel("TutorialPanel", overlay, new Vector2(1240f, 760f), Paper);
            AddTape(tutorial);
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
            var panel = _ui.CreatePanel("PausePanel", overlay, new Vector2(760f, 760f), Paper, 48, 22f);
            AddTape(panel);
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
            var panel = _ui.CreatePanel("EndPanel", overlay, new Vector2(1480f, 1000f), Paper, 40, 16f);
            AddTape(panel);
            var title = Title(panel, _config.EndTitle, 58f);

            var starRow = _ui.CreateRow("Stars", panel, 100f, 24f);
            var stars = new Image[3];
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i] = _ui.CreateImage("Star" + i, starRow, Color.white, false);
                stars[i].sprite = _ui.StarSprite;
                UiFactory.SetLayout(stars[i], 100f, 100f);
            }

            var score = _ui.CreateText("Score", panel, "", 44f, TextDark, TextAlignmentOptions.Center,
                FontStyles.Bold);
            var stats = Body(panel, "", 30f, TextAlignmentOptions.Center);
            var money = Body(panel, "", 34f, TextAlignmentOptions.Center);
            // With online highscores the "You learned" list shares its row with the top list.
            TextMeshProUGUI learned;
            TextMeshProUGUI board = null;
            if (_config.MinigameId > 0)
            {
                var columns = _ui.CreateRow("Columns", panel, -1f, 40f);
                columns.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                learned = Body(columns, "", 28f, TextAlignmentOptions.TopLeft);
                UiFactory.SetLayout(learned, -1f, -1f).flexibleWidth = 1f;
                board = Body(columns, "", 28f, TextAlignmentOptions.TopLeft);
                UiFactory.SetLayout(board, 400f, -1f).minWidth = 400f;
            }
            else
            {
                learned = Body(panel, "", 28f, TextAlignmentOptions.TopLeft);
            }

            var buttons = _ui.CreateRow("Buttons", panel, 110f, 40f);
            var again = MakeButton(buttons, "Play again", Primary, 420f, 110f, 42f);
            var back = MakeButton(buttons, "Back to map", Secondary, 420f, 110f, 42f);

            var screen = overlay.gameObject.AddComponent<EndScreen>();
            screen.Setup(title, _config.EndTitle, _config.InspectionFailedTitle, stars, score, stats, money, learned,
                again, back, _config.StudentLunchPrice, board);
            return screen;
        }

        private TextMeshProUGUI Title(Transform parent, string text, float size) =>
            _ui.CreateText("Title", parent, text, size, TextDark, TextAlignmentOptions.Center, FontStyles.Bold);

        private TextMeshProUGUI Body(Transform parent, string text, float size, TextAlignmentOptions alignment) =>
            _ui.CreateText("Text", parent, text, size, TextDark, alignment);

        /// <summary>Two strips of masking tape holding a paper notice by its top corners.</summary>
        private void AddTape(RectTransform panel)
        {
            for (int i = 0; i < 2; i++)
            {
                var tape = _ui.CreateImage("Tape" + i, panel, Tape, false);
                tape.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                var corner = new Vector2(i, 1f);
                UiFactory.Place(tape.rectTransform, corner, new Vector2(0.5f, 0.5f),
                    new Vector2(i == 0 ? 34f : -34f, -12f), new Vector2(160f, 44f));
                tape.rectTransform.localRotation = Quaternion.Euler(0f, 0f, i == 0 ? 38f : -38f);
            }
        }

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
