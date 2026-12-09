using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>Audio clips and audio tuning for the minigame (§10). Every clip is optional.</summary>
    [CreateAssetMenu(fileName = "RecyclingAudioSet", menuName = "Recycling/Audio Set")]
    public sealed class RecyclingAudioSet : ScriptableObject
    {
        /// <summary>Landing sound variants for one material.</summary>
        [Serializable]
        public struct MaterialSound
        {
            /// <summary>The material.</summary>
            public WasteMaterial material;
            /// <summary>Variants; one is picked at random.</summary>
            public AudioClip[] clips;
        }

        [Header("Feedback cues")]
        [SerializeField] private AudioClip correct = null;
        [SerializeField] private AudioClip combo = null;
        [SerializeField] private AudioClip wrong = null;
        [Tooltip("Volume of the correct/wrong cue played on top of the material sound.")]
        [SerializeField, Range(0f, 1f)] private float cueVolume = 0.6f;

        [Header("Item actions")]
        [SerializeField] private MaterialSound[] materialSounds = new MaterialSound[0];
        [SerializeField] private AudioClip pickup = null;
        [Tooltip("Played with the correct cue when the pantti machine accepts an item.")]
        [SerializeField] private AudioClip panttiCoins = null;

        [Header("UI and events")]
        [SerializeField] private AudioClip click = null;
        [SerializeField] private AudioClip knock = null;
        [Tooltip("The knock clip plays twice, this many seconds apart.")]
        [SerializeField, Min(0f)] private float knockRepeatDelay = 0.25f;
        [Tooltip("The thump of the stamp at combo milestones (x5, x10…).")]
        [SerializeField] private AudioClip comboMilestone = null;
        [Tooltip("Paper slap played with the thump (optional).")]
        [SerializeField] private AudioClip comboMilestonePaper = null;
        [Tooltip("Seconds between the milestone and its sound: the time the stamp needs to hit the wall.")]
        [SerializeField, Range(0f, 0.5f)] private float comboMilestoneDelay = 0.12f;
        [Tooltip("Played when a combo of x3 or more is broken.")]
        [SerializeField] private AudioClip comboLost = null;
        [SerializeField] private AudioClip jingleWin = null;
        [SerializeField] private AudioClip jingleLose = null;

        [Header("Music")]
        [SerializeField] private AudioClip musicLoop = null;
        [Tooltip("Loops on the end screen when the round was not won (optional).")]
        [SerializeField] private AudioClip loseMusic = null;
        [Tooltip("Music pitch during the final rush (faster and higher).")]
        [SerializeField, Range(1f, 2f)] private float rushMusicPitch = 1.15f;

        [Header("Combo")]
        [Tooltip("Combo from which sfx_combo replaces the correct cue.")]
        [SerializeField, Min(2)] private int comboSoundFrom = 3;
        [Tooltip("Pitch added per combo step above comboSoundFrom.")]
        [SerializeField, Range(0f, 0.2f)] private float comboPitchStep = 0.05f;
        [SerializeField, Range(1f, 2f)] private float comboPitchMax = 1.5f;

        [Header("Volume")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.5f;

        /// <summary>Correct sort cue.</summary>
        public AudioClip Correct => correct;
        /// <summary>Correct sort cue while in a combo.</summary>
        public AudioClip Combo => combo;
        /// <summary>Wrong sort / miss cue.</summary>
        public AudioClip Wrong => wrong;
        /// <summary>Volume scale of the correct/wrong cue.</summary>
        public float CueVolume => cueVolume;
        /// <summary>Item picked up (drag starts).</summary>
        public AudioClip Pickup => pickup;
        /// <summary>Coins when the pantti machine accepts an item.</summary>
        public AudioClip PanttiCoins => panttiCoins;
        /// <summary>UI button click.</summary>
        public AudioClip Click => click;
        /// <summary>Rush start knock (played twice).</summary>
        public AudioClip Knock => knock;
        /// <summary>Delay between the two knocks, seconds.</summary>
        public float KnockRepeatDelay => knockRepeatDelay;
        /// <summary>Combo milestone celebration.</summary>
        public AudioClip ComboMilestone => comboMilestone;
        /// <summary>Paper slap layered on the milestone thump; may be null.</summary>
        public AudioClip ComboMilestonePaper => comboMilestonePaper;
        /// <summary>Delay of the milestone sound, seconds.</summary>
        public float ComboMilestoneDelay => comboMilestoneDelay;
        /// <summary>Combo broken.</summary>
        public AudioClip ComboLost => comboLost;
        /// <summary>End screen jingle when won.</summary>
        public AudioClip JingleWin => jingleWin;
        /// <summary>End screen jingle when not won.</summary>
        public AudioClip JingleLose => jingleLose;
        /// <summary>Background music loop.</summary>
        public AudioClip MusicLoop => musicLoop;
        /// <summary>End screen music when not won.</summary>
        public AudioClip LoseMusic => loseMusic;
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

        /// <summary>A random landing clip for <paramref name="material"/>, or null if none is assigned.</summary>
        public AudioClip GetMaterialClip(WasteMaterial material)
        {
            foreach (var entry in materialSounds)
            {
                if (entry.material != material || entry.clips == null || entry.clips.Length == 0) continue;
                return entry.clips[UnityEngine.Random.Range(0, entry.clips.Length)];
            }
            return null;
        }
    }
}
