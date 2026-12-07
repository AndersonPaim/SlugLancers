using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum EffectType { Bleeding, Hastened }

public class Effect
{
    public EffectType Type;
    public int TicksLeft;
    public int Age;
    public float Value;
}

public abstract class Combatant : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image _selectedBG;

    protected CombatantProperties Properties;
    protected readonly List<Effect> Effects = new();

    public int CurrentHp { get; private set; }
    public int MaxHp => Properties.hp;
    public bool IsAlive => CurrentHp > 0f;

    public event Action<Combatant, float> OnHpChanged;
    public event Action<Combatant> OnDied;

    public bool HasParried = false;

    public void OnPointerEnter(PointerEventData eventData)
    {
        CombatManager.Instance.SelectedCombatant = this;
        _selectedBG.enabled = true;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (CombatManager.Instance.SelectedCombatant == this)
        {
            CombatManager.Instance.SelectedCombatant = null;
        }

        _selectedBG.enabled = false;
    }

    protected void Initialize(CombatantProperties properties, int input)
    {
        Properties = properties;
        CurrentHp = properties.hp;
        CombatManager.Instance.OnTick += HandleTick;
        CombatManager.Instance.OnTick += TickEffects;
    }

    private void OnDestroy()
    {
        if (CombatManager.Instance == null) return;

        CombatManager.Instance.OnTick -= HandleTick;
        CombatManager.Instance.OnTick -= TickEffects;
    }

    protected abstract void HandleTick();
    
    public bool HasEffect(EffectType type) => Effects.Exists(e => e.Type == type);

    public void AddEffect(EffectType type, int ticks, float value = 0f)
    {
        Effect existing = Effects.Find(e => e.Type == type);

        if (existing != null)
        {
            existing.TicksLeft = ticks;
            existing.Age = 0;
            existing.Value = value;
            return;
        }

        Effects.Add(new Effect { Type = type, TicksLeft = ticks, Value = value });
    }

    private void TickEffects()
    {
        if (!IsAlive) return;

        Effects.RemoveAll(e => e.TicksLeft <= 0);

        for (int i = 0; i < Effects.Count; i++)
        {
            Effect effect = Effects[i];
            effect.Age++;
            effect.TicksLeft--;

            switch (effect.Type)
            {
                // case EffectType TakeDamage(effect.Value, poisonTypes); break;
            }
        }
    }

    public bool OnIncomingHit()
    {
        return false;
    }

    public virtual void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false)
    {
        if (!IsAlive) return;

        float modifier = Properties.GetDamageModifier(damageTypes);
        int final = Mathf.Clamp(Mathf.RoundToInt(amount * modifier), 0, CurrentHp);

        CurrentHp -= final;
        OnHpChanged?.Invoke(this, -final);

        if (!IsAlive) OnDied?.Invoke(this);
    }

    public virtual void Heal(float amount)
    {
        if (!IsAlive) return;

        int healed = Mathf.Clamp(Mathf.RoundToInt(amount), 0, MaxHp - CurrentHp);
        if (healed <= 0) return;

        CurrentHp += healed;
        OnHpChanged?.Invoke(this, healed);
    }
}