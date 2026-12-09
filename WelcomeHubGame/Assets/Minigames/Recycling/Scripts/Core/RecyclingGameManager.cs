using System;
using System.Collections.Generic;
using global::Minigames.Backend;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Entry and exit point of the Recycling minigame. State machine Intro → Playing ⇄ Paused → Ended,
    /// owns the round systems and raises the C# events the UI listens to (§9.3, §9.4).
    /// Returns to the map through the team's <see cref="MinigameController.Finish"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RecyclingGameManager : MinigameController
    {
        private const string TutorialSeenKey = "recycling.tutorialSeen";
        // The team's map scene, opened directly when the scene runs without the GameManager.
        private const string MapSceneName = "MainMap";

        [SerializeField] private RoundConfig config = null;
        [SerializeField] private RecyclingAudioSet audioSet = null;

        private readonly List<string> _learned = new List<string>();
        // Items that ran off the belt while the game was paused (e.g. released during pause); handled on Resume.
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
        // Counts rounds, so a late backend answer for an old round is ignored.
        private int _roundSerial;

        /// <summary>Raised on every state change.</summary>
        public event Action<GameState> OnStateChanged;
        /// <summary>Raised when a round starts (also on restart).</summary>
        public event Action OnRoundStarted;
        /// <summary>Raised when an item appears on the conveyor.</summary>
        public event Action<WasteItemData> OnItemSpawned;
        /// <summary>Raised after a drop on a target: (item, isCorrect).</summary>
        public event Action<WasteItemData, bool> OnItemSorted;
        /// <summary>Raised when an item reaches the end of the conveyor.</summary>
        public event Action<WasteItemData> OnItemMissed;
        /// <summary>Raised with the new score.</summary>
        public event Action<int> OnScoreChanged;
        /// <summary>Raised with the new combo.</summary>
        public event Action<int> OnComboChanged;
        /// <summary>Raised with the new pantti total in euros.</summary>
        public event Action<float> OnMoneyChanged;
        /// <summary>Raised every frame while playing with the remaining seconds.</summary>
        public event Action<float> OnTimeChanged;
        /// <summary>Raised after a correct sort: (target, points gained, new combo). Used by the combo effects.</summary>
        public event Action<SortTarget, int, int> OnCorrectSorted;
        /// <summary>Raised when a combo of at least the configured size is broken: (combo before the mistake).</summary>
        public event Action<int> OnComboLost;
        /// <summary>Raised with the mess meter fill level (0–1).</summary>
        public event Action<float> OnMessChanged;
        /// <summary>Raised with the explanation to show on the feedback card.</summary>
        public event Action<string> OnFeedback;
        /// <summary>Raised once when the round is over.</summary>
        public event Action<RoundResult> OnRoundEnded;
        /// <summary>
        /// Raised after a finished round when the online top list arrived (null = backend not reachable).
        /// Never raised while <see cref="RoundConfig.MinigameId"/> is 0.
        /// </summary>
        public event Action<IReadOnlyList<HighscoreEntry>> OnHighscoresLoaded;

        /// <summary>Current state.</summary>
        public GameState State { get; private set; } = GameState.Intro;

        /// <summary>The round configuration (read-only use by UI).</summary>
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

            // Click sound on every UI button (built once, so this runs once).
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
            {
                _view.Spawner.Spawn(next);
                OnItemSpawned?.Invoke(next);
            }
        }

        /// <summary>Starts (or restarts) a round.</summary>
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

        /// <summary>Pauses a running round or resumes a paused one.</summary>
        public void TogglePause()
        {
            if (State == GameState.Playing) Pause();
            else if (State == GameState.Paused) Resume();
        }

        /// <summary>Resumes a paused round.</summary>
        public void Resume()
        {
            if (State != GameState.Paused) return;
            Time.timeScale = 1f;
            _audio.SetPaused(false);
            _view.Spawner.SetInteractable(true);
            SetState(GameState.Playing);
            ProcessPendingMisses();
        }

        /// <summary>Leaves the minigame. Counts as won only after a finished round with enough stars.</summary>
        public void BackToMap()
        {
            // Time runs again for the map, so freeze the belt first: when the scene is tested on its own (no map
            // to return to) it stays open, and the belt must not start moving under the pause menu.
            _view.Spawner.BeltSpeed = 0f;
            _view.Spawner.SetInteractable(false);
            Time.timeScale = 1f;
            _audio.StopMusic();
            bool won = _lastResult != null && _lastResult.Won;
            Finish(won);

            // Scene started on its own: no GameManager took us back, so open the map scene ourselves (the same
            // fallback as Bottle Return). If the map is not in the build, return to the intro screen instead of
            // leaving a dead pause menu behind.
            if (GameManager.Instance != null) return;
            if (Application.CanStreamedLevelBeLoaded(MapSceneName))
            {
                SceneManager.LoadScene(MapSceneName);
                return;
            }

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
            var data = item.Data;
            int comboBefore = _score.Combo;
            if (isCorrect)
            {
                int gained = _score.RegisterCorrect();
                _mess.Clean();
                OnCorrectSorted?.Invoke(target, gained, _score.Combo);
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
            else
            {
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

            _view.Spawner.Remove(item, isCorrect ? ItemExit.IntoBin : ItemExit.Rejected, target.DropPoint);
            OnItemSorted?.Invoke(data, isCorrect);
            OnScoreChanged?.Invoke(_score.Score);
            OnComboChanged?.Invoke(_score.Combo);
            AfterMessChange();
        }

        private void ProcessPendingMisses()
        {
            var pending = _pendingMisses.ToArray();
            _pendingMisses.Clear();
            foreach (var item in pending)
            {
                if (State != GameState.Playing) break; // a miss can fill the mess meter and end the round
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

            OnItemMissed?.Invoke(data);
            OnScoreChanged?.Invoke(_score.Score);
            OnComboChanged?.Invoke(_score.Combo);
            AfterMessChange();
        }

        private void RaiseComboLost(int comboBefore)
        {
            int lostFrom = config.ComboFeedback != null ? config.ComboFeedback.LostFrom : int.MaxValue;
            if (comboBefore < lostFrom) return;
            _audio.PlayComboLost();
            OnComboLost?.Invoke(comboBefore);
        }

        private void AfterMessChange()
        {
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

        // Sends the score to the team backend, then loads the top list. Never blocks or breaks the game.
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

            // The scene may be gone, or a new round may have started, while waiting for the backend.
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
