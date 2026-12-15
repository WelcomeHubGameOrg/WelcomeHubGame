using System;
using System.Collections.Generic;
using global::Minigames.Backend;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WelcomeHub.Minigames.Recycling
{
    // Runs the minigame: Intro -> Playing <-> Paused -> Ended.
    // The UI only listens to the events, it never changes the game itself.
    [DisallowMultipleComponent]
    public sealed class RecyclingGameManager : MinigameController
    {
        private const string TutorialSeenKey = "recycling.tutorialSeen";
        private const string MapSceneName = "MainMap";

        [SerializeField] private RoundConfig config = null;
        [SerializeField] private RecyclingAudioSet audioSet = null;

        private readonly List<string> _learned = new List<string>();
        // Items that reached the end while the game was paused, counted on Resume.
        private readonly List<WasteItem> _pendingMisses = new List<WasteItem>();
        private RecyclingView _view;
        private RoundController _round;
        private ScoreSystem _score;
        private PanttiWallet _wallet;
        private MessMeter _mess;
        private RecyclingAudioPlayer _audio;
        private System.Random _rng;
        private RoundResult _lastResult;
        private bool _rushStarted;
        private RecyclingHighscores _highscores;
        private DateTime _roundStartedAt;
        // To ignore a highscore answer that belongs to an older round.
        private int _roundSerial;

        public event Action<GameState> OnStateChanged;
        public event Action OnRoundStarted;
        public event Action<int> OnScoreChanged;
        public event Action<int> OnComboChanged;
        public event Action<float> OnMoneyChanged; // euros
        public event Action<float> OnTimeChanged; // seconds left, every frame
        public event Action<SortTarget, int, int> OnCorrectSorted; // target, points, combo
        public event Action<int> OnComboLost; // combo before the mistake
        public event Action<float> OnMessChanged; // 0-1
        public event Action<string> OnFeedback;
        public event Action<RoundResult> OnRoundEnded;
        public event Action<IReadOnlyList<HighscoreEntry>> OnHighscoresLoaded; // null = backend not reachable

        public GameState State { get; private set; } = GameState.Intro;
        public RoundConfig Config => config;

        private void Awake()
        {
            if (config == null)
            {
                Debug.LogError("[Recycling] RoundConfig is not assigned.", this);
                enabled = false;
                return;
            }

            Time.timeScale = 1f;
            var ui = new UiFactory(config.HeadingFont, config.BodyFont);
            _view = new RecyclingUiBuilder(ui, config).Build(transform);
            _audio = gameObject.AddComponent<RecyclingAudioPlayer>();
            _audio.Setup(audioSet);
            _round = new RoundController(config);
            _score = new ScoreSystem(config);
            _wallet = new PanttiWallet();
            _mess = new MessMeter(config);
            _highscores = new RecyclingHighscores(config.MinigameId);
            _rng = config.UseFixedSeed ? new System.Random(config.Seed) : new System.Random();

            Wire();
            SetState(GameState.Intro);
            OnTimeChanged?.Invoke(config.RoundDuration);
        }

        private void Wire()
        {
            _view.Hud.Bind(this);
            _view.Feedback.Bind(this);
            _view.Intro.Bind(this);
            _view.Pause.Bind(this);
            _view.End.Bind(this);
            if (_view.Combo != null) _view.Combo.Bind(this);

            _view.Hud.PauseClicked += TogglePause;
            _view.Intro.StartClicked += HandleStartClicked;
            _view.Intro.TutorialClosed += HandleTutorialClosed;
            _view.Pause.ResumeClicked += Resume;
            _view.Pause.RestartClicked += StartRound;
            _view.Pause.BackToMapClicked += BackToMap;
            _view.Pause.SetVolume(_audio.MasterVolume);
            _view.Pause.VolumeChanged += _audio.SetMasterVolume;
            _view.End.PlayAgainClicked += StartRound;
            _view.End.BackToMapClicked += BackToMap;
            _view.Spawner.ItemDropped += HandleItemDropped;
            _view.Spawner.ItemMissed += HandleItemMissed;
            _view.Spawner.ItemPickedUp += _ => _audio.PlayPickup();
            foreach (var target in _view.Targets)
                target.ItemSorted += HandleItemSorted;

            foreach (var button in _view.Root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
                button.onClick.AddListener(_audio.PlayClick);
        }

        private void Update()
        {
            if (EscapePressed() && (State == GameState.Playing || State == GameState.Paused))
                TogglePause();

            if (State != GameState.Playing) return;

            _round.Tick(Time.deltaTime);
            OnTimeChanged?.Invoke(_round.TimeRemaining);

            if (_round.IsTimeUp)
            {
                EndRound();
                return;
            }

            if (!_rushStarted && _round.IsRush)
            {
                _rushStarted = true;
                _audio.PlayKnock();
            }

            _view.Spawner.BeltSpeed = _round.CurrentBeltSpeed;
            if (_round.TryTakeNextItem(_view.Spawner.HasRoomAtStart(config.ItemGap), out var next))
                _view.Spawner.Spawn(next);
        }

        public void StartRound()
        {
            Time.timeScale = 1f;
            _audio.SetPaused(false);
            _audio.StartMusic();
            _rushStarted = false;
            _pendingMisses.Clear();
            _view.Spawner.Clear();
            _learned.Clear();
            _score.Reset();
            _wallet.Reset();
            _mess.Reset();
            _lastResult = null;
            _roundSerial++;
            _roundStartedAt = DateTime.UtcNow;
            _round.Begin(_rng);

            _view.Spawner.SetInteractable(true);
            SetState(GameState.Playing);
            OnRoundStarted?.Invoke();
            OnScoreChanged?.Invoke(_score.Score);
            OnComboChanged?.Invoke(_score.Combo);
            OnMoneyChanged?.Invoke(_wallet.Total);
            OnMessChanged?.Invoke(_mess.Normalized);
            OnTimeChanged?.Invoke(_round.TimeRemaining);
        }

        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            _audio.SetPaused(false);
            _view.Spawner.SetInteractable(true);
            SetState(GameState.Playing);
            ProcessPendingMisses();
        }

        // Counts as won only after a finished round with enough stars.
        public void BackToMap()
        {
            // Stop the belt first, otherwise it starts moving again behind the pause menu.
            _view.Spawner.BeltSpeed = 0f;
            _view.Spawner.SetInteractable(false);
            Time.timeScale = 1f;
            _audio.StopMusic();
            Finish(_lastResult != null && _lastResult.Won);

            // Without a GameManager (scene opened directly) nobody loads the map, so do it here.
            if (GameManager.Instance != null) return;
            if (Application.CanStreamedLevelBeLoaded(MapSceneName))
            {
                SceneManager.LoadScene(MapSceneName);
                return;
            }

            // The map is not in the build
            _view.Spawner.Clear();
            SetState(GameState.Intro);
        }

        private void Pause()
        {
            Time.timeScale = 0f;
            _audio.SetPaused(true);
            _view.Spawner.SetInteractable(false);
            SetState(GameState.Paused);
        }

        private void HandleStartClicked()
        {
            _audio.StartMusic();
            if (PlayerPrefs.GetInt(TutorialSeenKey, 0) == 1) StartRound();
            else _view.Intro.ShowTutorial();
        }

        private void HandleTutorialClosed()
        {
            PlayerPrefs.SetInt(TutorialSeenKey, 1);
            PlayerPrefs.Save();
            StartRound();
        }

        private void HandleItemDropped(WasteItem item, SortTarget target)
        {
            if (State != GameState.Playing)
            {
                _view.Spawner.ReturnToConveyor(item);
                return;
            }

            _audio.PlayMaterial(item.Data.Material);
            target.Receive(item);
        }

        private void HandleItemSorted(SortTarget target, WasteItem item, bool isCorrect)
        {
            if (isCorrect) SortedCorrect(target, item.Data);
            else SortedWrong(target, item.Data);

            _view.Spawner.Remove(item, isCorrect ? ItemExit.IntoBin : ItemExit.Rejected, target.DropPoint);
            AfterItemHandled();
        }

        private void SortedCorrect(SortTarget target, WasteItemData data)
        {
            int points = _score.RegisterCorrect();
            _mess.Clean();
            OnCorrectSorted?.Invoke(target, points, _score.Combo);
            if (config.ComboFeedback != null && config.ComboFeedback.IsMilestone(_score.Combo))
                _audio.PlayComboMilestone();

            if (target.Category == WasteCategory.Pantti && data.HasDeposit)
            {
                _wallet.Add(data.DepositValue);
                OnMoneyChanged?.Invoke(_wallet.Total);
                _audio.PlayPantti();
            }
            else
            {
                _audio.PlayCorrect(_score.Combo);
            }
        }

        private void SortedWrong(SortTarget target, WasteItemData data)
        {
            int comboBefore = _score.Combo;
            _score.RegisterWrong();
            _mess.AddWrong();

            string message = data.HasDeposit && config.IsPanttiWrongBin(target.Category)
                ? config.PanttiInBinFeedback
                : data.FeedbackText;
            RecordLearned(message);
            OnFeedback?.Invoke(message);
            _audio.PlayWrong();
            RaiseComboLost(comboBefore);
        }

        private void ProcessPendingMisses()
        {
            var pending = _pendingMisses.ToArray();
            _pendingMisses.Clear();
            foreach (var item in pending)
            {
                if (State != GameState.Playing) break; // the last miss ended the round
                if (item != null) HandleItemMissed(item);
            }
        }

        private void HandleItemMissed(WasteItem item)
        {
            if (State == GameState.Paused)
            {
                if (!_pendingMisses.Contains(item)) _pendingMisses.Add(item);
                return;
            }
            if (State != GameState.Playing) return;

            var data = item.Data;
            int comboBefore = _score.Combo;
            _score.RegisterMiss();
            RaiseComboLost(comboBefore);
            _mess.AddMiss();
            RecordLearned(data.FeedbackText);
            OnFeedback?.Invoke(config.MissedPrefix + data.FeedbackText);
            _audio.PlayWrong();
            _view.Spawner.Remove(item, ItemExit.FellOff);
            AfterItemHandled();
        }

        private void RaiseComboLost(int comboBefore)
        {
            if (config.ComboFeedback == null || comboBefore < config.ComboFeedback.LostFrom) return;
            _audio.PlayComboLost();
            OnComboLost?.Invoke(comboBefore);
        }

        private void AfterItemHandled()
        {
            OnScoreChanged?.Invoke(_score.Score);
            OnComboChanged?.Invoke(_score.Combo);
            OnMessChanged?.Invoke(_mess.Normalized);
            if (_mess.IsFull && State == GameState.Playing) EndRound(inspectionFailed: true);
        }

        private void EndRound(bool inspectionFailed = false)
        {
            _pendingMisses.Clear();
            _view.Spawner.SetInteractable(false);
            _view.Spawner.Clear();
            _view.Spawner.BeltSpeed = 0f;

            int stars = _score.CalculateStars();
            _lastResult = new RoundResult(_score.Score, _score.Correct, _score.Wrong, _score.Missed, stars,
                _wallet.Total, _wallet.LunchesFor(config.StudentLunchPrice), _learned.ToArray(),
                !inspectionFailed && stars >= config.MinStarsToWin, inspectionFailed);

            _audio.PlayRoundEnd(_lastResult.Won);

            OnScoreChanged?.Invoke(_score.Score);
            OnRoundEnded?.Invoke(_lastResult);
            SetState(GameState.Ended);
            if (_highscores.Enabled) ReportScore(_lastResult.Score, _roundStartedAt, _roundSerial);
        }

        private async void ReportScore(int score, DateTime startedAt, int serial)
        {
            IReadOnlyList<HighscoreEntry> top = null;
            try
            {
                await _highscores.SubmitAsync(score, startedAt, DateTime.UtcNow);
                top = await _highscores.GetTopAsync(config.LeaderboardCount);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Recycling] Highscore backend failed: {e.Message}");
            }

            // The player may have left or started a new round while we waited.
            if (this == null || serial != _roundSerial) return;
            OnHighscoresLoaded?.Invoke(top);
        }

        private void RecordLearned(string message)
        {
            if (string.IsNullOrEmpty(message) || _learned.Contains(message)) return;
            if (_learned.Count < config.MaxLearnedEntries) _learned.Add(message);
        }

        private void SetState(GameState state)
        {
            State = state;
            OnStateChanged?.Invoke(state);
        }

        private void OnDestroy()
        {
            if (State == GameState.Paused) Time.timeScale = 1f;
        }

        private static bool EscapePressed()
        {
#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Escape);
#elif ENABLE_INPUT_SYSTEM
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
#else
            return false;
#endif
        }
    }
}
