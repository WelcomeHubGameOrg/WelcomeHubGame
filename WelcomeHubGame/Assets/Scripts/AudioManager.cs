using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public enum AudioBus
{
    Master,
    Music,
    SFX,
    UI
}

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance
    {
        get
        {
            if (!_instance)
            {
                var prefab = Resources.Load<AudioManager>("AudioManager");
                if (!prefab)
                {
                    Debug.LogError("AudioManager prefab missing from Resources folder");
                    return null;
                }
                _instance = Instantiate(prefab);
            }
            return _instance;
        }
    }
    private static AudioManager _instance;

    [Header("Mixer")] 
    public AudioMixer mixer;
    
    [Header("Sound Library")]
    [Tooltip("Shared lookup table of soundID -> AudioClip, so callers don't need separate clip references")]
    public SoundLibrary soundLibrary;
    
    [Header("Music Library")]
    [Tooltip("Shared lookup table of musicID -> AudioClip, so callers don't need separate clip references")]
    public MusicLibrary musicLibrary;

    // ill change this to enums or something later... probably...
    // these have to match the EXACT exposed parameter names set in the Audio Mixer window
    [Header("Exposed Parameters")]
    public string masterVolumeParam = "MasterVolume";
    public string musicVolumeParam = "MusicVolume";
    public string sfxVolumeParam = "SFXVolume";
    public string uiVolumeParam = "UIVolume";

    [Header("Mixer Groups")] 
    public AudioMixerGroup musicGroup;
    public AudioMixerGroup sfxGroup;
    public AudioMixerGroup uiGroup;

    [Header("Music")]
    [Tooltip("Default crossfade duration in seconds when none is specified per-call")]
    public float defaultFadeDuration = 1.5f;

    private AudioSource _musicSourceA;
    private AudioSource _musicSourceB;
    private AudioSource _activeMusicSource;
    private Coroutine _musicFadeRoutine;
    
    private AudioSource _sfxSource;
    private AudioSource _uiSource;

    private static string VolumeKeyFor(AudioBus bus) => $"AudioManager_{bus}Volume";
    private static string MuteKeyFor(AudioBus bus) => $"AudioManager_{bus}Muted";

    private bool _prefsDirty;
    private readonly bool[] _muted = new bool[Enum.GetValues(typeof(AudioBus)).Length];
    
    public bool IsPaused { get; private set; }
    public bool IsMuted(AudioBus bus) => _muted[(int)bus];
    public static bool HasInstance => _instance;

    /// <summary>
    /// Raised when an audio bus is muted or unmuted, passes the bus and its new state
    /// </summary>
    public event Action<AudioBus, bool> MuteChanged;
    
    private void Awake()
    {
        if (_instance && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        DontDestroyOnLoad(gameObject);

        SetupAudioSources();
        LoadVolumes();
    }

    // just a dirty check whenever we use sliders to adjust volume, so that .Save() isn't called too many times
    private void LateUpdate()
    {
        if (!_prefsDirty) return;
        _prefsDirty = false;
        PlayerPrefs.Save();
    }

    private void SetupAudioSources()
    {
        _musicSourceA = CreateSource("MusicSourceA", musicGroup, loop: true);
        _musicSourceB = CreateSource("MusicSourceB", musicGroup, loop: true);
        _activeMusicSource = _musicSourceA;
        
        _sfxSource = CreateSource("SFXSource", sfxGroup, loop: false);
        _uiSource = CreateSource("UISource", uiGroup, loop: false);
        _uiSource.ignoreListenerPause = true;
    }

    private AudioSource CreateSource(string name, AudioMixerGroup group, bool loop)
    {
        var go = new GameObject(name);
        go.transform.SetParent(transform);
        var src = go.AddComponent<AudioSource>();
        src.outputAudioMixerGroup = group;
        src.loop = loop;
        src.playOnAwake = false;
        return src;
    }

    private void PlayMusic(AudioClip clip, float fadeDuration = -1f)
    {
        if (!clip) return;
        if (_activeMusicSource.clip == clip && _activeMusicSource.isPlaying) return;
        
        float duration = fadeDuration >= 0f ? fadeDuration : defaultFadeDuration;

        if (_musicFadeRoutine != null) StopCoroutine(_musicFadeRoutine);
        _musicFadeRoutine = StartCoroutine(CrossfadeMusic(clip, duration));
    }

    public void PlayMusic(MusicID musicID, float fadeDuration = -1f)
    {
        if (musicID == MusicID.None)
        {
            StopMusic(fadeDuration);
            return;
        }

        if (!musicLibrary)
        {
            Debug.LogWarning("AudioManager: no MusicLibrary assigned");
            return;
        }
        PlayMusic(musicLibrary.Get(musicID), fadeDuration);
    }

    public void StopMusic(float fadeDuration = -1f)
    {
        float duration = fadeDuration >= 0f ? fadeDuration : defaultFadeDuration;
        if (_musicFadeRoutine != null) StopCoroutine(_musicFadeRoutine);
        _musicFadeRoutine = StartCoroutine(FadeOut(_activeMusicSource, duration));
    }

    /// <summary>
    /// Pauses gameplay audio, while keeping UI sounds working as intended.
    /// Additional note: pause state is global and survives scene loads.
    /// If you pause a game, and leave a game while its paused, the pause state will carry over.
    /// Best practice is probably to include a .Resume() in any "quit" functions.
    /// (For the WelcomeHub project, this is included in the MinigameController contract.)
    /// </summary>
    /// <param name="keepMusic">If set to true, music will keep playing.</param>
    public void Pause(bool keepMusic = false)
    {
        if (IsPaused) return;
        IsPaused = true;
        
        AudioListener.pause = true;
        _musicSourceA.ignoreListenerPause = keepMusic;
        _musicSourceB.ignoreListenerPause = keepMusic;
    }

    public void Resume()
    {
        if (!IsPaused) return;
        IsPaused = false;
        
        AudioListener.pause = false;
        _musicSourceA.ignoreListenerPause = false;
        _musicSourceB.ignoreListenerPause = false;
    }
    
    private IEnumerator CrossfadeMusic(AudioClip newClip, float duration)
    {
        AudioSource fadeIn = (_activeMusicSource == _musicSourceA) ? _musicSourceB : _musicSourceA;
        AudioSource fadeOut = _activeMusicSource;
        
        fadeIn.clip = newClip;
        fadeIn.volume = 0f;
        fadeIn.Play();
        
        float startVolOut = fadeOut.volume;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float p = duration <= 0f ? 1f : t / duration;
            fadeIn.volume = Mathf.Lerp(0f, 1f, p);
            fadeOut.volume = Mathf.Lerp(startVolOut, 0f, p);
            yield return null;
        }

        fadeIn.volume = 1f;
        fadeOut.Stop();
        fadeOut.volume = 1f;

        _activeMusicSource = fadeIn;
        _musicFadeRoutine = null;
    }
    
    private IEnumerator FadeOut(AudioSource source, float duration)
    {
        float startVol = source.volume;
        if (duration > 0f)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.unscaledDeltaTime;
                source.volume = Mathf.Lerp(startVol, 0f, t / duration);
                yield return null;
            }
        }
        source.Stop();
        source.volume = 1f;
        _musicFadeRoutine = null;
    }

    private void PlaySFX(AudioClip clip, float volume = 1f)
    {
        if (!clip) return;
        _sfxSource.PlayOneShot(clip, volume);
    }

    public void PlaySFX(SoundID soundID, float volume = 1f)
    {
        if (!soundLibrary)
        {
            Debug.LogWarning("AudioManager: no SoundLibrary assigned");
            return;
        }
        PlaySFX(soundLibrary.Get(soundID), volume);
    }

    private void PlayUISound(AudioClip clip, float volume = 1f)
    {
        if (!clip) return;
        _uiSource.PlayOneShot(clip, volume);
    }

    public void PlayUISound(SoundID soundID, float volume = 1f)
    {
        if (!soundLibrary)
        {
            Debug.LogWarning("AudioManager: no SoundLibrary assigned");
            return;
        }
        PlayUISound(soundLibrary.Get(soundID), volume);
    }

    public void SetMute(AudioBus bus, bool muted)
    {
        if (_muted[(int)bus] == muted) return;
        _muted[(int)bus] = muted;

        PlayerPrefs.SetInt(MuteKeyFor(bus), muted ? 1 : 0);
        PlayerPrefs.Save();

        ApplyBus(bus);
        MuteChanged?.Invoke(bus, muted);
    }
    
    public void ToggleMute(AudioBus bus) => SetMute(bus, !_muted[(int)bus]);
    
    public void SetVolume01(AudioBus bus, float value01)
    {
        PlayerPrefs.SetFloat(VolumeKeyFor(bus), value01);
        ApplyBus(bus);
        _prefsDirty = true;
    }
    public float GetVolume01(AudioBus bus) => PlayerPrefs.GetFloat(VolumeKeyFor(bus), 1f);
    
    
    // --------------------------------
    // These shouldn't be necessary, but leaving in these thin wrappers just in case someone
    // has already used them in their sliders. If no-one has used these, can safely delete this section.
    public void SetMasterVolume01(float v) => SetVolume01(AudioBus.Master, v);
    public void SetMusicVolume01(float v)  => SetVolume01(AudioBus.Music, v);
    public void SetSFXVolume01(float v)    => SetVolume01(AudioBus.SFX, v);
    public void SetUIVolume01(float v)     => SetVolume01(AudioBus.UI, v);

    public float GetMasterVolume01() => GetVolume01(AudioBus.Master);
    public float GetMusicVolume01()  => GetVolume01(AudioBus.Music);
    public float GetSFXVolume01()    => GetVolume01(AudioBus.SFX);
    public float GetUIVolume01()     => GetVolume01(AudioBus.UI);
    // --------------------------------------
    
    private void ApplyMixerVolume(string exposedParam, float value01)
    {
        float dB = value01 <= 0.0001f ? -80f : Mathf.Log10(value01) * 20f;
        mixer.SetFloat(exposedParam, dB);
    }
    
    private void ApplyBus(AudioBus bus)
    {
        float value = _muted[(int)bus] ? 0f : GetVolume01(bus);
        ApplyMixerVolume(ParamFor(bus), value);
    }

    private void LoadVolumes()
    {
        foreach (AudioBus bus in Enum.GetValues(typeof(AudioBus)))
        {
            _muted[(int)bus] = PlayerPrefs.GetInt(MuteKeyFor(bus), 0) == 1;
            ApplyBus(bus);
        }
    }

    private string ParamFor(AudioBus bus) => bus switch
    {
        AudioBus.Master => masterVolumeParam,
        AudioBus.Music => musicVolumeParam,
        AudioBus.SFX => sfxVolumeParam,
        AudioBus.UI => uiVolumeParam,
        _ => throw new ArgumentOutOfRangeException(nameof(bus))
    };
}
