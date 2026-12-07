using System.Collections.Generic;
using UnityEngine;

public class StatusEffectBar : MonoBehaviour
{
    [SerializeField] private Combatant _combatant;
    [SerializeField] private StatusEffectSlot _slotPrefab;
    [SerializeField] private Transform _container;
    [SerializeField] private EffectIconSet _icons;

    private readonly Dictionary<Effect, StatusEffectSlot> _slots = new();
    
    private void OnEnable()
    {
        _combatant.OnEffectAdded += HandleAdded;
        _combatant.OnEffectUpdated += HandleUpdated;
        _combatant.OnEffectRemoved += HandleRemoved;
    }

    private void OnDisable()
    {
        _combatant.OnEffectAdded -= HandleAdded;
        _combatant.OnEffectUpdated -= HandleUpdated;
        _combatant.OnEffectRemoved -= HandleRemoved;
    }

    private void HandleAdded(Effect effect)
    {
        if (_slots.ContainsKey(effect)) return;

        StatusEffectSlot slot = Instantiate(_slotPrefab, _container);
        slot.Initialize(effect, _icons != null ? _icons.Get(effect.Type) : null);
        _slots.Add(effect, slot);
    }

    private void HandleUpdated(Effect effect)
    {
        if (_slots.TryGetValue(effect, out StatusEffectSlot slot))
        {
            slot.Refresh();
        }
    }

    private void HandleRemoved(Effect effect)
    {
        if (_slots.Remove(effect, out StatusEffectSlot slot))
        {
            Destroy(slot.gameObject);
        }
    }
}