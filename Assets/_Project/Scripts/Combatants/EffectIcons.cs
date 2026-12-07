using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/EffectIcons")]
public class EffectIconSet : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        public EffectType type;
        public Sprite sprite;
    }

    [SerializeField] private List<Entry> _effects = new();

    public Sprite Get(EffectType type)
    {
        foreach (Entry effect in _effects)
        {
            if (effect.type == type) return effect.sprite;
        }

        return null;
    }
}