using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Plays the minigame's SFX and music. Music starts only from a user click (browser autoplay rules).</summary>
    public sealed class RecyclingAudioPlayer : MonoBehaviour
    {
        private RecyclingAudioSet _set;
        private AudioSource _sfx;
        private AudioSource _pitchedSfx;
        private AudioSource _music;

        /// <summary>Master volume 0–1 for this minigame only (does not touch AudioListener).</summary>
        public float MasterVolume { get; private set; } = 1f;

        /// <summary>Creates the audio sources. <paramref name="set"/> may be null (silent).</summary>
        public void Setup(RecyclingAudioSet set)
        {
            _set = set;
            _sfx = CreateSource(false);
            _pitchedSfx = CreateSource(false);
            _music = CreateSource(true);
            ApplyVolume();
        }

        /// <summary>Sets the master volume (clamped to 0–1).</summary>
        public void SetMasterVolume(float volume)
        {
            MasterVolume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        /// <summary>Starts the music loop (normal pitch) if it is not playing. Call from a click handler.</summary>
        public void StartMusic()
        {
            if (_set == null || _set.MusicLoop == null) return;
            _music.pitch = 1f;
            if (_music.isPlaying) return;
            _music.clip = _set.MusicLoop;
            _music.Play();
        }

        /// <summary>Pauses or resumes the music.</summary>
        public void SetMusicPaused(bool paused)
        {
            if (paused) _music.Pause();
            else _music.UnPause();
        }

        /// <summary>Switches the music to rush tempo/pitch or back.</summary>
        public void SetMusicRush(bool rush)
        {
            _music.pitch = rush && _set != null ? _set.RushMusicPitch : 1f;
        }

        /// <summary>Stops the music.</summary>
        public void StopMusic() => _music.Stop();

        /// <summary>Plays the sound for a correct non-pantti sort; uses the rising combo sound from a combo threshold.</summary>
        public void PlayCorrect(int combo)
        {
            if (_set == null) return;
            if (combo < _set.ComboSoundFrom || _set.Combo == null)
            {
                Play(_set.Correct);
                return;
            }

            _pitchedSfx.pitch = Mathf.Min(_set.ComboPitchMax, 1f + _set.ComboPitchStep * (combo - _set.ComboSoundFrom));
            _pitchedSfx.PlayOneShot(_set.Combo);
        }

        /// <summary>Plays the wrong-sort / miss sound.</summary>
        public void PlayWrong() => Play(_set != null ? _set.Wrong : null);
        /// <summary>Plays the pantti machine sound.</summary>
        public void PlayPantti() => Play(_set != null ? _set.Pantti : null);
        /// <summary>Plays the drop sound.</summary>
        public void PlayDrop() => Play(_set != null ? _set.Drop : null);
        /// <summary>Plays the UI click sound.</summary>
        public void PlayClick() => Play(_set != null ? _set.Click : null);
        /// <summary>Plays the rush "knock-knock".</summary>
        public void PlayKnock() => Play(_set != null ? _set.Knock : null);
        /// <summary>Plays the end jingle.</summary>
        public void PlayJingle(bool won) => Play(_set == null ? null : won ? _set.JingleWin : _set.JingleLose);

        private void Play(AudioClip clip)
        {
            if (clip != null) _sfx.PlayOneShot(clip);
        }

        private AudioSource CreateSource(bool loop)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            return source;
        }

        private void ApplyVolume()
        {
            float sfx = MasterVolume * (_set != null ? _set.SfxVolume : 1f);
            _sfx.volume = sfx;
            _pitchedSfx.volume = sfx;
            _music.volume = MasterVolume * (_set != null ? _set.MusicVolume : 1f);
        }
    }
}
