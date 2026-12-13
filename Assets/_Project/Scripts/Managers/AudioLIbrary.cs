using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Holds every SoundEffectData in the game. Create via Assets > Create > Audio > Sound Library.
/// Place the asset at Assets/Resources/SoundLibrary.asset so the AudioManager can find it
/// automatically, or assign it manually on an AudioManager component.
/// </summary>
[CreateAssetMenu(menuName = "Audio/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [SerializeField] private List<SoundEffectData> effects = new List<SoundEffectData>();

    public IReadOnlyList<SoundEffectData> Effects => effects;

    public Dictionary<SoundEffect, SoundEffectData> BuildLookup()
    {
        var lookup = new Dictionary<SoundEffect, SoundEffectData>(effects.Count);
        foreach (var data in effects)
        {
            if (data == null) continue;

            if (lookup.ContainsKey(data.effect))
            {
                Debug.LogWarning($"[SoundLibrary] Duplicate entry for {data.effect} ({data.name}). Ignoring it.", data);
                continue;
            }

            lookup.Add(data.effect, data);
        }
        return lookup;
    }

#if UNITY_EDITOR
    // Tells you in the console which enum values still have no SoundEffectData.
    private void OnValidate()
    {
        var present = new HashSet<SoundEffect>();
        foreach (var data in effects)
        {
            if (data != null) present.Add(data.effect);
        }

        var missing = new List<string>();
        foreach (SoundEffect value in System.Enum.GetValues(typeof(SoundEffect)))
        {
            if (value == SoundEffect.NONE) continue;
            if (!present.Contains(value)) missing.Add(value.ToString());
        }

        if (missing.Count > 0)
        {
            Debug.LogWarning($"[SoundLibrary] No SoundEffectData assigned for: {string.Join(", ", missing)}", this);
        }
    }
#endif
}