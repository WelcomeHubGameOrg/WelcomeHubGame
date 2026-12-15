using System.Collections.Generic;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // All numbers, texts and references of a round.
    [CreateAssetMenu(fileName = "RoundConfig_", menuName = "Recycling/Round Config")]
    public sealed class RoundConfig : ScriptableObject
    {
        [Header("Content")]
        [SerializeField] private WasteItemData[] itemPool = new WasteItemData[0];
        [Tooltip("Always in every round exactly once; not drawn from the item pool.")]
        [SerializeField] private WasteItemData[] guaranteedItems = new WasteItemData[0];
        [SerializeField] private TargetData[] targets = new TargetData[0];

        [Header("Round")]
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

        [Header("Belt")]
        [Tooltip("Belt speed at round start, reference-canvas px per second.")]
        [SerializeField, Min(1f)] private float beltSpeedStart = 120f;
        [Tooltip("Belt speed at round end (before the rush multiplier), px per second.")]
        [SerializeField, Min(1f)] private float beltSpeedEnd = 170f;
        [Tooltip("Gap between consecutive items in px; the next item spawns as soon as there is room.")]
        [SerializeField, Min(0f)] private float itemGap = 20f;
        [Tooltip("Final seconds of the round with a faster belt; the timer turns red then.")]
        [SerializeField, Min(0f)] private float rushDuration = 20f;
        [SerializeField, Min(1f)] private float rushSpeedMultiplier = 1.5f;

        [Header("Scoring")]
        [SerializeField] private int pointsCorrect = 100;
        [SerializeField] private int comboBonusStep = 20;
        [SerializeField] private int comboBonusCap = 200;
        [SerializeField, Min(0)] private int wrongPenalty = 50;
        [SerializeField, Min(0)] private int missPenalty = 50;

        [Header("Stars")]
        [SerializeField, Range(0f, 1f)] private float threeStarRatio = 0.9f;
        [SerializeField, Range(0f, 1f)] private float twoStarRatio = 0.7f;
        [SerializeField, Range(0f, 1f)] private float oneStarRatio = 0.4f;
        [Tooltip("Stars needed for MinigameController.Finish(won: true).")]
        [SerializeField, Range(0, 3)] private int minStarsToWin = 1;

        [Header("Mess meter")]
        [Tooltip("Meter capacity; when full the inspection fails and the round ends. 0 disables the meter.")]
        [SerializeField, Min(0f)] private float messMax = 10f;
        [SerializeField, Min(0f)] private float messPerMiss = 1f;
        [SerializeField, Min(0f)] private float messPerWrong = 1f;
        [SerializeField, Min(0f)] private float messCleanPerCorrect = 0.25f;

        [Header("Combo feedback")]
        [SerializeField] private ComboFeedbackConfig comboFeedback = null;

        [Header("Online highscores")]
        [Tooltip("Id of this minigame in the team's backend. 0 = no id yet: nothing is sent and no top list is shown.")]
        [SerializeField, Min(0)] private int minigameId = 0;
        [Tooltip("How many entries of the online top list the end screen shows.")]
        [SerializeField, Range(1, 10)] private int leaderboardCount = 5;

        [Header("Look")]
        [Tooltip("Bold font for headings, signs and buttons. Empty = TextMesh Pro default.")]
        [SerializeField] private Font headingFont = null;
        [Tooltip("Font for body text. Empty = TextMesh Pro default.")]
        [SerializeField] private Font bodyFont = null;

        [Header("Background art (optional)")]
        [Tooltip("Wall behind everything. Repeats in both directions. Empty = wooden slats drawn in code.")]
        [SerializeField] private Sprite wallSprite = null;
        [Tooltip("Floor under the bins, 150 px high. Repeats. Empty = concrete drawn in code.")]
        [SerializeField] private Sprite floorSprite = null;
        [Tooltip("Belt surface, 320 px high. Repeats and scrolls to the right, so the left and right edges must match. Empty = rubber drawn in code.")]
        [SerializeField] private Sprite beltSprite = null;
        [Tooltip("Strip at the end of the belt, 24 x 320 px. Repeats. Empty = hazard stripes drawn in code.")]
        [SerializeField] private Sprite beltEndSprite = null;

        [Header("Pantti")]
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

        [Header("Randomness")]
        [SerializeField] private bool useFixedSeed = false;
        [SerializeField] private int seed = 12345;

        public IReadOnlyList<WasteItemData> ItemPool => itemPool;
        public IReadOnlyList<WasteItemData> GuaranteedItems => guaranteedItems;
        public IReadOnlyList<TargetData> Targets => targets;
        public float RoundDuration => roundDuration;
        public int ItemsPerRound => itemsPerRound;
        public int MinPanttiItems => minPanttiItems;
        public int MinTrapItems => minTrapItems;
        public int RefillBatchSize => refillBatchSize;
        public int RefillMinPantti => refillMinPantti;
        public int MinGapBetweenPantti => minGapBetweenPantti;
        public float BeltSpeedStart => beltSpeedStart;
        public float BeltSpeedEnd => beltSpeedEnd;
        public float ItemGap => itemGap;
        public float RushDuration => rushDuration;
        public float RushSpeedMultiplier => rushSpeedMultiplier;
        public int PointsCorrect => pointsCorrect;
        public int ComboBonusStep => comboBonusStep;
        public int ComboBonusCap => comboBonusCap;
        public int WrongPenalty => wrongPenalty;
        public int MissPenalty => missPenalty;
        public float ThreeStarRatio => threeStarRatio;
        public float TwoStarRatio => twoStarRatio;
        public float OneStarRatio => oneStarRatio;
        public int MinStarsToWin => minStarsToWin;
        public ComboFeedbackConfig ComboFeedback => comboFeedback;
        // Id in the team backend, 0 = highscores off
        public int MinigameId => minigameId;
        public int LeaderboardCount => leaderboardCount;
        public Font HeadingFont => headingFont;
        public Font BodyFont => bodyFont;
        // These four can be null, then the background is drawn in code
        public Sprite WallSprite => wallSprite;
        public Sprite FloorSprite => floorSprite;
        public Sprite BeltSprite => beltSprite;
        public Sprite BeltEndSprite => beltEndSprite;
        public Sprite PanttiBadge => panttiBadge;
        public float StudentLunchPrice => studentLunchPrice;
        public string PanttiInBinFeedback => panttiInBinFeedback;
        public float FeedbackDuration => feedbackDuration;
        public int MaxLearnedEntries => maxLearnedEntries;
        public string MissedPrefix => missedPrefix;
        public string IntroTitle => introTitle;
        public string IntroStory => introStory;
        public string TutorialText => tutorialText;
        public string GameHint => gameHint;
        public string EndTitle => endTitle;
        public string InspectionFailedTitle => inspectionFailedTitle;
        public float MessMax => messMax;
        public float MessPerMiss => messPerMiss;
        public float MessPerWrong => messPerWrong;
        public float MessCleanPerCorrect => messCleanPerCorrect;
        public bool UseFixedSeed => useFixedSeed;
        public int Seed => seed;

        // Pantti items in these bins get the special deposit message.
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
