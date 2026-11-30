using System;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Intro story with the Start button, plus the first-play tutorial overlay.</summary>
    public sealed class IntroScreen : MonoBehaviour
    {
        private GameObject _introPanel;
        private GameObject _tutorialPanel;
        private RecyclingGameManager _manager;

        /// <summary>Raised when Start is clicked (this click also unlocks audio).</summary>
        public event Action StartClicked;

        /// <summary>Raised when the tutorial is closed.</summary>
        public event Action TutorialClosed;

        /// <summary>Assigns the panels and buttons.</summary>
        public void Setup(GameObject introPanel, GameObject tutorialPanel, Button startButton, Button tutorialButton)
        {
            _introPanel = introPanel;
            _tutorialPanel = tutorialPanel;
            startButton.onClick.AddListener(() => StartClicked?.Invoke());
            tutorialButton.onClick.AddListener(() => TutorialClosed?.Invoke());
        }

        /// <summary>Subscribes to <paramref name="manager"/> events.</summary>
        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnStateChanged += HandleState;
            HandleState(manager.State);
        }

        /// <summary>Swaps the intro panel for the tutorial panel.</summary>
        public void ShowTutorial()
        {
            _introPanel.SetActive(false);
            _tutorialPanel.SetActive(true);
        }

        private void HandleState(GameState state)
        {
            bool visible = state == GameState.Intro;
            gameObject.SetActive(visible);
            if (!visible) return;
            _introPanel.SetActive(true);
            _tutorialPanel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (_manager != null) _manager.OnStateChanged -= HandleState;
        }
    }
}
