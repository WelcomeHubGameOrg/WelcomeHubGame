using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Audio clips and audio tuning for the minigame (§10). Every clip is optional.</summary>
    [CreateAssetMenu(fileName = "RecyclingAudioSet", menuName = "Recycling/Audio Set")]
    public sealed class RecyclingAudioSet : ScriptableObject
    {
        [Header("SFX")]
        [SerializeField] private AudioClip correct = null;
        [SerializeField] private AudioClip combo = null;
        [SerializeField] private AudioClip wrong = null;
        [SerializeField] private AudioClip pantti = null;
        [SerializeField] private AudioClip drop = null;
        [SerializeField] private AudioClip click = null;
        [SerializeField] private AudioClip knock = null;
        [SerializeField] private AudioClip jingleWin = null;
        [SerializeField] private AudioClip jingleLose = null;

        [Header("Music")]
        [SerializeField] private AudioClip musicLoop = null;
        [Tooltip("Music pitch during the final rush (faster and higher).")]
        [SerializeField, Range(1f, 2f)] private float rushMusicPitch = 1.15f;

        [Header("Combo")]
        [Tooltip("Combo from which sfx_combo replaces sfx_correct.")]
        [SerializeField, Min(2)] private int comboSoundFrom = 3;
        [Tooltip("Pitch added per combo step above comboSoundFrom.")]
        [SerializeField, Range(0f, 0.2f)] private float comboPitchStep = 0.05f;
        [SerializeField, Range(1f, 2f)] private float comboPitchMax = 1.5f;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

        /// <summary>Correct sort SFX.</summary>
        public AudioClip Correct => correct;
        /// <summary>Correct sort SFX while in a combo.</summary>
        public AudioClip Combo => combo;
        /// <summary>Wrong sort / miss SFX.</summary>
        public AudioClip Wrong => wrong;
        /// <summary>Pantti machine SFX.</summary>
        public AudioClip Pantti => pantti;
        /// <summary>Item dropped on a target SFX.</summary>
        public AudioClip Drop => drop;
        /// <summary>UI button click SFX.</summary>
        public AudioClip Click => click;
        /// <summary>Final rush start SFX.</summary>
        public AudioClip Knock => knock;
        /// <summary>End screen jingle when won.</summary>
        public AudioClip JingleWin => jingleWin;
        /// <summary>End screen jingle when not won.</summary>
        public AudioClip JingleLose => jingleLose;
        /// <summary>Background music loop.</summary>
        public AudioClip MusicLoop => musicLoop;
        /// <summary>Music pitch during the rush.</summary>
        public float RushMusicPitch => rushMusicPitch;
        /// <summary>Combo from which the combo sound plays.</summary>
        public int ComboSoundFrom => comboSoundFrom;
        /// <summary>Pitch step per combo above <see cref="ComboSoundFrom"/>.</summary>
        public float ComboPitchStep => comboPitchStep;
        /// <summary>Maximum combo sound pitch.</summary>
        public float ComboPitchMax => comboPitchMax;
        /// <summary>Base SFX volume.</summary>
        public float SfxVolume => sfxVolume;
        /// <summary>Base music volume.</summary>
        public float MusicVolume => musicVolume;
    }
}
