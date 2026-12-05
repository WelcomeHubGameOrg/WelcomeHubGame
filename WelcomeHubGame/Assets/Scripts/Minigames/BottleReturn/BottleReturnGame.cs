using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Bottle Return: drag deposit (pantti) bottles and cans into the machine's pipe, everything else into the trash.
//
// SETUP: empty scene, empty GameObject, add this component, press Play.
// Items and levels are edited in the Inspector. The rest of the UI is built in code (placeholder look).
//
// RULES
//  - deposit item -> pipe:  it slides into the machine, its money is added
//  - deposit item -> trash: its money is lost
//  - other item   -> trash: correct
//  - other item   -> pipe:  rejected, -5 s, the item gets STUCK in the mouth of the pipe.
//                           The pipe is blocked until you take it out and throw it in the trash.
//  - the level ends when the bag is empty and nothing is stuck. To pass, the money earned must reach
//    the required % and the time must not run out.
//  - P / Esc or the II button pauses.
public class BottleReturnGame : MinigameController
{
    const float ItemSize = 120f;
    const string MutedKey = "BottleReturnMuted";

    enum State { Intro, Playing, Result }

    [Header("Rules")]
    [Tooltip("Seconds lost when a non-deposit item is put into the machine.")]
    [SerializeField] private float wrongPenaltySeconds = 5f;

    [Header("Items (add your own here: name, picture, deposit, value, tier)")]
    [SerializeField] private List<BottleItemType> items = BottleItemType.CreateDefaults();
    [Tooltip("Show the item name on the item. Items without a picture always show it.")]
    [SerializeField] private bool showItemNames = false;

    [Header("Levels (one entry per level)")]
    [SerializeField]
    private BottleLevelConfig[] levels =
    {
        new BottleLevelConfig { timeLimit = 30f, itemCount = 8,  maxTier = 1, depositShare = 0.6f,  requiredMoneyPercent = 75 },
        new BottleLevelConfig { timeLimit = 30f, itemCount = 14, maxTier = 2, depositShare = 0.55f, requiredMoneyPercent = 75 },
        new BottleLevelConfig { timeLimit = 30f, itemCount = 20, maxTier = 3, depositShare = 0.5f,  requiredMoneyPercent = 75 },
    };

    [Header("Info page (check the facts on palpa.fi before release)")]
    [SerializeField] private string infoTitle = "How pantti works";
    [TextArea(6, 16)]
    [SerializeField]
    private string infoBody =
        "In Finland many drinks in cans, plastic bottles and glass bottles come with a small deposit, called pantti. " +
        "You get it back when you return the empty container to a return machine, usually in a supermarket.\n\n" +
        "Some containers, like milk cartons, juice cartons, wine bottles and food tins, do not have a deposit and do not go into the machine.\n\n" +
        "The machine recognises a container by its barcode and shape, so a damaged or crushed one can be rejected.\n\n" +
        "The deposit depends on the size and type of the container.";

    [Header("Win screen")]
    [TextArea(2, 5)]
    [SerializeField] private string winFact = "Fun fact: in Finland, well over 90% of deposit cans and bottles are returned.";

    [Header("Audio (all optional)")]
    [SerializeField] private AudioClip musicClip;
    [SerializeField] private AudioClip pickClip;
    [SerializeField] private AudioClip acceptClip;
    [SerializeField] private AudioClip rejectClip;
    [SerializeField] private AudioClip trashClip;
    [SerializeField] private AudioClip levelCompleteClip;
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip winClip;
    [SerializeField] private AudioClip clickClip;

    [Header("Scene art (optional). Empty = loaded from Resources/BottleReturn/")]
    [SerializeField] private Sprite backgroundSprite;
    [SerializeField] private Sprite bagSprite;
    [SerializeField] private Sprite machineSprite;
    [SerializeField] private Sprite trashSprite;
    [SerializeField] private Sprite roundedSprite;

    [Header("Backend API")]
    [Tooltip("Backend database ID for Bottle Return. Leave 0 until it is registered.")]
    [SerializeField] private int minigameId = 0;

    // ---- state ----
    private State state = State.Intro;
    private int levelIndex;
    private float timeLeft;
    private int earnedCents;
    private int maxCents;
    private int requiredCents;
    private int totalCents;
    private float feedbackTimer;
    private bool isPaused;
    private bool muted;
    private bool resultSubmissionStarted;
    private bool hasWon;
    private bool isReturningToMap;
    private System.DateTime runStartedAt;
    private Task pendingSubmit = Task.CompletedTask;
    private BottleReturnApiReporter apiReporter;

    private readonly List<BottleItemView> bagItems = new List<BottleItemView>();
    private readonly List<BottleItemView> slidingItems = new List<BottleItemView>();
    private BottleItemView stuckItem;
    private int slidingCount;

    private AudioSource musicSource;
    private AudioSource sfxSource;

    // ---- UI ----
    private RectTransform root;
    private Image machineImage;
    private Color machineBaseColor;
    private Sprite roundSprite;
    private Coroutine machineFx;
    private RectTransform bagRect;
    private RectTransform machineRect;
    private RectTransform mouthRect;
    private RectTransform pipeEndRect;
    private RectTransform trashRect;
    private RectTransform dragLayer;
    private TMP_Text levelText;
    private TMP_Text timerText;
    private TMP_Text moneyText;
    private TMP_Text feedbackText;
    private GameObject pauseButtonObject;
    private GameObject pausePanel;
    private TMP_Text soundLabel;
    private GameObject infoPanel;
    private GameObject overlayRoot;
    private TMP_Text overlayTitle;
    private TMP_Text overlayBody;
    private TMP_Text primaryLabel;
    private TMP_Text secondaryLabel;
    private Button primaryButton;
    private Button secondaryButton;
    private Button overlayBackButton;
    private System.Action primaryAction;
    private System.Action secondaryAction;

    private static readonly Color ButtonColor = new Color(0.18f, 0.55f, 0.30f, 1f);
    private static readonly Color DarkText = new Color(0.12f, 0.12f, 0.14f, 1f);

    public RectTransform DragLayer => dragLayer;
    public bool CanDrag => state == State.Playing && !isPaused;

    // =====================================================================
    // setup
    // =====================================================================

    void Awake()
    {
        apiReporter = new BottleReturnApiReporter(minigameId);

        if (levels == null)
        {
            levels = new BottleLevelConfig[0];
        }

        muted = PlayerPrefs.GetInt(MutedKey, 0) == 1;
        AudioListener.volume = muted ? 0f : 1f;

        musicSource = gameObject.AddComponent<AudioSource>();
        musicSource.loop = true;
        musicSource.playOnAwake = false;
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        EnsureEventSystem();
        BuildUI();
        ResetToIntro();
    }

    void OnDestroy()
    {
        // never leave the game frozen if the scene is closed while paused
        Time.timeScale = 1f;
    }

#if !UNITY_EDITOR
    // browser tab / window lost focus: pause automatically
    void OnApplicationFocus(bool hasFocus)
    {
        if (!hasFocus)
        {
            Pause();
        }
    }
#endif

    static void EnsureEventSystem()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        }
    }

    void Update()
    {
        HandleKeys();

        bool showPause = state == State.Playing;
        if (pauseButtonObject.activeSelf != showPause)
        {
            pauseButtonObject.SetActive(showPause);
        }

        if (feedbackTimer > 0f)
        {
            feedbackTimer -= Time.deltaTime;
            if (feedbackTimer <= 0f)
            {
                feedbackText.text = "";
            }
        }

        if (state != State.Playing || isPaused)
        {
            return;
        }

        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateHud();
            Fail("Time's up!", "You still had items left.");
            return;
        }

        UpdateHud();
    }

    void HandleKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || !(keyboard.escapeKey.wasPressedThisFrame || keyboard.pKey.wasPressedThisFrame))
        {
            return;
        }

        if (infoPanel.activeSelf)
        {
            CloseInfo();
        }
        else if (isPaused)
        {
            Resume();
        }
        else
        {
            Pause();
        }
    }

    // =====================================================================
    // pause / info / sound
    // =====================================================================

    void Pause()
    {
        if (state != State.Playing || isPaused)
        {
            return;
        }

        isPaused = true;
        Time.timeScale = 0f;
        musicSource.Pause();
        pausePanel.transform.SetAsLastSibling();
        pausePanel.SetActive(true);
    }

    void Resume()
    {
        if (!isPaused)
        {
            return;
        }

        isPaused = false;
        Time.timeScale = 1f;
        musicSource.UnPause();
        pausePanel.SetActive(false);
    }

    void OpenInfo()
    {
        infoPanel.transform.SetAsLastSibling();
        infoPanel.SetActive(true);
    }

    void CloseInfo()
    {
        infoPanel.SetActive(false);
    }

    void ToggleSound()
    {
        muted = !muted;
        AudioListener.volume = muted ? 0f : 1f;
        PlayerPrefs.SetInt(MutedKey, muted ? 1 : 0);
        PlayerPrefs.Save();
        RefreshSoundLabel();
    }

    void RefreshSoundLabel()
    {
        if (soundLabel != null)
        {
            soundLabel.text = muted ? "Sound: Off" : "Sound: On";
        }
    }

    void PlaySfx(AudioClip clip)
    {
        if (clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    void StartMusic()
    {
        if (musicClip == null)
        {
            return;
        }

        musicSource.clip = musicClip;
        musicSource.Play();
    }

    void StopMusic()
    {
        musicSource.Stop();
    }

    public void PlayPickSound()
    {
        PlaySfx(pickClip);
    }

    // =====================================================================
    // game flow
    // =====================================================================

    void ResetToIntro()
    {
        isPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        infoPanel.SetActive(false);
        StopMusic();

        state = State.Intro;
        levelIndex = 0;
        totalCents = 0;
        earnedCents = 0;
        resultSubmissionStarted = false;
        hasWon = false;
        isReturningToMap = false;
        runStartedAt = default;
        pendingSubmit = Task.CompletedTask;
        maxCents = 0;
        requiredCents = 0;
        timeLeft = levels.Length > 0 && levels[0] != null ? levels[0].timeLimit : 0f;
        ClearItems();
        UpdateHud();

        if (levels.Length == 0 || levels[0] == null)
        {
            ShowOverlay(
                "No levels configured",
                "Add at least one valid level to the Levels list on the BottleReturnGame component.",
                "Close",
                () => overlayRoot.SetActive(false),
                null,
                null);
            return;
        }

        ShowOverlay(
            "Bottle Return",
            "Drag deposit bottles and cans into the pipe of the RETURN MACHINE and everything else into the TRASH.\n" +
            "A wrong item gets stuck in the pipe: -" + wrongPenaltySeconds.ToString("0") + " s, and you must take it out and throw it in the trash.\n" +
            "A deposit item in the trash loses its money.\n" +
            "Empty the bag before the time runs out.",
            "Start level 1",
            () => StartLevel(0),
            "Info",
            OpenInfo);
    }

    void StartLevel(int index)
    {
        if (index < 0 || index >= levels.Length || levels[index] == null)
        {
            Debug.LogError("Bottle Return cannot start level " + (index + 1) + ": the level is missing or not configured.");
            ShowOverlay("Level unavailable", "Check the Levels list on the BottleReturnGame component.", "Menu", ResetToIntro, null, null);
            return;
        }

        levelIndex = index;
        BottleLevelConfig config = levels[index];

        isPaused = false;
        Time.timeScale = 1f;

        ClearItems();
        earnedCents = 0;
        maxCents = 0;
        timeLeft = config.timeLimit;

        SpawnItems(config);

        if (bagItems.Count == 0)
        {
            state = State.Result;
            ShowOverlay("No items", "Add at least one item WITH deposit and one WITHOUT deposit to the Items list on the BottleReturnGame component.", "Menu", ResetToIntro, null, null);
            return;
        }

        if (runStartedAt == default)
        {
            runStartedAt = System.DateTime.UtcNow;
        }

        requiredCents = Mathf.CeilToInt(maxCents * config.requiredMoneyPercent / 100f);

        state = State.Playing;
        UpdateHud();
        Feedback("");
        StartMusic();
    }

    void FillPools(int maxTier, List<BottleItemType> deposit, List<BottleItemType> other)
    {
        deposit.Clear();
        other.Clear();

        foreach (BottleItemType type in items)
        {
            if (type == null || type.Tier > maxTier)
            {
                continue;
            }

            (type.HasDeposit ? deposit : other).Add(type);
        }
    }

    void SpawnItems(BottleLevelConfig config)
    {
        List<BottleItemType> deposit = new List<BottleItemType>();
        List<BottleItemType> other = new List<BottleItemType>();
        FillPools(config.maxTier, deposit, other);

        if (deposit.Count == 0 || other.Count == 0)
        {
            Debug.LogWarning("Level " + (levelIndex + 1) + ": the Items list needs at least one deposit and one non-deposit item with Tier <= " + config.maxTier + ". Using every item instead.");
            FillPools(int.MaxValue, deposit, other);
        }

        if (deposit.Count == 0 || other.Count == 0)
        {
            Debug.LogError("Add at least one deposit and one non-deposit item to the Items list.");
            return;
        }

        int count = Mathf.Max(2, config.itemCount);
        int depositCount = Mathf.Clamp(Mathf.RoundToInt(count * config.depositShare), 1, count - 1);

        List<BottleItemType> picks = new List<BottleItemType>();
        for (int i = 0; i < depositCount; i++)
        {
            picks.Add(deposit[Random.Range(0, deposit.Count)]);
        }

        for (int i = depositCount; i < count; i++)
        {
            picks.Add(other[Random.Range(0, other.Count)]);
        }

        for (int i = picks.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            BottleItemType temp = picks[i];
            picks[i] = picks[j];
            picks[j] = temp;
        }

        // lay the items out like a pile in the bag (later ones lie on top of earlier ones)
        const int columns = 3;
        int rows = Mathf.CeilToInt(picks.Count / (float)columns);
        float usableWidth = Mathf.Max(0f, bagRect.rect.width - ItemSize - 20f);
        float usableHeight = Mathf.Max(0f, bagRect.rect.height - ItemSize - 60f);

        for (int i = 0; i < picks.Count; i++)
        {
            BottleItemType type = picks[i];
            int column = i % columns;
            int row = i / columns;

            float x = columns > 1 ? (column / (float)(columns - 1) - 0.5f) * usableWidth : 0f;
            float y = rows > 1 ? (0.5f - row / (float)(rows - 1)) * usableHeight : 0f;
            x += Random.Range(-8f, 8f);
            y += Random.Range(-8f, 8f) - 20f; // the bag title is at the top

            GameObject itemObject = new GameObject(type.Name, typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            itemObject.transform.SetParent(bagRect, false);
            RectTransform itemRect = (RectTransform)itemObject.transform;
            itemRect.anchorMin = new Vector2(0.5f, 0.5f);
            itemRect.anchorMax = new Vector2(0.5f, 0.5f);
            itemRect.pivot = new Vector2(0.5f, 0.5f);
            itemRect.sizeDelta = new Vector2(ItemSize, ItemSize);
            itemRect.anchoredPosition = new Vector2(x, y);

            BottleItemView view = itemObject.AddComponent<BottleItemView>();
            view.Setup(this, type, showItemNames);
            bagItems.Add(view);

            if (type.HasDeposit)
            {
                maxCents += type.Cents;
            }
        }
    }

    // called by BottleItemView when the player lets go of an item
    public void HandleDrop(BottleItemView item, Vector2 screenPosition)
    {
        if (state != State.Playing)
        {
            if (item == stuckItem)
            {
                PlaceAtMouth(item);
            }
            else
            {
                item.ReturnHome();
            }

            return;
        }

        bool onMachine = RectTransformUtility.RectangleContainsScreenPoint(machineRect, screenPosition, null);
        bool onTrash = RectTransformUtility.RectangleContainsScreenPoint(trashRect, screenPosition, null);

        if (onTrash)
        {
            ThrowAway(item);
        }
        else if (item == stuckItem)
        {
            // stays stuck in the mouth of the pipe until it goes to the trash
            PlaceAtMouth(item);
            return;
        }
        else if (onMachine)
        {
            if (stuckItem != null)
            {
                item.ReturnHome();
                Feedback("The pipe is blocked! Take the stuck item out first.");
                return;
            }

            if (item.Type.HasDeposit)
            {
                AcceptInMachine(item);
            }
            else
            {
                RejectFromMachine(item);
            }
        }
        else
        {
            item.ReturnHome();
            return;
        }

        CheckLevelDone();
    }

    void AcceptInMachine(BottleItemView item)
    {
        earnedCents += item.Type.Cents;
        bagItems.Remove(item);
        slidingItems.Add(item);

        PlaySfx(acceptClip);
        MachineFeedback(true);
        Feedback("+" + Money(item.Type.Cents) + " EUR");
        UpdateHud();
        StartCoroutine(SlideIntoPipe(item));
    }

    void RejectFromMachine(BottleItemView item)
    {
        timeLeft -= wrongPenaltySeconds;
        bagItems.Remove(item);
        stuckItem = item;
        PlaceAtMouth(item);

        PlaySfx(rejectClip);
        MachineFeedback(false);
        Feedback("Rejected! -" + wrongPenaltySeconds.ToString("0") + " s. Take it out and throw it in the trash.");

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            UpdateHud();
            Fail("Time's up!", "You still had items left.");
            return;
        }

        UpdateHud();
    }

    void ThrowAway(BottleItemView item)
    {
        if (item.Type.HasDeposit)
        {
            Feedback("Oops! You threw away " + Money(item.Type.Cents) + " EUR.");
        }
        else
        {
            Feedback("Correct.");
        }

        PlaySfx(trashClip);
        RemoveItem(item);
    }

    void CheckLevelDone()
    {
        if (state != State.Playing || bagItems.Count > 0 || stuckItem != null || slidingCount > 0)
        {
            return;
        }

        state = State.Result;
        StopMusic();

        if (earnedCents < requiredCents)
        {
            Fail(
                "Not enough money",
                "You earned " + Money(earnedCents) + " EUR but needed " + Money(requiredCents) + " EUR.\n" +
                "Deposit items thrown in the trash lose their money.");
            return;
        }

        totalCents += earnedCents;
        string stats = "Earned " + Money(earnedCents) + " EUR (needed " + Money(requiredCents) + ")\n" +
                       "Time left: " + timeLeft.ToString("0.0") + " s";

        if (levelIndex + 1 < levels.Length)
        {
            int next = levelIndex + 1;
            PlaySfx(levelCompleteClip);
            ShowOverlay("Level " + (levelIndex + 1) + " complete!", stats, "Start level " + (next + 1), () => StartLevel(next), null, null);
        }
        else
        {
            PlaySfx(winClip);
            ShowOverlay(
                "You returned everything!",
                stats + "\nTotal earned: " + Money(totalCents) + " EUR\n\n" + winFact,
                "Play again",
                RestartAfterSubmission,
                null,
                null);
            SubmitRunResult(true);
        }
    }

    void Fail(string title, string body)
    {
        state = State.Result;
        StopMusic();
        PlaySfx(loseClip);

        int retry = levelIndex;
        ShowOverlay(title, body, "Retry level " + (retry + 1), () => StartLevel(retry), null, null);
    }

    void SubmitRunResult(bool won)
    {
        if (resultSubmissionStarted || runStartedAt == default || apiReporter == null)
        {
            return;
        }

        resultSubmissionStarted = true;
        hasWon = won;

        if (runStartedAt == default)
        {
            runStartedAt = System.DateTime.UtcNow;
        }

        System.DateTime endedAt = System.DateTime.UtcNow;
        int score = won ? 1 : 0;
        pendingSubmit = apiReporter.SubmitResultAsync(score, runStartedAt, endedAt);
    }

    public async void QuitToMap()
    {
        if (isReturningToMap)
        {
            return;
        }

        isReturningToMap = true;
        Time.timeScale = 1f;
        isPaused = false;
        StopMusic();
        pausePanel.SetActive(false);
        overlayRoot.SetActive(false);

        if (!resultSubmissionStarted)
        {
            SubmitRunResult(false);
        }

        await pendingSubmit;

        if (this == null)
        {
            return;
        }

        Finish(hasWon);
    }

    async void RestartAfterSubmission()
    {
        await pendingSubmit;
        if (this == null)
        {
            return;
        }

        ResetToIntro();
    }

    protected override void OnFinished(bool won)
    {
        Time.timeScale = 1f;
        if (GameManager.Instance != null)
        {
            base.OnFinished(won);
        }
        else
        {
            SceneManager.LoadScene("MainMap");
        }
    }

    // =====================================================================
    // items
    // =====================================================================

    // the stuck item sits in the mouth of the pipe
    void PlaceAtMouth(BottleItemView item)
    {
        item.transform.SetParent(machineRect, false);
        item.transform.position = mouthRect.position;
        item.transform.SetAsLastSibling();
    }

    // accepted item: glides to the mouth, then slides down the pipe, shrinking and fading
    IEnumerator SlideIntoPipe(BottleItemView item)
    {
        slidingCount++;

        Transform t = item.transform;
        t.SetParent(machineRect, false);
        t.SetAsLastSibling();

        CanvasGroup canvasGroup = item.GetComponent<CanvasGroup>();
        canvasGroup.blocksRaycasts = false;

        Vector3 from = t.position;
        Vector3 mouth = mouthRect.position;
        const float glideTime = 0.12f;
        float time = 0f;

        while (time < glideTime)
        {
            time += Time.deltaTime;
            t.position = Vector3.Lerp(from, mouth, Mathf.Clamp01(time / glideTime));
            yield return null;
        }

        Vector3 end = pipeEndRect.position;
        const float slideTime = 0.45f;
        time = 0f;

        while (time < slideTime)
        {
            time += Time.deltaTime;
            float k = Mathf.Clamp01(time / slideTime);
            t.position = Vector3.Lerp(mouth, end, k * k);
            t.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, k);
            canvasGroup.alpha = 1f - k * k;
            yield return null;
        }

        slidingItems.Remove(item);
        Destroy(item.gameObject);
        slidingCount--;
        CheckLevelDone();
    }

    // ---- machine feedback: green flash when it accepts, red shake when it rejects ----

    void MachineFeedback(bool accepted)
    {
        if (machineFx != null)
        {
            StopCoroutine(machineFx);
        }

        machineFx = StartCoroutine(accepted ? MachineFlash() : MachineShake());
    }

    void ResetMachineFx()
    {
        machineFx = null;

        if (machineRect != null)
        {
            machineRect.anchoredPosition = Vector2.zero;
        }

        if (machineImage != null)
        {
            machineImage.color = machineBaseColor;
        }
    }

    IEnumerator MachineShake()
    {
        Color red = Color.Lerp(machineBaseColor, new Color(1f, 0.35f, 0.35f, 1f), 0.65f);
        const float duration = 0.4f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            float k = 1f - Mathf.Clamp01(time / duration);
            machineRect.anchoredPosition = new Vector2(Mathf.Sin(time * 70f) * 14f * k, 0f);
            machineImage.color = Color.Lerp(machineBaseColor, red, k);
            yield return null;
        }

        ResetMachineFx();
    }

    IEnumerator MachineFlash()
    {
        Color green = Color.Lerp(machineBaseColor, new Color(0.45f, 1f, 0.55f, 1f), 0.55f);
        const float duration = 0.3f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;
            machineImage.color = Color.Lerp(green, machineBaseColor, Mathf.Clamp01(time / duration));
            yield return null;
        }

        ResetMachineFx();
    }

    void RemoveItem(BottleItemView item)
    {
        bagItems.Remove(item);
        if (item == stuckItem)
        {
            stuckItem = null;
        }

        Destroy(item.gameObject);
    }

    void ClearItems()
    {
        StopAllCoroutines();
        ResetMachineFx();
        slidingCount = 0;

        foreach (BottleItemView item in bagItems)
        {
            if (item != null) Destroy(item.gameObject);
        }

        foreach (BottleItemView item in slidingItems)
        {
            if (item != null) Destroy(item.gameObject);
        }

        if (stuckItem != null)
        {
            Destroy(stuckItem.gameObject);
        }

        bagItems.Clear();
        slidingItems.Clear();
        stuckItem = null;
    }

    // =====================================================================
    // HUD / overlay
    // =====================================================================

    void UpdateHud()
    {
        levelText.text = "Level " + (levelIndex + 1) + " / " + levels.Length;
        timerText.text = timeLeft.ToString("0.0") + " s";
        moneyText.text = Money(earnedCents) + " EUR  (need " + Money(requiredCents) + ")";
    }

    void Feedback(string message)
    {
        feedbackText.text = message;
        feedbackTimer = message.Length > 0 ? 2f : 0f;
    }

    // secondaryText = null hides the second button
    void ShowOverlay(string title, string body, string primaryText, System.Action onPrimary, string secondaryText, System.Action onSecondary)
    {
        overlayTitle.text = title;
        overlayBody.text = body;
        primaryLabel.text = primaryText;
        primaryAction = onPrimary;

        secondaryButton.gameObject.SetActive(secondaryText != null);
        if (secondaryText != null)
        {
            secondaryLabel.text = secondaryText;
        }

        overlayBackButton.interactable = true;
        secondaryAction = onSecondary;

        overlayRoot.transform.SetAsLastSibling();
        overlayRoot.SetActive(true);
    }

    void OnPrimaryClicked()
    {
        PlaySfx(clickClip);
        overlayRoot.SetActive(false);
        System.Action action = primaryAction;
        if (action != null) action();
    }

    void OnSecondaryClicked()
    {
        PlaySfx(clickClip);
        System.Action action = secondaryAction;
        if (action != null) action();
    }

    static string Money(int cents)
    {
        return (cents / 100f).ToString("0.00", CultureInfo.InvariantCulture);
    }

    // =====================================================================
    // UI building (placeholder look)
    // =====================================================================

    void BuildUI()
    {
        GameObject canvasObject = new GameObject("BottleReturnCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;

        root = (RectTransform)canvasObject.transform;

        roundSprite = ResolveSprite(roundedSprite, "ui_round");

        Sprite backgroundArt = ResolveSprite(backgroundSprite, "background");
        RectTransform backgroundRect = CreateBox("Background", root, Vector2.zero, Vector2.one,
            backgroundArt != null ? Color.white : new Color(0.93f, 0.90f, 0.82f, 1f));
        if (backgroundArt != null)
        {
            backgroundRect.GetComponent<Image>().sprite = backgroundArt;
            AspectRatioFitter fitter = backgroundRect.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fitter.aspectRatio = backgroundArt.rect.width / backgroundArt.rect.height;
        }

        Sprite machineArt = ResolveSprite(machineSprite, "machine");
        bagRect = CreatePanel("Bag", new Vector2(0.03f, 0.12f), new Vector2(0.40f, 0.80f), new Color(0.60f, 0.50f, 0.35f, 1f), "BAG", ResolveSprite(bagSprite, "bag"));
        machineRect = CreatePanel("Machine", new Vector2(0.44f, 0.12f), new Vector2(0.70f, 0.80f), new Color(0.20f, 0.50f, 0.45f, 1f), "RETURN MACHINE", machineArt);
        trashRect = CreatePanel("Trash", new Vector2(0.74f, 0.12f), new Vector2(0.97f, 0.80f), new Color(0.30f, 0.30f, 0.34f, 1f), "TRASH", ResolveSprite(trashSprite, "trash"));
        machineImage = machineRect.GetComponent<Image>();
        machineBaseColor = machineImage.color;

        if (machineArt == null)
        {
            // placeholder pipe (no picture): a dark tube going down into the machine
            CreateBox("PipeBody", machineRect, new Vector2(0.30f, 0.08f), new Vector2(0.70f, 0.52f), new Color(0.15f, 0.19f, 0.20f, 1f));
            mouthRect = CreateBox("PipeMouth", machineRect, new Vector2(0.18f, 0.50f), new Vector2(0.82f, 0.80f), new Color(0.04f, 0.05f, 0.06f, 1f));
            TMP_Text mouthLabel = CreateText("MouthLabel", mouthRect, new Vector2(0f, 0.82f), new Vector2(1f, 1f), 16f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.6f));
            mouthLabel.text = "INSERT HERE";
        }
        else
        {
            // the picture already has the pipe, this invisible box only marks where its mouth is
            mouthRect = CreateBox("PipeMouth", machineRect, new Vector2(0.18f, 0.50f), new Vector2(0.82f, 0.80f), Color.clear);
        }

        GameObject pipeEndObject = new GameObject("PipeEnd", typeof(RectTransform));
        pipeEndObject.transform.SetParent(machineRect, false);
        pipeEndRect = (RectTransform)pipeEndObject.transform;
        pipeEndRect.anchorMin = new Vector2(0.5f, 0.14f);
        pipeEndRect.anchorMax = new Vector2(0.5f, 0.14f);
        pipeEndRect.anchoredPosition = Vector2.zero;
        pipeEndRect.sizeDelta = Vector2.zero;

        levelText = CreateText("LevelText", root, new Vector2(0.03f, 0.88f), new Vector2(0.30f, 0.98f), 34f, TextAlignmentOptions.Left, DarkText);
        timerText = CreateText("TimerText", root, new Vector2(0.34f, 0.86f), new Vector2(0.60f, 0.99f), 56f, TextAlignmentOptions.Center, DarkText);
        moneyText = CreateText("MoneyText", root, new Vector2(0.60f, 0.88f), new Vector2(0.90f, 0.98f), 26f, TextAlignmentOptions.Right, DarkText);
        feedbackText = CreateText("FeedbackText", root, new Vector2(0.15f, 0.02f), new Vector2(0.85f, 0.10f), 30f, TextAlignmentOptions.Center, DarkText);

        GameObject dragObject = new GameObject("DragLayer", typeof(RectTransform));
        dragObject.transform.SetParent(root, false);
        dragLayer = (RectTransform)dragObject.transform;
        Stretch(dragLayer, Vector2.zero, Vector2.one);

        BuildPauseUI();
        BuildOverlay();
        BuildInfoPanel();
    }

    void BuildPauseUI()
    {
        // pause button, top-right corner
        TMP_Text pauseLabel;
        Button pauseButton = CreateButton(root, "II", new Vector2(0f, 0f), new Vector2(64f, 64f), out pauseLabel, Pause);
        pauseButtonObject = pauseButton.gameObject;
        RectTransform pauseRect = (RectTransform)pauseButtonObject.transform;
        pauseRect.anchorMin = Vector2.one;
        pauseRect.anchorMax = Vector2.one;
        pauseRect.pivot = Vector2.one;
        pauseRect.anchoredPosition = new Vector2(-20f, -20f);
        pauseButtonObject.SetActive(false);

        // pause menu
        pausePanel = CreateDimmedPanel("PausePanel", out RectTransform card, new Vector2(520f, 440f));
        TMP_Text title = CreateText("Title", card, new Vector2(0.05f, 0.80f), new Vector2(0.95f, 0.96f), 52f, TextAlignmentOptions.Center, Color.white);
        title.text = "Paused";

        Vector2 size = new Vector2(320f, 58f);
        TMP_Text unused;
        CreateButton(card, "Resume", new Vector2(0f, 55f), size, out unused, Resume);
        CreateButton(card, "Info", new Vector2(0f, -20f), size, out unused, OpenInfo);
        CreateButton(card, "Sound: On", new Vector2(0f, -95f), size, out soundLabel, ToggleSound);
        CreateButton(card, "Back to Map", new Vector2(0f, -170f), size, out unused, QuitToMap);
        RefreshSoundLabel();

        pausePanel.SetActive(false);
    }

    void BuildOverlay()
    {
        overlayRoot = CreateDimmedPanel("Overlay", out RectTransform card, new Vector2(760f, 480f));

        overlayTitle = CreateText("Title", card, new Vector2(0.05f, 0.76f), new Vector2(0.95f, 0.96f), 52f, TextAlignmentOptions.Center, Color.white);
        overlayBody = CreateText("Body", card, new Vector2(0.08f, 0.36f), new Vector2(0.92f, 0.74f), 30f, TextAlignmentOptions.Center, Color.white);
        overlayBody.enableAutoSizing = true;
        overlayBody.fontSizeMin = 16f;
        overlayBody.fontSizeMax = 28f;

        primaryButton = CreateButton(card, "Start", new Vector2(0f, -120f), new Vector2(380f, 64f), out primaryLabel, OnPrimaryClicked, false);
        secondaryButton = CreateButton(card, "Menu", new Vector2(0f, -195f), new Vector2(380f, 56f), out secondaryLabel, OnSecondaryClicked, false);

        TMP_Text backToMapLabel;
        overlayBackButton = CreateButton(overlayRoot.transform, "Back to Map", Vector2.zero, new Vector2(220f, 56f), out backToMapLabel, QuitToMap);
        backToMapLabel.fontSize = 22f;
        RectTransform backToMapRect = (RectTransform)overlayBackButton.transform;
        backToMapRect.anchorMin = new Vector2(0f, 1f);
        backToMapRect.anchorMax = new Vector2(0f, 1f);
        backToMapRect.pivot = new Vector2(0f, 1f);
        backToMapRect.anchoredPosition = new Vector2(20f, -20f);
    }

    void BuildInfoPanel()
    {
        infoPanel = CreateDimmedPanel("InfoPanel", out RectTransform card, new Vector2(800f, 520f));

        TMP_Text title = CreateText("Title", card, new Vector2(0.05f, 0.86f), new Vector2(0.95f, 0.98f), 44f, TextAlignmentOptions.Center, Color.white);
        title.text = infoTitle;

        TMP_Text body = CreateText("Body", card, new Vector2(0.07f, 0.20f), new Vector2(0.93f, 0.84f), 28f, TextAlignmentOptions.TopLeft, Color.white);
        body.enableAutoSizing = true;
        body.fontSizeMin = 14f;
        body.fontSizeMax = 28f;
        body.text = infoBody;

        TMP_Text unused;
        CreateButton(card, "Close", new Vector2(0f, -215f), new Vector2(240f, 56f), out unused, CloseInfo);

        infoPanel.SetActive(false);
    }

    // full-screen dark layer (blocks clicks on the game) with a card in the middle
    GameObject CreateDimmedPanel(string panelName, out RectTransform card, Vector2 cardSize)
    {
        GameObject panel = new GameObject(panelName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(root, false);
        Stretch((RectTransform)panel.transform, Vector2.zero, Vector2.one);
        panel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.75f);

        GameObject cardObject = new GameObject("Card", typeof(RectTransform), typeof(Image));
        cardObject.transform.SetParent(panel.transform, false);
        card = (RectTransform)cardObject.transform;
        card.anchorMin = new Vector2(0.5f, 0.5f);
        card.anchorMax = new Vector2(0.5f, 0.5f);
        card.pivot = new Vector2(0.5f, 0.5f);
        card.sizeDelta = cardSize;
        Image cardImage = cardObject.GetComponent<Image>();
        cardImage.color = new Color(0.12f, 0.14f, 0.17f, 0.97f);
        if (roundSprite != null)
        {
            cardImage.sprite = roundSprite;
            cardImage.type = Image.Type.Sliced;
        }
        cardImage.raycastTarget = false;
        return panel;
    }

    RectTransform CreatePanel(string panelName, Vector2 anchorMin, Vector2 anchorMax, Color color, string title, Sprite art)
    {
        RectTransform rect = CreateBox(panelName, root, anchorMin, anchorMax, art != null ? Color.white : color);
        if (art != null)
        {
            rect.GetComponent<Image>().sprite = art;
        }

        TMP_Text label = CreateText(panelName + "Title", rect, new Vector2(0.02f, 0.88f), new Vector2(0.98f, 1f), 24f, TextAlignmentOptions.Center, new Color(1f, 1f, 1f, 0.95f));
        label.text = title;
        label.gameObject.SetActive(art == null); // a picture has its own look, no placeholder title
        return rect;
    }

    static Sprite ResolveSprite(Sprite assigned, string resourceName)
    {
        return assigned != null ? assigned : BottleArt.Load(resourceName);
    }

    static RectTransform CreateBox(string boxName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Color color)
    {
        GameObject box = new GameObject(boxName, typeof(RectTransform), typeof(Image));
        box.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)box.transform;
        Stretch(rect, anchorMin, anchorMax);

        Image image = box.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    static TMP_Text CreateText(string textName, Transform parent, Vector2 anchorMin, Vector2 anchorMax, float size, TextAlignmentOptions alignment, Color color)
    {
        GameObject textObject = new GameObject(textName, typeof(RectTransform));
        textObject.transform.SetParent(parent, false);
        Stretch((RectTransform)textObject.transform, anchorMin, anchorMax);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        text.fontSize = size;
        text.alignment = alignment;
        text.color = color;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    // playsClick: false for the overlay buttons (they play the click themselves)
    Button CreateButton(Transform parent, string label, Vector2 position, Vector2 size, out TMP_Text labelText, System.Action onClick, bool playsClick = true)
    {
        GameObject buttonObject = new GameObject(label + "Button", typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(parent, false);
        RectTransform rect = (RectTransform)buttonObject.transform;
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = buttonObject.GetComponent<Image>();
        image.color = ButtonColor;
        if (roundSprite != null)
        {
            image.sprite = roundSprite;
            image.type = Image.Type.Sliced;
        }

        Button button = buttonObject.GetComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() =>
        {
            if (playsClick)
            {
                PlaySfx(clickClip);
            }

            onClick();
        });

        labelText = CreateText("Label", rect, Vector2.zero, Vector2.one, 30f, TextAlignmentOptions.Center, Color.white);
        labelText.text = label;
        return button;
    }

    static void Stretch(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        rect.localScale = Vector3.one;
    }
}
