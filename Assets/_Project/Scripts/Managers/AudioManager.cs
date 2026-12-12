using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Global audio manager. Call from anywhere:
///     AudioManager.PlayAudio(SoundEffect.UI_Click);
///     AudioManager.PlayAudio(SoundEffect.Weapon_Hit, transform.position);
///
/// Works with zero scene setup as long as a SoundLibrary asset exists at
/// Resources/SoundLibrary. You can also put an AudioManager in your first scene
/// and assign the library manually.
/// </summary>
public class AudioManager : MonoBehaviour
{
    private const string LibraryResourcePath = "SoundLibrary";

    private static AudioManager _instance;
    private static bool _quitting;

    [SerializeField] private SoundLibrary library;
    [SerializeField, Min(1)] private int initialPoolSize = 16;
    [SerializeField, Min(1)] private int maxPoolSize = 48;

    private class Voice
    {
        public AudioSource source;
        public SoundEffectData data;
        public float startTime;
    }

    private readonly List<Voice> _voices = new List<Voice>();
    private readonly Dictionary<SoundEffect, float> _lastPlayed = new Dictionary<SoundEffect, float>();
    private Dictionary<SoundEffect, SoundEffectData> _lookup = new Dictionary<SoundEffect, SoundEffectData>();
    private bool _initialized;

    // ---------------------------------------------------------------- Static API

    /// <summary>Plays a sound effect as 2D audio (UI, music stingers, player feedback).</summary>
    public static void PlayAudio(SoundEffect effect)
    {
        var manager = Instance;
        if (manager != null) manager.Play(effect, null, 1f, 1f);
    }

    /// <summary>Plays a sound effect in 3D space at a world position.</summary>
    public static void PlayAudio(SoundEffect effect, Vector3 position)
    {
        var manager = Instance;
        if (manager != null) manager.Play(effect, position, 1f, 1f);
    }

    /// <summary>Plays a sound effect as 2D audio with runtime volume/pitch multipliers on top of its asset settings.</summary>
    public static void PlayAudio(SoundEffect effect, float volumeMultiplier, float pitchMultiplier = 1f)
    {
        var manager = Instance;
        if (manager != null) manager.Play(effect, null, volumeMultiplier, pitchMultiplier);
    }

    /// <summary>Stops every currently playing instance of this effect (useful for looping sounds).</summary>
    public static void StopAudio(SoundEffect effect)
    {
        var manager = Instance;
        if (manager == null) return;

        foreach (var voice in manager._voices)
        {
            if (voice.data != null && voice.data.effect == effect && voice.source.isPlaying)
            {
                voice.source.Stop();
            }
        }
    }

    /// <summary>Stops all sound effects.</summary>
    public static void StopAll()
    {
        var manager = Instance;
        if (manager == null) return;

        foreach (var voice in manager._voices)
        {
            voice.source.Stop();
        }
    }

    /// <summary>Global volume (0-1), applied to everything via AudioListener.</summary>
    public static void SetMasterVolume(float volume)
    {
        AudioListener.volume = Mathf.Clamp01(volume);
    }

    public static float GetMasterVolume()
    {
        return AudioListener.volume;
    }

    // ------------------------------------------------------------ Singleton setup

    // Keeps statics correct when "Enter Play Mode > Reload Domain" is disabled.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _instance = null;
        _quitting = false;
    }

    private static AudioManager Instance
    {
        get
        {
            if (_instance != null) return _instance;
            if (_quitting) return null;

            // A manager placed in the scene may not have run Awake yet.
            var existing = FindFirstObjectByType<AudioManager>();
            if (existing != null)
            {
                existing.Initialize();
                return _instance;
            }

            var go = new GameObject("AudioManager");
            go.AddComponent<AudioManager>(); // Awake -> Initialize
            return _instance;
        }
    }

    private void Awake()
    {
        Initialize();
    }

    private void OnApplicationQuit()
    {
        _quitting = true;
    }

    private void OnDestroy()
    {
        if (_instance == this) _instance = null;
    }

    private void Initialize()
    {
        if (_initialized) return;

        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }

        _instance = this;
        _initialized = true;

        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);

        if (library == null) library = Resources.Load<SoundLibrary>(LibraryResourcePath);

        if (library == null)
        {
            Debug.LogError("[AudioManager] No SoundLibrary found. Create one (Assets > Create > Audio > Sound Library) " +
                           $"and save it as Assets/Resources/{LibraryResourcePath}.asset, or assign it on the AudioManager.");
        }
        else
        {
            _lookup = library.BuildLookup();
        }

        for (int i = 0; i < initialPoolSize; i++) CreateVoice();
    }

    // ------------------------------------------------------------------ Playback

    private void Play(SoundEffect effect, Vector3? position, float volumeMultiplier, float pitchMultiplier)
    {
        if (effect == SoundEffect.NONE) return;

        if (!_lookup.TryGetValue(effect, out var data))
        {
            Debug.LogWarning($"[AudioManager] {effect} has no SoundEffectData in the SoundLibrary.");
            return;
        }

        var clip = data.GetRandomClip();
        if (clip == null)
        {
            Debug.LogWarning($"[AudioManager] {data.name} has no clips assigned.", data);
            return;
        }

        float now = Time.unscaledTime;

        if (data.cooldown > 0f && _lastPlayed.TryGetValue(effect, out float last) && now - last < data.cooldown)
            return;

        if (data.maxInstances > 0 && CountPlaying(data) >= data.maxInstances)
            return;

        var voice = GetVoice();
        if (voice == null) return;

        _lastPlayed[effect] = now;

        var source = voice.source;
        bool is3D = position.HasValue;

        source.clip = clip;
        source.volume = Mathf.Clamp01(data.volume * volumeMultiplier);
        source.pitch = data.GetRandomPitch() * pitchMultiplier;
        source.loop = data.loop;
        source.outputAudioMixerGroup = data.mixerGroup;
        source.spatialBlend = is3D ? data.spatialBlend : 0f;
        source.minDistance = data.minDistance;
        source.maxDistance = data.maxDistance;
        source.transform.position = is3D ? position.Value : Vector3.zero;

        voice.data = data;
        voice.startTime = now;
        source.Play();
    }

    private int CountPlaying(SoundEffectData data)
    {
        int count = 0;
        foreach (var voice in _voices)
        {
            if (voice.data == data && voice.source.isPlaying) count++;
        }
        return count;
    }

    private Voice GetVoice()
    {
        // 1. Reuse a finished voice.
        foreach (var voice in _voices)
        {
            if (!voice.source.isPlaying) return voice;
        }

        // 2. Grow the pool if allowed.
        if (_voices.Count < maxPoolSize) return CreateVoice();

        // 3. Steal the oldest non-looping voice.
        Voice oldest = null;
        foreach (var voice in _voices)
        {
            if (voice.source.loop) continue;
            if (oldest == null || voice.startTime < oldest.startTime) oldest = voice;
        }

        if (oldest != null) oldest.source.Stop();
        return oldest;
    }

    private Voice CreateVoice()
    {
        var go = new GameObject($"Voice_{_voices.Count}");
        go.transform.SetParent(transform);

        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;

        var voice = new Voice { source = source };
        _voices.Add(voice);
        return voice;
    }
}