using System.Collections;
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
            // Cancel a pending "music after jingle" from the previous round (Play again during the lose jingle
            // would otherwise switch to the sad theme in the middle of the new round).
            StopAllCoroutines();
            PlayLoop(_set != null ? _set.MusicLoop : null);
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
        public void StopMusic()
        {
            StopAllCoroutines(); // e.g. a pending "music after win jingle"
            _music.Stop();
        }

        /// <summary>Plays the landing sound of <paramref name="material"/> (random variant).</summary>
        public void PlayMaterial(WasteMaterial material) => Play(_set != null ? _set.GetMaterialClip(material) : null);

        /// <summary>Plays the pick-up sound.</summary>
        public void PlayPickup() => Play(_set != null ? _set.Pickup : null);

        /// <summary>Plays the correct cue; from a combo threshold it is the rising combo sound.</summary>
        public void PlayCorrect(int combo)
        {
            if (_set == null) return;
            if (combo < _set.ComboSoundFrom || _set.Combo == null)
            {
                Play(_set.Correct, _set.CueVolume);
                return;
            }

            _pitchedSfx.pitch = Mathf.Min(_set.ComboPitchMax, 1f + _set.ComboPitchStep * (combo - _set.ComboSoundFrom));
            _pitchedSfx.PlayOneShot(_set.Combo, _set.CueVolume);
        }

        /// <summary>Plays the wrong-sort / miss cue.</summary>
        public void PlayWrong() => Play(_set != null ? _set.Wrong : null, _set != null ? _set.CueVolume : 1f);

        /// <summary>Plays the pantti machine: real coins plus the correct cue.</summary>
        public void PlayPantti()
        {
            if (_set == null) return;
            Play(_set.PanttiCoins);
            Play(_set.Correct, _set.CueVolume);
        }

        /// <summary>Plays the combo milestone: the stamp hitting the wall (thump plus paper), timed to the impact.</summary>
        public void PlayComboMilestone()
        {
            if (_set != null && _set.ComboMilestone != null) StartCoroutine(StampAfterDelay());
        }

        /// <summary>Plays the "combo lost" sound.</summary>
        public void PlayComboLost() => Play(_set != null ? _set.ComboLost : null);

        /// <summary>Plays the UI click sound.</summary>
        public void PlayClick() => Play(_set != null ? _set.Click : null);

        /// <summary>Plays the rush "knock-knock" (the knock clip twice).</summary>
        public void PlayKnock()
        {
            if (_set == null || _set.Knock == null) return;
            StartCoroutine(KnockTwice());
        }

        /// <summary>
        /// End of round: stops the game music and plays the win or lose jingle; after it, the happy party theme
        /// (won) or the sad theme (lost) loops, so the end screen never falls silent.
        /// </summary>
        public void PlayRoundEnd(bool won)
        {
            StopAllCoroutines();
            _music.Stop();
            _music.pitch = 1f;
            if (_set == null) return;

            var jingle = won ? _set.JingleWin : _set.JingleLose;
            Play(jingle);
            StartCoroutine(PlayLoopAfter(won ? _set.MusicLoop : _set.LoseMusic, jingle != null ? jingle.length : 0f));
        }

        private IEnumerator PlayLoopAfter(AudioClip clip, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            PlayLoop(clip);
        }

        private void PlayLoop(AudioClip clip)
        {
            if (clip == null) return;
            _music.pitch = 1f;
            if (_music.isPlaying && _music.clip == clip) return;
            _music.clip = clip;
            _music.Play();
        }

        private IEnumerator StampAfterDelay()
        {
            if (_set.ComboMilestoneDelay > 0f) yield return new WaitForSeconds(_set.ComboMilestoneDelay);
            Play(_set.ComboMilestone);
            Play(_set.ComboMilestonePaper);
        }

        private IEnumerator KnockTwice()
        {
            Play(_set.Knock);
            yield return new WaitForSecondsRealtime(_set.KnockRepeatDelay);
            Play(_set.Knock);
        }

        private void Play(AudioClip clip, float volumeScale = 1f)
        {
            if (clip != null) _sfx.PlayOneShot(clip, volumeScale);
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
