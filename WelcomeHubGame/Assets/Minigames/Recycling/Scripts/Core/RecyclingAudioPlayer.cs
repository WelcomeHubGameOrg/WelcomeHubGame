using System.Collections;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Decides <b>when</b> the minigame makes a sound; the team's central <see cref="AudioManager"/> does the
    /// playing (shared mixer, shared volume sliders, shared sound and music libraries). Music starts only from a
    /// user click (browser autoplay rules).
    /// </summary>
    public sealed class RecyclingAudioPlayer : MonoBehaviour
    {
        private RecyclingAudioSet _set;
        // The only source of its own: the combo cue needs a pitch, which AudioManager cannot set per sound.
        // It plays a clip from the shared library into the shared SFX mixer group.
        private AudioSource _pitched;

        /// <summary>The shared master volume, 0–1.</summary>
        public float MasterVolume
        {
            get
            {
                var manager = AudioManager.Instance;
                return manager != null ? manager.GetVolume01(AudioBus.Master) : 1f;
            }
        }

        /// <summary>Assigns the sound IDs. <paramref name="set"/> may be null (silent).</summary>
        public void Setup(RecyclingAudioSet set)
        {
            _set = set;
            var manager = AudioManager.Instance;
            if (manager == null) return;

            _pitched = gameObject.AddComponent<AudioSource>();
            _pitched.playOnAwake = false;
            _pitched.outputAudioMixerGroup = manager.sfxGroup;
        }

        /// <summary>Sets the shared master volume (0–1); it is saved and applies to the whole game.</summary>
        public void SetMasterVolume(float volume)
        {
            var manager = AudioManager.Instance;
            if (manager != null) manager.SetVolume01(AudioBus.Master, Mathf.Clamp01(volume));
        }

        /// <summary>Starts the music loop if it is not playing. Call from a click handler.</summary>
        public void StartMusic()
        {
            // Cancel a pending "music after jingle" from the previous round (Play again during the lose jingle
            // would otherwise switch to the sad theme in the middle of the new round).
            StopAllCoroutines();
            PlayMusic(_set != null ? _set.MusicLoop : MusicID.None);
        }

        /// <summary>Pauses or resumes all game audio (music and effects); button clicks stay audible.</summary>
        public void SetPaused(bool paused)
        {
            if (!AudioManager.HasInstance) return;
            if (paused) AudioManager.Instance.Pause();
            else AudioManager.Instance.Resume();
        }

        /// <summary>Stops the music.</summary>
        public void StopMusic()
        {
            StopAllCoroutines(); // e.g. a pending "music after win jingle"
            if (AudioManager.HasInstance) AudioManager.Instance.StopMusic();
        }

        /// <summary>Plays the landing sound of <paramref name="material"/> (random variant).</summary>
        public void PlayMaterial(WasteMaterial material) => Play(_set != null ? _set.GetMaterialSound(material) : SoundID.None);

        /// <summary>Plays the pick-up sound.</summary>
        public void PlayPickup() => Play(_set != null ? _set.Pickup : SoundID.None);

        /// <summary>Plays the correct cue; from a combo threshold it is the rising combo sound.</summary>
        public void PlayCorrect(int combo)
        {
            if (_set == null) return;
            var clip = combo >= _set.ComboSoundFrom ? ClipOf(_set.Combo) : null;
            if (clip == null || _pitched == null)
            {
                Play(_set.Correct, _set.CueVolume);
                return;
            }

            _pitched.pitch = Mathf.Min(_set.ComboPitchMax, 1f + _set.ComboPitchStep * (combo - _set.ComboSoundFrom));
            _pitched.PlayOneShot(clip, _set.CueVolume * _set.SfxVolume);
        }

        /// <summary>Plays the wrong-sort / miss cue.</summary>
        public void PlayWrong()
        {
            if (_set != null) Play(_set.Wrong, _set.CueVolume);
        }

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
            if (_set != null && _set.ComboMilestone != SoundID.None) StartCoroutine(StampAfterDelay());
        }

        /// <summary>Plays the "combo lost" sound.</summary>
        public void PlayComboLost() => Play(_set != null ? _set.ComboLost : SoundID.None);

        /// <summary>Plays the UI click sound (on the shared UI channel, audible while paused).</summary>
        public void PlayClick()
        {
            if (_set == null || _set.Click == SoundID.None) return;
            var manager = AudioManager.Instance;
            if (manager != null) manager.PlayUISound(_set.Click);
        }

        /// <summary>Plays the rush "knock-knock" (the knock twice).</summary>
        public void PlayKnock()
        {
            if (_set == null || _set.Knock == SoundID.None) return;
            StartCoroutine(KnockTwice());
        }

        /// <summary>
        /// End of round: stops the game music and plays the win or lose jingle; after it, the happy party theme
        /// (won) or the sad theme (lost) loops, so the end screen never falls silent.
        /// </summary>
        public void PlayRoundEnd(bool won)
        {
            StopAllCoroutines();
            if (_set == null || !AudioManager.HasInstance) return;

            AudioManager.Instance.StopMusic(0f);
            var jingle = won ? _set.JingleWin : _set.JingleLose;
            var clip = ClipOf(jingle);
            Play(jingle);
            StartCoroutine(PlayMusicAfter(won ? _set.MusicLoop : _set.LoseMusic, clip != null ? clip.length : 0f));
        }

        private void OnDestroy()
        {
            // Never leave the shared audio paused behind (e.g. scene closed while the pause menu was open).
            if (AudioManager.HasInstance) AudioManager.Instance.Resume();
        }

        private IEnumerator PlayMusicAfter(MusicID music, float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            PlayMusic(music);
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

        private void Play(SoundID sound, float volumeScale = 1f)
        {
            if (sound == SoundID.None) return;
            var manager = AudioManager.Instance;
            if (manager != null) manager.PlaySFX(sound, volumeScale * (_set != null ? _set.SfxVolume : 1f));
        }

        private static void PlayMusic(MusicID music)
        {
            if (music == MusicID.None) return;
            var manager = AudioManager.Instance;
            if (manager != null) manager.PlayMusic(music);
        }

        private static AudioClip ClipOf(SoundID sound)
        {
            if (sound == SoundID.None) return null;
            var manager = AudioManager.Instance;
            return manager != null && manager.soundLibrary != null ? manager.soundLibrary.Get(sound) : null;
        }
    }
}
