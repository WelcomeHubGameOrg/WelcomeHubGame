using System.Collections;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Decides which sound to play and when. AudioManager does the actual playing.
    public sealed class RecyclingAudioPlayer : MonoBehaviour
    {
        private RecyclingAudioSet _set;
        // AudioManager can't change the pitch of one sound, so the combo sound needs its own source.
        private AudioSource _pitched;

        public float MasterVolume
        {
            get
            {
                var manager = AudioManager.Instance;
                return manager != null ? manager.GetVolume01(AudioBus.Master) : 1f;
            }
        }

        public void Setup(RecyclingAudioSet set)
        {
            _set = set;
            var manager = AudioManager.Instance;
            if (manager == null) return;

            _pitched = gameObject.AddComponent<AudioSource>();
            _pitched.playOnAwake = false;
            _pitched.outputAudioMixerGroup = manager.sfxGroup;
        }

        public void SetMasterVolume(float volume)
        {
            var manager = AudioManager.Instance;
            if (manager != null) manager.SetVolume01(AudioBus.Master, Mathf.Clamp01(volume));
        }

        // Has to be called from a click, browsers block audio before that.
        public void StartMusic()
        {
            // Otherwise the sad music can start in the new round if you press Play again during the jingle.
            StopAllCoroutines();
            PlayMusic(_set != null ? _set.MusicLoop : MusicID.None);
        }

        // Button clicks can still be heard while paused.
        public void SetPaused(bool paused)
        {
            if (!AudioManager.HasInstance) return;
            if (paused) AudioManager.Instance.Pause();
            else AudioManager.Instance.Resume();
        }

        public void StopMusic()
        {
            StopAllCoroutines();
            if (AudioManager.HasInstance) AudioManager.Instance.StopMusic();
        }

        public void PlayMaterial(WasteMaterial material) => Play(_set != null ? _set.GetMaterialSound(material) : SoundID.None);

        public void PlayPickup() => Play(_set != null ? _set.Pickup : SoundID.None);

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

        public void PlayWrong()
        {
            if (_set != null) Play(_set.Wrong, _set.CueVolume);
        }

        public void PlayPantti()
        {
            if (_set == null) return;
            Play(_set.PanttiCoins);
            Play(_set.Correct, _set.CueVolume);
        }

        public void PlayComboMilestone()
        {
            if (_set != null && _set.ComboMilestone != SoundID.None) StartCoroutine(StampAfterDelay());
        }

        public void PlayComboLost() => Play(_set != null ? _set.ComboLost : SoundID.None);

        public void PlayClick()
        {
            if (_set == null || _set.Click == SoundID.None) return;
            var manager = AudioManager.Instance;
            if (manager != null) manager.PlayUISound(_set.Click);
        }

        public void PlayKnock()
        {
            if (_set == null || _set.Knock == SoundID.None) return;
            StartCoroutine(KnockTwice());
        }

        // Jingle first, then the party music (won) or the sad one (lost).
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
            // Leaving from the pause menu must not keep the audio of the whole game paused.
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
