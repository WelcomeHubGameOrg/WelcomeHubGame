using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    /// <summary>
    /// Which sounds and music the minigame plays, and its audio tuning (§10). The clips themselves live in the
    /// team's shared <c>SoundLibrary</c> / <c>MusicLibrary</c>; this asset only names them by ID.
    /// <c>None</c> means "no sound".
    /// </summary>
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
            public SoundID[] sounds;
        }

        [Header("Feedback cues")]
        [SerializeField] private SoundID correct = SoundID.None;
        [SerializeField] private SoundID combo = SoundID.None;
        [SerializeField] private SoundID wrong = SoundID.None;
        [Tooltip("Volume of the correct/wrong cue played on top of the material sound.")]
        [SerializeField, Range(0f, 1f)] private float cueVolume = 0.6f;

        [Header("Item actions")]
        [SerializeField] private MaterialSound[] materialSounds = new MaterialSound[0];
        [SerializeField] private SoundID pickup = SoundID.None;
        [Tooltip("Played with the correct cue when the pantti machine accepts an item.")]
        [SerializeField] private SoundID panttiCoins = SoundID.None;

        [Header("UI and events")]
        [SerializeField] private SoundID click = SoundID.None;
        [SerializeField] private SoundID knock = SoundID.None;
        [Tooltip("The knock plays twice, this many seconds apart.")]
        [SerializeField, Min(0f)] private float knockRepeatDelay = 0.25f;
        [Tooltip("The thump of the stamp at combo milestones (x5, x10…).")]
        [SerializeField] private SoundID comboMilestone = SoundID.None;
        [Tooltip("Paper slap played with the thump (optional).")]
        [SerializeField] private SoundID comboMilestonePaper = SoundID.None;
        [Tooltip("Seconds between the milestone and its sound: the time the stamp needs to hit the wall.")]
        [SerializeField, Range(0f, 0.5f)] private float comboMilestoneDelay = 0.12f;
        [Tooltip("Played when a combo of x3 or more is broken.")]
        [SerializeField] private SoundID comboLost = SoundID.None;
        [SerializeField] private SoundID jingleWin = SoundID.None;
        [SerializeField] private SoundID jingleLose = SoundID.None;

        [Header("Music")]
        [SerializeField] private MusicID musicLoop = MusicID.None;
        [Tooltip("Loops on the end screen when the round was not won (optional).")]
        [SerializeField] private MusicID loseMusic = MusicID.None;

        [Header("Combo")]
        [Tooltip("Combo from which the combo sound replaces the correct cue.")]
        [SerializeField, Min(2)] private int comboSoundFrom = 3;
        [Tooltip("Pitch added per combo step above comboSoundFrom.")]
        [SerializeField, Range(0f, 0.2f)] private float comboPitchStep = 0.05f;
        [SerializeField, Range(1f, 2f)] private float comboPitchMax = 1.5f;

        [Header("Volume")]
        [Tooltip("Scale of this minigame's sound effects, on top of the shared SFX volume.")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;

        /// <summary>Correct sort cue.</summary>
        public SoundID Correct => correct;
        /// <summary>Correct sort cue while in a combo.</summary>
        public SoundID Combo => combo;
        /// <summary>Wrong sort / miss cue.</summary>
        public SoundID Wrong => wrong;
        /// <summary>Volume scale of the correct/wrong cue.</summary>
        public float CueVolume => cueVolume;
        /// <summary>Item picked up (drag starts).</summary>
        public SoundID Pickup => pickup;
        /// <summary>Coins when the pantti machine accepts an item.</summary>
        public SoundID PanttiCoins => panttiCoins;
        /// <summary>UI button click.</summary>
        public SoundID Click => click;
        /// <summary>Rush start knock (played twice).</summary>
        public SoundID Knock => knock;
        /// <summary>Delay between the two knocks, seconds.</summary>
        public float KnockRepeatDelay => knockRepeatDelay;
        /// <summary>Combo milestone thump.</summary>
        public SoundID ComboMilestone => comboMilestone;
        /// <summary>Paper slap layered on the milestone thump.</summary>
        public SoundID ComboMilestonePaper => comboMilestonePaper;
        /// <summary>Delay of the milestone sound, seconds.</summary>
        public float ComboMilestoneDelay => comboMilestoneDelay;
        /// <summary>Combo broken.</summary>
        public SoundID ComboLost => comboLost;
        /// <summary>End screen jingle when won.</summary>
        public SoundID JingleWin => jingleWin;
        /// <summary>End screen jingle when not won.</summary>
        public SoundID JingleLose => jingleLose;
        /// <summary>Background music loop.</summary>
        public MusicID MusicLoop => musicLoop;
        /// <summary>End screen music when not won.</summary>
        public MusicID LoseMusic => loseMusic;
        /// <summary>Combo from which the combo sound plays.</summary>
        public int ComboSoundFrom => comboSoundFrom;
        /// <summary>Pitch step per combo above <see cref="ComboSoundFrom"/>.</summary>
        public float ComboPitchStep => comboPitchStep;
        /// <summary>Maximum combo sound pitch.</summary>
        public float ComboPitchMax => comboPitchMax;
        /// <summary>Scale of the minigame's sound effects.</summary>
        public float SfxVolume => sfxVolume;

        /// <summary>A random landing sound for <paramref name="material"/>, or <c>None</c> if none is assigned.</summary>
        public SoundID GetMaterialSound(WasteMaterial material)
        {
            foreach (var entry in materialSounds)
            {
                if (entry.material != material || entry.sounds == null || entry.sounds.Length == 0) continue;
                return entry.sounds[UnityEngine.Random.Range(0, entry.sounds.Length)];
            }
            return SoundID.None;
        }
    }
}
