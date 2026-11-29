using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Audio clips for the minigame. Every clip is optional.</summary>
    [CreateAssetMenu(fileName = "RecyclingAudioSet", menuName = "Recycling/Audio Set")]
    public sealed class RecyclingAudioSet : ScriptableObject
    {
        [SerializeField] private AudioClip correct = null;
        [SerializeField] private AudioClip wrong = null;
        [SerializeField] private AudioClip pantti = null;
        [SerializeField] private AudioClip drop = null;
        [SerializeField] private AudioClip musicLoop = null;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

        /// <summary>Correct sort SFX.</summary>
        public AudioClip Correct => correct;
        /// <summary>Wrong sort / miss SFX.</summary>
        public AudioClip Wrong => wrong;
        /// <summary>Pantti machine SFX.</summary>
        public AudioClip Pantti => pantti;
        /// <summary>Item dropped SFX.</summary>
        public AudioClip Drop => drop;
        /// <summary>Background music loop.</summary>
        public AudioClip MusicLoop => musicLoop;
        /// <summary>Base SFX volume.</summary>
        public float SfxVolume => sfxVolume;
        /// <summary>Base music volume.</summary>
        public float MusicVolume => musicVolume;
    }
}
