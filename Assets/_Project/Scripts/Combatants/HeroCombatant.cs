using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using DG.Tweening;
using UnityEngine.UI;

public class HeroCombatant : Combatant, IDisposable
{
    [SerializeField] private ActionSlot _actionPrefab;
    [SerializeField] private Transform _actionsPosition;

    public HeroProperties Hero { get; }
    public Combatant SelectedTarget { get; set; }
    public IReadOnlyList<ActionSlot> Slots => _slots;

    private List<ActionSlot> _slots = new();
    private int _inputValue;
    private float _previousHp;
    private Tween _hpFlashTween;
    private Tween _damageTween;

    public void Initialize(HeroProperties hero, int input)
    {
        base.Initialize(hero, input);
        _inputValue = input;

        int i = 0;

        foreach (ActionProperties action in hero.actions)
        {
            ActionSlot slot = Instantiate(_actionPrefab, _actionsPosition);
            slot.Initialize(action, input + i);
            _slots.Add(slot);
            i++;
        }

        InputManager.Instance.OnButtonPressed += HandleButtonPressed;
        UpdateUI();
    }

    public void Dispose()
    {
        InputManager.Instance.OnButtonPressed -= HandleButtonPressed;
    }

    protected override void HandleTick()
    {
        float speed = 1;

        Effect effect = Effects.Find((x) => x.Type == EffectType.Hastened);

        if (effect != null)
        {
            speed = effect.Value;
        }

        foreach (ActionSlot slot in _slots) slot.Tick(speed);
    }

    private void HandleButtonPressed(int button)
    {
        Debug.Log($"Button pressed: {button}");
        int index = button - _inputValue;
        if (index < 0 || index >= _slots.Count) return;
        if (!IsAlive) return;

        ActionSlot slot = _slots[index];
        if (!slot.IsReady) return;

        List<Combatant> targets = new();

        if (CombatManager.Instance.SelectedCombatant != null)
        {
            targets.Add(CombatManager.Instance.SelectedCombatant);
        }

        foreach (CombatTag tag in slot.Action.combatTags)
        {
            targets = tag.ResolveTargets(slot.Action, this, targets);
        }

        if (CombatManager.Instance.TryExecuteAction(slot.Action, this, targets))
        {
            Debug.Log($"START COOLDOWN: " + slot.Action.cooldown);
            slot.transform.DOPunchScale(Vector3.one * 0.7f, 0.2f);
            slot.StartCooldown();
        }
    }

    public override void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false)
    {
        base.TakeDamage(amount, damageTypes, critical);
        UpdateUI();
    }

    public override void Heal(float amount)
    {
        base.Heal(amount);
        UpdateUI();
    }

    private void UpdateUI()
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
            _hpText.color = CurrentHp > _previousHp ? Color.green : Color.red;
            _hpFlashTween = _hpText.DOColor(Color.white, 0.3f);
        }

        _hpText.text = CurrentHp.ToString();
        _previousHp = CurrentHp;
    }
}