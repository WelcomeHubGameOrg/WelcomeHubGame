using System;
using UnityEngine;

namespace WelcomeHub.Minigames.Recycling
{
    // Which sounds the minigame uses. Only IDs, the clips are in the shared SoundLibrary and MusicLibrary.
    [CreateAssetMenu(fileName = "RecyclingAudioSet", menuName = "Recycling/Audio Set")]
    public sealed class RecyclingAudioSet : ScriptableObject
    {
        [Serializable]
        public struct MaterialSound
        {
            public WasteMaterial material;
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

        public SoundID Correct => correct;
        public SoundID Combo => combo;
        public SoundID Wrong => wrong;
        public float CueVolume => cueVolume;
        public SoundID Pickup => pickup;
        public SoundID PanttiCoins => panttiCoins;
        public SoundID Click => click;
        public SoundID Knock => knock;
        public float KnockRepeatDelay => knockRepeatDelay;
        public SoundID ComboMilestone => comboMilestone;
        public SoundID ComboMilestonePaper => comboMilestonePaper;
        public float ComboMilestoneDelay => comboMilestoneDelay;
        public SoundID ComboLost => comboLost;
        public SoundID JingleWin => jingleWin;
        public SoundID JingleLose => jingleLose;
        public MusicID MusicLoop => musicLoop;
        public MusicID LoseMusic => loseMusic;
        public int ComboSoundFrom => comboSoundFrom;
        public float ComboPitchStep => comboPitchStep;
        public float ComboPitchMax => comboPitchMax;
        public float SfxVolume => sfxVolume;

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
