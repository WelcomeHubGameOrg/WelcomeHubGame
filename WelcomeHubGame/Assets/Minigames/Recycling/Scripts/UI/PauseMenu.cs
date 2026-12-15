using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WelcomeHub.Minigames.Recycling
{
    // Pause menu with the volume buttons.
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float VolumeStep = 0.1f;

        private TextMeshProUGUI _volumeLabel;
        private float _volume = 1f;
        private RecyclingGameManager _manager;

        public event Action ResumeClicked;
        public event Action RestartClicked;
        public event Action BackToMapClicked;
        public event Action<float> VolumeChanged;

        public void Setup(Button resume, Button restart, Button backToMap, Button volumeDown, Button volumeUp,
            TextMeshProUGUI volumeLabel, float initialVolume)
        {
            _volumeLabel = volumeLabel;
            _volume = Mathf.Clamp01(initialVolume);
            resume.onClick.AddListener(() => ResumeClicked?.Invoke());
            restart.onClick.AddListener(() => RestartClicked?.Invoke());
            backToMap.onClick.AddListener(() => BackToMapClicked?.Invoke());
            volumeDown.onClick.AddListener(() => ChangeVolume(-VolumeStep));
            volumeUp.onClick.AddListener(() => ChangeVolume(VolumeStep));
            RefreshVolumeLabel();
        }

        public void Bind(RecyclingGameManager manager)
        {
            _manager = manager;
            manager.OnStateChanged += HandleState;
            HandleState(manager.State);
        }

        // Only changes the label, doesn't raise VolumeChanged.
        public void SetVolume(float volume)
        {
            _volume = Mathf.Clamp01(Mathf.Round(volume * 10f) / 10f);
            RefreshVolumeLabel();
        }

        private void ChangeVolume(float delta)
        {
            _volume = Mathf.Clamp01(Mathf.Round((_volume + delta) * 10f) / 10f);
            RefreshVolumeLabel();
            VolumeChanged?.Invoke(_volume);
        }

        private void RefreshVolumeLabel() => _volumeLabel.text = $"Volume {Mathf.RoundToInt(_volume * 100f)}%";

        private void HandleState(GameState state) => gameObject.SetActive(state == GameState.Paused);

        private void OnDestroy()
        {
            if (_manager != null) _manager.OnStateChanged -= HandleState;
        }
    }
}
