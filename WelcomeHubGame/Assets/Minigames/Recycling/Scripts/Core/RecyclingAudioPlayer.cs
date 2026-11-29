using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Plays the minigame's SFX and music. Music starts only from a user click (browser autoplay rules).</summary>
    public sealed class RecyclingAudioPlayer : MonoBehaviour
    {
        private RecyclingAudioSet _set;
        private AudioSource _sfx;
        private AudioSource _music;

        /// <summary>Master volume 0–1 for this minigame only (does not touch AudioListener).</summary>
        public float MasterVolume { get; private set; } = 1f;

        /// <summary>Creates the audio sources. <paramref name="set"/> may be null (silent).</summary>
        public void Setup(RecyclingAudioSet set)
        {
            _set = set;
            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            ApplyVolume();
        }

        /// <summary>Sets the master volume (clamped to 0–1).</summary>
        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        /// <summary>Starts the music loop if a clip is assigned. Call from a click handler.</summary>
        public void StartMusic()
        {
            if (_set == null || _set.MusicLoop == null || _music.isPlaying) return;
            _music.clip = _set.MusicLoop;
            _music.Play();
        }

        /// <summary>Pauses or resumes the music.</summary>
        public void SetMusicPaused(bool paused)
        {
            if (paused) _music.Pause();
            else _music.UnPause();
        }

        /// <summary>Stops the music.</summary>
        public void StopMusic() => _music.Stop();

        /// <summary>Plays the correct-sort sound.</summary>
        public void PlayCorrect() => Play(_set != null ? _set.Correct : null);
        /// <summary>Plays the wrong-sort sound.</summary>
        public void PlayWrong() => Play(_set != null ? _set.Wrong : null);
        /// <summary>Plays the pantti machine sound.</summary>
        public void PlayPantti() => Play(_set != null ? _set.Pantti : null);
        /// <summary>Plays the drop sound.</summary>
        public void PlayDrop() => Play(_set != null ? _set.Drop : null);

        private void Play(AudioClip clip)
        {
            if (clip != null) _sfx.PlayOneShot(clip);
        }

        private void ApplyVolume()
        {
            _sfx.volume = MasterVolume * (_set != null ? _set.SfxVolume : 1f);
            _music.volume = MasterVolume * (_set != null ? _set.MusicVolume : 1f);
        }
    }
}
