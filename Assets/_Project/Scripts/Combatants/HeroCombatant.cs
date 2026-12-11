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
    [SerializeField] private Transform _resourcePosition;

    public HeroProperties Hero { get; private set; }
    public Combatant SelectedTarget { get; set; }
    public IReadOnlyList<ActionSlot> Slots => _slots;

    private List<ActionSlot> _slots = new();
    private ActionSlot _resourceAction;
    private int _inputValue;     // primeiro índice de input das ações deste hero
    private int _resourceIndex;  // índice do input de resource deste hero (um por hero)
    private float _previousHp;
    private Tween _hpFlashTween;
    private Tween _damageTween;

    public void Initialize(HeroProperties hero, int input, int resourceIndex)
    {
        base.Initialize(hero, input);
        Hero = hero;
        _inputValue = input;
        _resourceIndex = resourceIndex;

        InputManager inputManager = InputManager.Instance;
        int i = 0;

        foreach (ActionProperties action in hero.actions)
        {
            string actionKey = inputManager ? inputManager.GetKeyLabel(input + i) : string.Empty;
            ActionSlot slot = Instantiate(_actionPrefab, _actionsPosition);
            slot.Initialize(action, actionKey);
            _slots.Add(slot);
            i++;
        }

        string resourceKey = inputManager ? inputManager.GetResourceKeyLabel(resourceIndex) : string.Empty;

        ActionSlot resource = Instantiate(_actionPrefab, _resourcePosition);
        resource.Initialize(hero.resourceAction, resourceKey);
        _resourceAction = resource;

        InputManager.Instance.OnActionButtonPressed += HandleActionButtonPressed;
        InputManager.Instance.OnResourceButtonPressed += HandleResourceButtonPressed;
        UpdateUI();
    }

    public void Dispose()
    {
        if (!InputManager.Instance) return;

        InputManager.Instance.OnActionButtonPressed -= HandleActionButtonPressed;
        InputManager.Instance.OnResourceButtonPressed -= HandleResourceButtonPressed;
    }

    protected override void OnDestroy()
    {
        Dispose();
        base.OnDestroy();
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

        if (_resourceAction != null) _resourceAction.Tick(speed);
    }

    private void HandleActionButtonPressed(int button)
    {
        int index = button - _inputValue;
        if (index < 0 || index >= _slots.Count) return;
        if (!IsAlive) return;

        TryUseSlot(_slots[index]);
    }

    private void HandleResourceButtonPressed(int button)
    {
        if (button != _resourceIndex) return;
        if (!IsAlive) return;
        if (_resourceAction == null) return;

        TryUseSlot(_resourceAction);
    }

    private bool TryUseSlot(ActionSlot slot)
    {
        if (!slot.IsReady) return false;

        List<Combatant> targets = new();

        if (CombatManager.Instance.SelectedCombatant != null)
        {
            targets.Add(CombatManager.Instance.SelectedCombatant);
        }

        foreach (CombatTag tag in slot.Action.combatTags)
        {
            targets = tag.ResolveTargets(slot.Action, this, targets);
        }

        if (!CombatManager.Instance.TryExecuteAction(slot.Action, this, targets)) return false;

        slot.transform.DOPunchScale(Vector3.one * 0.7f, 0.2f);
        slot.StartCooldown();
        return true;
    }

    public override void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false)
    {
        //Chamar o efeito de take damage aqui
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