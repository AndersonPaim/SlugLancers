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
    [SerializeField] private Image _heroBg;
    [SerializeField] private ActionBg _actionBg;

    public HeroProperties Hero { get; private set; }
    public Combatant SelectedTarget { get; set; }
    public IReadOnlyList<ActionSlot> Slots => _slots;

    private List<ActionSlot> _slots = new();
    private ActionSlot _normalSlot;
    private ActionSlot _specialSlot;
    private ActionSlot _resourceAction;
    private SkillInput _specialInput;
    private SkillInput _shieldInput;
    private int _heroIndex;
    private float _previousHp;
    private Tween _hpFlashTween;
    private Tween _damageTween;

    public void Initialize(HeroProperties hero, int heroIndex, ClassColors classColors)
    {
        base.Initialize(hero, heroIndex);
        Hero = hero;
        _heroIndex = heroIndex;
        _heroBg.color = classColors.ClassColor;
        _actionBg.Initialize(heroIndex, classColors);

        InputManager inputManager = InputManager.Instance;

        _shieldInput = SkillInput.CreateForTags(hero.supportAction, this, heroIndex);
        string actionKey = _shieldInput != null ? _shieldInput.Label : inputManager ? inputManager.GetKeyLabel(heroIndex) : string.Empty;
        _normalSlot = CreateSlot(hero.supportAction, actionKey, _actionsPosition);
        _slots.Add(_normalSlot);

        if (_shieldInput != null)
        {
            _shieldInput.Completed += HandleShieldInputCompleted;
        }

        ActionProperties classAction = hero.classAction;
        if (classAction != null)
        {
            _specialInput = SkillInput.Create(classAction, this, heroIndex);

            if (_specialInput != null)
            {
                _specialInput.Completed += HandleSpecialInputCompleted;

                _specialSlot = CreateSlot(classAction, _specialInput.Label, _actionBg.ActionPos);
                _slots.Add(_specialSlot);
            }
        }

        if (inputManager)
        {
            inputManager.OnActionButtonPressed += HandleActionButtonPressed;
        }

        UpdateUI();
    }

    private ActionSlot CreateSlot(ActionProperties action, string key, Transform parent)
    {
        ActionSlot slot = Instantiate(_actionPrefab, parent);
        slot.Initialize(action, key, _heroBg.color, _actionBg);
        return slot;
    }

    private void Update()
    {
        UpdateInput(_specialInput, _specialSlot);
        UpdateInput(_shieldInput, _normalSlot);
    }

    private void UpdateInput(SkillInput input, ActionSlot slot)
    {
        if (input == null) return;

        CombatManager combat = CombatManager.Instance;

        // Nas portas ignora cooldown e morte, para o grupo nunca ficar preso na escolha.
        bool canBreakDoor = combat.IsChoosingDoor && input is SlashingSkillInput or PiercingSkillInput;
        bool canFight = combat.InCombat && IsAlive && slot.IsReady;

        if (!canBreakDoor && !canFight)
        {
            input.Reset();
            return;
        }

        input.Update(Time.deltaTime);
    }

    public void Dispose()
    {
        if (_specialInput != null)
        {
            _specialInput.Completed -= HandleSpecialInputCompleted;
            _specialInput.Dispose();
            _specialInput = null;
        }

        if (_shieldInput != null)
        {
            _shieldInput.Completed -= HandleShieldInputCompleted;
            _shieldInput.Dispose();
            _shieldInput = null;
        }

        if (!InputManager.Instance) return;

        InputManager.Instance.OnActionButtonPressed -= HandleActionButtonPressed;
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
        if (_shieldInput != null) return;
        if (button != _heroIndex) return;
        if (!IsAlive) return;

        TryUseSlot(_normalSlot);
    }

    private void HandleShieldInputCompleted(IReadOnlyList<Combatant> chosen)
    {
        if (!IsAlive) return;

        TryUseSlot(_normalSlot);
    }

    private void HandleSpecialInputCompleted(IReadOnlyList<Combatant> chosen)
    {
        if (!IsAlive) return;

        if (chosen == null || chosen.Count == 0)
        {
            TryUseSlot(_specialSlot);
            return;
        }

        CombatManager combat = CombatManager.Instance;
        Combatant hovered = combat.SelectedCombatant;

        combat.SelectedCombatant = chosen[0];

        TryUseSlot(_specialSlot, chosen);

        combat.SelectedCombatant = hovered != null && hovered.IsAlive ? hovered : null;
    }

    private bool TryUseSlot(ActionSlot slot, IReadOnlyList<Combatant> chosen = null)
    {
        if (!slot.IsReady) return false;

        List<Combatant> targets = new();

        if (chosen != null)
        {
            targets.AddRange(chosen);
        }
        else if (CombatManager.Instance.SelectedCombatant != null)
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

    public override void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false, bool ignoreDefense = false)
    {
        AudioManager.PlayAudio(SoundEffect.PLAYER_DAMAGE);

        transform.DOPunchScale(new Vector3(0.1f, 0.15f, 0.1f), 0.1f, 10, 0.9f);
        base.TakeDamage(amount, damageTypes, critical, ignoreDefense);
        UpdateUI();
    }

    public override void Heal(float amount)
    {
        base.Heal(amount);
        UpdateUI();
    }
}