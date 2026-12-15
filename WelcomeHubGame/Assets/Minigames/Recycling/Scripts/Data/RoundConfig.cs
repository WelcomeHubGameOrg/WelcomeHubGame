using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>All tunable numbers, texts and content references for one round (RECYCLING_GAME_RULES.md §4).</summary>
    [CreateAssetMenu(fileName = "RoundConfig_", menuName = "Recycling/Round Config")]
    public sealed class RoundConfig : ScriptableObject
    {
        [Header("Content")]
        [SerializeField] private WasteItemData[] itemPool = new WasteItemData[0];
        [Tooltip("Always in every round exactly once; not drawn from the item pool.")]
        [SerializeField] private WasteItemData[] guaranteedItems = new WasteItemData[0];
        [SerializeField] private TargetData[] targets = new TargetData[0];

        [Header("Round (§4.1)")]
        [SerializeField, Min(1f)] private float roundDuration = 90f;
        [Tooltip("Size of the first item batch (contains the guaranteed items).")]
        [SerializeField, Min(1)] private int itemsPerRound = 45;
        [SerializeField, Min(0)] private int minPanttiItems = 11;
        [SerializeField, Min(0)] private int minTrapItems = 3;
        [Tooltip("At least this many non-pantti items between two pantti items (extra gaps are random).")]
        [SerializeField, Min(0)] private int minGapBetweenPantti = 1;
        [Tooltip("Items appended each time the queue runs out, so the round lasts until the timer ends.")]
        [SerializeField, Min(1)] private int refillBatchSize = 20;
        [SerializeField, Min(0)] private int refillMinPantti = 4;

        [Header("Belt (§4.1)")]
        [Tooltip("Belt speed at round start, reference-canvas px per second.")]
        [SerializeField, Min(1f)] private float beltSpeedStart = 120f;
        [Tooltip("Belt speed at round end (before the rush multiplier), px per second.")]
        [SerializeField, Min(1f)] private float beltSpeedEnd = 170f;
        [Tooltip("Gap between consecutive items in px; the next item spawns as soon as there is room.")]
        [SerializeField, Min(0f)] private float itemGap = 20f;
        [Tooltip("Final seconds of the round with a faster belt; the timer turns red then.")]
        [SerializeField, Min(0f)] private float rushDuration = 20f;
        [SerializeField, Min(1f)] private float rushSpeedMultiplier = 1.5f;

        [Header("Scoring (§4.2)")]
        [SerializeField] private int pointsCorrect = 100;
        [SerializeField] private int comboBonusStep = 20;
        [SerializeField] private int comboBonusCap = 200;
        [SerializeField, Min(0)] private int wrongPenalty = 50;
        [SerializeField, Min(0)] private int missPenalty = 50;

        [Header("Stars (§4.2)")]
        [SerializeField, Range(0f, 1f)] private float threeStarRatio = 0.9f;
        [SerializeField, Range(0f, 1f)] private float twoStarRatio = 0.7f;
        [SerializeField, Range(0f, 1f)] private float oneStarRatio = 0.4f;
        [Tooltip("Stars needed for MinigameController.Finish(won: true).")]
        [SerializeField, Range(0, 3)] private int minStarsToWin = 1;

        [Header("Mess meter (§4.4)")]
        [Tooltip("Meter capacity; when full the inspection fails and the round ends. 0 disables the meter.")]
        [SerializeField, Min(0f)] private float messMax = 10f;
        [SerializeField, Min(0f)] private float messPerMiss = 1f;
        [SerializeField, Min(0f)] private float messPerWrong = 1f;
        [SerializeField, Min(0f)] private float messCleanPerCorrect = 0.25f;

        [Header("Combo feedback (§7.2.1)")]
        [SerializeField] private ComboFeedbackConfig comboFeedback = null;

        [Header("Online highscores (§7.3)")]
        [Tooltip("Id of this minigame in the team's backend. 0 = no id yet: nothing is sent and no top list is shown.")]
        [SerializeField, Min(0)] private int minigameId = 0;
        [Tooltip("How many entries of the online top list the end screen shows.")]
        [SerializeField, Range(1, 10)] private int leaderboardCount = 5;

        [Header("Look (§10)")]
        [Tooltip("Bold font for headings, signs and buttons. Empty = TextMesh Pro default.")]
        [SerializeField] private Font headingFont = null;
        [Tooltip("Font for body text. Empty = TextMesh Pro default.")]
        [SerializeField] private Font bodyFont = null;

        [Header("Background art (optional, §10)")]
        [Tooltip("Wall behind everything. Repeats in both directions. Empty = wooden slats drawn in code.")]
        [SerializeField] private Sprite wallSprite = null;
        [Tooltip("Floor under the bins, 150 px high. Repeats. Empty = concrete drawn in code.")]
        [SerializeField] private Sprite floorSprite = null;
        [Tooltip("Belt surface, 320 px high. Repeats and scrolls to the right, so the left and right edges must match. Empty = rubber drawn in code.")]
        [SerializeField] private Sprite beltSprite = null;
        [Tooltip("Strip at the end of the belt, 24 x 320 px. Repeats. Empty = hazard stripes drawn in code.")]
        [SerializeField] private Sprite beltEndSprite = null;

        [Header("Pantti (§4.3)")]
        [Tooltip("Self-made pantti mark shown on deposit item cards.")]
        [SerializeField] private Sprite panttiBadge = null;
        [Tooltip("TODO verify current Kela-subsidised student lunch price.")]
        [SerializeField, Min(0.01f)] private float studentLunchPrice = 2.95f;
        [Tooltip("Bins where a pantti item gets the special deposit feedback.")]
        [SerializeField] private WasteCategory[] panttiWrongBins = { WasteCategory.Metalli, WasteCategory.Muovi, WasteCategory.Lasi };
        [SerializeField, TextArea(2, 3)] private string panttiInBinFeedback = "This has a deposit — return it to the store machine and get money back!";

        [Header("Feedback")]
        [SerializeField, Min(0.5f)] private float feedbackDuration = 2.5f;
        [SerializeField, Min(0)] private int maxLearnedEntries = 5;
        [SerializeField] private string missedPrefix = "Missed! ";

        [Header("Texts")]
        [SerializeField] private string introTitle = "The Morning After";
        [SerializeField, TextArea(2, 5)] private string introStory = "";
        [SerializeField, TextArea(3, 8)] private string tutorialText = "";
        [SerializeField] private string gameHint = "";
        [SerializeField] private string endTitle = "Inspection time!";
        [SerializeField] private string inspectionFailedTitle = "Inspection failed!";

        [Header("Randomness (§9.5)")]
        [SerializeField] private bool useFixedSeed = false;
        [SerializeField] private int seed = 12345;

        /// <summary>Items a round is drawn from.</summary>
        public IReadOnlyList<WasteItemData> ItemPool => itemPool;
        /// <summary>Items included once in every round (they count toward the pantti/trap minimums).</summary>
        public IReadOnlyList<WasteItemData> GuaranteedItems => guaranteedItems;
        /// <summary>Targets shown left to right.</summary>
        public IReadOnlyList<TargetData> Targets => targets;

        /// <summary>Round length in seconds.</summary>
        public float RoundDuration => roundDuration;
        /// <summary>Number of items in the first batch.</summary>
        public int ItemsPerRound => itemsPerRound;
        /// <summary>Minimum pantti items in a round.</summary>
        public int MinPanttiItems => minPanttiItems;
        /// <summary>Minimum trap items in a round.</summary>
        public int MinTrapItems => minTrapItems;
        /// <summary>Items per refill batch.</summary>
        public int RefillBatchSize => refillBatchSize;
        /// <summary>Minimum pantti items per refill batch.</summary>
        public int RefillMinPantti => refillMinPantti;
        /// <summary>Minimum non-pantti items between two pantti items.</summary>
        public int MinGapBetweenPantti => minGapBetweenPantti;
        /// <summary>Belt speed at round start, px/s.</summary>
        public float BeltSpeedStart => beltSpeedStart;
        /// <summary>Belt speed at round end before the rush multiplier, px/s.</summary>
        public float BeltSpeedEnd => beltSpeedEnd;
        /// <summary>Gap between consecutive items, px.</summary>
        public float ItemGap => itemGap;
        /// <summary>Length of the final rush, seconds.</summary>
        public float RushDuration => rushDuration;
        /// <summary>Belt speed multiplier during the rush.</summary>
        public float RushSpeedMultiplier => rushSpeedMultiplier;

        /// <summary>Points for a correct sort.</summary>
        public int PointsCorrect => pointsCorrect;
        /// <summary>Combo bonus per combo step above 1.</summary>
        public int ComboBonusStep => comboBonusStep;
        /// <summary>Maximum combo bonus.</summary>
        public int ComboBonusCap => comboBonusCap;
        /// <summary>Points removed for a wrong sort.</summary>
        public int WrongPenalty => wrongPenalty;
        /// <summary>Points removed for a missed item.</summary>
        public int MissPenalty => missPenalty;

        /// <summary>Correct ratio needed for 3 stars.</summary>
        public float ThreeStarRatio => threeStarRatio;
        /// <summary>Correct ratio needed for 2 stars.</summary>
        public float TwoStarRatio => twoStarRatio;
        /// <summary>Correct ratio needed for 1 star.</summary>
        public float OneStarRatio => oneStarRatio;
        /// <summary>Stars needed to count the minigame as won.</summary>
        public int MinStarsToWin => minStarsToWin;

        /// <summary>Combo effect settings (may be null: no combo effects).</summary>
        public ComboFeedbackConfig ComboFeedback => comboFeedback;
        /// <summary>Id of this minigame in the team's backend; 0 = online highscores switched off.</summary>
        public int MinigameId => minigameId;
        /// <summary>Number of entries in the online top list.</summary>
        public int LeaderboardCount => leaderboardCount;
        /// <summary>Bold font for headings, signs and buttons (may be null: TextMesh Pro default).</summary>
        public Font HeadingFont => headingFont;
        /// <summary>Font for body text (may be null: TextMesh Pro default).</summary>
        public Font BodyFont => bodyFont;
        /// <summary>Wall tile (may be null: drawn in code).</summary>
        public Sprite WallSprite => wallSprite;
        /// <summary>Floor tile (may be null: drawn in code).</summary>
        public Sprite FloorSprite => floorSprite;
        /// <summary>Scrolling belt tile (may be null: drawn in code).</summary>
        public Sprite BeltSprite => beltSprite;
        /// <summary>Tile for the strip at the belt end (may be null: drawn in code).</summary>
        public Sprite BeltEndSprite => beltEndSprite;
        /// <summary>Pantti mark sprite for deposit item cards (may be null).</summary>
        public Sprite PanttiBadge => panttiBadge;
        /// <summary>Student lunch price in euros.</summary>
        public float StudentLunchPrice => studentLunchPrice;
        /// <summary>Feedback when a pantti item is put in a material bin.</summary>
        public string PanttiInBinFeedback => panttiInBinFeedback;

        /// <summary>How long the feedback card stays visible, seconds.</summary>
        public float FeedbackDuration => feedbackDuration;
        /// <summary>Maximum entries in the end screen "You learned" list.</summary>
        public int MaxLearnedEntries => maxLearnedEntries;
        /// <summary>Prefix for missed-item feedback.</summary>
        public string MissedPrefix => missedPrefix;

        /// <summary>Intro screen title.</summary>
        public string IntroTitle => introTitle;
        /// <summary>Intro story (2–3 lines).</summary>
        public string IntroStory => introStory;
        /// <summary>Tutorial overlay text.</summary>
        public string TutorialText => tutorialText;
        /// <summary>Hint shown under the conveyor.</summary>
        public string GameHint => gameHint;
        /// <summary>End screen title.</summary>
        public string EndTitle => endTitle;
        /// <summary>End screen title when the mess meter filled up.</summary>
        public string InspectionFailedTitle => inspectionFailedTitle;

        /// <summary>Mess meter capacity (0 = disabled).</summary>
        public float MessMax => messMax;
        /// <summary>Mess added per missed item.</summary>
        public float MessPerMiss => messPerMiss;
        /// <summary>Mess added per wrong sort.</summary>
        public float MessPerWrong => messPerWrong;
        /// <summary>Mess removed per correct sort.</summary>
        public float MessCleanPerCorrect => messCleanPerCorrect;

        /// <summary>Use <see cref="Seed"/> for reproducible rounds.</summary>
        public bool UseFixedSeed => useFixedSeed;
        /// <summary>Random seed when <see cref="UseFixedSeed"/> is set.</summary>
        public int Seed => seed;

        /// <summary>True if a pantti item dropped on <paramref name="bin"/> gets the deposit feedback.</summary>
        public bool IsPanttiWrongBin(WasteCategory bin)
        {
            foreach (var c in panttiWrongBins)
                if (c == bin) return true;
            return false;
        }

        private void OnValidate()
        {
            minPanttiItems = Mathf.Min(minPanttiItems, itemsPerRound);
            minTrapItems = Mathf.Min(minTrapItems, itemsPerRound);
            twoStarRatio = Mathf.Min(twoStarRatio, threeStarRatio);
            oneStarRatio = Mathf.Min(oneStarRatio, twoStarRatio);
        }
    }
}
