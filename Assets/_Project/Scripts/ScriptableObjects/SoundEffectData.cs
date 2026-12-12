using UnityEngine;
using UnityEngine.Audio;

/// <summary>
/// Configuration for a single sound effect. Create via
/// Assets > Create > Audio > Sound Effect, then add it to the SoundLibrary.
/// </summary>
[CreateAssetMenu(menuName = "Audio/Sound Effect", fileName = "SFX_")]
public class SoundEffectData : ScriptableObject
{
    [Header("Identity")]
    public SoundEffect effect;

    [Header("Clips")]
    [Tooltip("If more than one clip is assigned, one is picked at random (never the same one twice in a row).")]
    public AudioClip[] clips;

    [Header("Playback")]
    [Range(0f, 1f)] public float volume = 1f;
    [Tooltip("Pitch is randomized between X (min) and Y (max) on every play. Use 1,1 for no variation.")]
    public Vector2 pitchRange = new Vector2(1f, 1f);
    public bool loop;
    public AudioMixerGroup mixerGroup;

    [Header("Limits")]
    [Tooltip("Minimum seconds between two plays of this effect. 0 = no limit.")]
    [Min(0f)] public float cooldown = 0f;
    [Tooltip("Max copies playing at the same time. 0 = unlimited.")]
    [Min(0)] public int maxInstances = 0;

    [Header("3D (only used when played at a position)")]
    [Range(0f, 1f)] public float spatialBlend = 1f;
    [Min(0f)] public float minDistance = 1f;
    [Min(0.01f)] public float maxDistance = 25f;

    [System.NonSerialized] private int _lastClipIndex = -1;

    public AudioClip GetRandomClip()
    {
        if (clips == null || clips.Length == 0) return null;
        if (clips.Length == 1) return clips[0];

        int index;
        do
        {
            index = Random.Range(0, clips.Length);
        } while (index == _lastClipIndex);

        _lastClipIndex = index;
        return clips[index];
    }

    public float GetRandomPitch()
    {
        return Random.Range(pitchRange.x, pitchRange.y);
    }

    private void OnValidate()
    {
        pitchRange.x = Mathf.Max(0.1f, pitchRange.x);
        pitchRange.y = Mathf.Max(pitchRange.x, pitchRange.y);
        maxDistance = Mathf.Max(minDistance + 0.01f, maxDistance);
    }
}