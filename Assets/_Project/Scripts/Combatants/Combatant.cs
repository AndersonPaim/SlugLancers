using System;
using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public enum EffectType { Bleeding, Hastened, Shielded }

public enum BlockResult { None, Blocked, PerfectBlock }

public class Effect
{
    public EffectType Type;
    public int TicksLeft;
    public int TotalTicks;
    public int Age;
    public float Value;
    public int PerfectWindow;
    public float PerfectValue;
}

public abstract class Combatant : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Image _selectedBG;
    [SerializeField] private GameObject _aliveUI;
    [SerializeField] private GameObject _deadUI;
    [SerializeField] protected TextMeshProUGUI _hpText;
    [SerializeField] private Image _hpBar;
    [SerializeField] private Image _hpGhostBar;

    private float _previousHp;
    private Tween _hpFlashTween;
    private Tween _damageTween;

    protected CombatantProperties Properties;
    protected readonly List<Effect> Effects = new();

    public int CurrentHp { get; private set; }
    public int MaxHp => Properties.hp;
    public bool IsAlive => CurrentHp > 0f;
    public bool IsBlocking => HasEffect(EffectType.Shielded);
    public Image HpBar => _hpBar;
    public Image HpGhostBar => _hpGhostBar;

    public event Action<Combatant, float> OnHpChanged;
    public event Action<Combatant> OnDied;
    public event Action<Effect> OnEffectAdded;
    public event Action<Effect> OnEffectUpdated;
    public event Action<Effect> OnEffectRemoved;

    public virtual void Parry()
    {
        CombatManager.Instance.SpawnFloatingText(this, "PARRY", Color.blueViolet);
        AudioManager.PlayAudio(SoundEffect.PLAYER_PARRY);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!IsAlive) return;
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

    protected virtual void OnDestroy()
    {
        if (CombatManager.Instance == null) return;

        CombatManager.Instance.OnTick -= HandleTick;
        CombatManager.Instance.OnTick -= TickEffects;
    }

    protected abstract void HandleTick();

    public bool HasEffect(EffectType type) => Effects.Exists(e => e.Type == type);

    public void AddEffect(EffectType type, int ticks, float value = 0f, int perfectWindow = 0, float perfectValue = 0f)
    {
        Effect existing = Effects.Find(e => e.Type == type);

        if (existing != null)
        {
            existing.TicksLeft = ticks;
            existing.TotalTicks = ticks;
            existing.Age = 0;
            existing.Value = value;
            existing.PerfectWindow = perfectWindow;
            existing.PerfectValue = perfectValue;
            OnEffectUpdated?.Invoke(existing);
            return;
        }

        Effect effect = new Effect
        {
            Type = type,
            TicksLeft = ticks,
            TotalTicks = ticks,
            Value = value,
            PerfectWindow = perfectWindow,
            PerfectValue = perfectValue
        };
        Effects.Add(effect);
        OnEffectAdded?.Invoke(effect);
    }

    private void TickEffects()
    {
        if (!IsAlive) return;

        for (int i = Effects.Count - 1; i >= 0; i--)
        {
            if (Effects[i].TicksLeft > 0) continue;

            Effect expired = Effects[i];
            Effects.RemoveAt(i);
            OnEffectRemoved?.Invoke(expired);
        }

        for (int i = 0; i < Effects.Count; i++)
        {
            Effect effect = Effects[i];
            effect.Age++;
            effect.TicksLeft--;

            switch (effect.Type)
            {
                case EffectType.Bleeding:
                    TakeDamage(effect.Value, new List<DamageTypes> { DamageTypes.Bleeding });
                    break;
            }

            OnEffectUpdated?.Invoke(effect);
        }
    }

    private void ClearEffects()
    {
        for (int i = Effects.Count - 1; i >= 0; i--)
        {
            Effect effect = Effects[i];
            Effects.RemoveAt(i);
            OnEffectRemoved?.Invoke(effect);
        }
    }

    public BlockResult OnOutgoingHit(bool attackBreaches, out float damageMultiplier)
    {
        damageMultiplier = 1f;

        Effect shield = Effects.Find(e => e.Type == EffectType.Shielded);
        if (shield == null) return BlockResult.None;

        if (shield.Age <= shield.PerfectWindow)
        {
            damageMultiplier = 1f - Mathf.Clamp01(shield.PerfectValue);
            return damageMultiplier <= 0f ? BlockResult.PerfectBlock : BlockResult.Blocked;
        }

        if (attackBreaches) return BlockResult.None;

        damageMultiplier = 1f - Mathf.Clamp01(shield.Value);
        return BlockResult.Blocked;
    }

    public virtual void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false, bool ignoreDefense = false)
    {
        if (GetComponent<EnemyCombatant>() != null)
        {
            Debug.Log("ENEMY TAKE DAMAGE: " + amount);
        }

        if (!IsAlive) return;

        float modifier = ignoreDefense ? 1f : Properties.GetDamageModifier(damageTypes);
        float multiplier = CombatManager.Instance.DamageMultiplier;
        int final = Mathf.Clamp(Mathf.RoundToInt(amount * modifier * multiplier), 0, CurrentHp);

        CurrentHp -= final;
        OnHpChanged?.Invoke(this, -final);

        if (!IsAlive)
        {
            Die();
        }
    }

    public virtual void Die()
    {
        ClearEffects();
        OnDied?.Invoke(this);

        if (_aliveUI) _aliveUI.SetActive(false);
        if (_deadUI) _deadUI.SetActive(true);

        if (CombatManager.Instance.SelectedCombatant == this)
        {
            CombatManager.Instance.SelectedCombatant = null;
        }
    }

    public virtual void Heal(float amount)
    {
        if (!IsAlive) return;

        int healed = Mathf.Clamp(Mathf.RoundToInt(amount), 0, MaxHp - CurrentHp);
        if (healed <= 0) return;

        CurrentHp += healed;
        OnHpChanged?.Invoke(this, healed);
    }

    protected void UpdateUI()
    {
        float target = MaxHp > 0 ? CurrentHp / (float)MaxHp : 0f;
        HpBar.fillAmount = target;

        if (HpGhostBar != null)
        {
            if (CurrentHp < _previousHp)
            {
                _damageTween?.Kill();
                _damageTween = HpGhostBar.DOFillAmount(target, 0.3f).SetDelay(0.1f);
            }
            else if (CurrentHp > _previousHp)
            {
                _damageTween?.Kill();
                HpGhostBar.fillAmount = target;
            }
        }

        if (CurrentHp != _previousHp)
        {
            _hpFlashTween?.Kill();

            if (_hpText)
            {
                _hpText.color = CurrentHp > _previousHp ? Color.green : Color.red;
            }

            _hpFlashTween = _hpText.DOColor(Color.white, 0.3f);
        }

        if (_hpText)
        {
            _hpText.text = CurrentHp.ToString();
        }

        _previousHp = CurrentHp;
    }
}