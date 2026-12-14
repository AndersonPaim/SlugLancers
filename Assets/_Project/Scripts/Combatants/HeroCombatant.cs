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
    private ActionSlot _normalSlot;
    private ActionSlot _specialSlot;
    private ActionSlot _resourceAction;
    private SkillInput _specialInput;
    private int _heroIndex;      // índice do input da ação normal e do resource deste hero
    private float _previousHp;
    private Tween _hpFlashTween;
    private Tween _damageTween;

    public void Initialize(HeroProperties hero, int heroIndex)
    {
        base.Initialize(hero, heroIndex);
        Hero = hero;
        _heroIndex = heroIndex;

        InputManager inputManager = InputManager.Instance;

        string actionKey = inputManager ? inputManager.GetKeyLabel(heroIndex) : string.Empty;
        _normalSlot = CreateSlot(hero.supportAction, actionKey, _actionsPosition);
        _slots.Add(_normalSlot);

        ActionProperties special = hero.classAction;
        if (special != null && special.damageTypes.Count > 0)
        {
            // se a skill tiver mais de um tipo, o primeiro define o input
            _specialInput = SkillInput.Create(special.damageTypes[0], this, heroIndex);
            _specialInput.Completed += HandleSpecialInputCompleted;

            _specialSlot = CreateSlot(special, _specialInput.Label, _actionsPosition);
            _slots.Add(_specialSlot);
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
        slot.Initialize(action, key);
        return slot;
    }

    private void Update()
    {
        if (_specialInput == null) return;

        // o input só acumula progresso quando a skill pode ser usada
        if (!IsAlive || !_specialSlot.IsReady || !CombatManager.Instance.InCombat)
        {
            _specialInput.Reset();
            return;
        }

        _specialInput.Update(Time.deltaTime);
    }

    public void Dispose()
    {
        if (_specialInput != null)
        {
            _specialInput.Completed -= HandleSpecialInputCompleted;
            _specialInput.Dispose();
            _specialInput = null;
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
        if (button != _heroIndex) return;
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

        // o TryExecuteAction valida o SelectedCombatant, então aponta pra um alvo do input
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

    public override void TakeDamage(float amount, List<DamageTypes> damageTypes, bool critical = false)
    {
        //DAMAGE TAKEN FEEDBACK
        AudioManager.PlayAudio(SoundEffect.PLAYER_DAMAGE);

        transform.DOPunchScale(new Vector3(0.1f, 0.15f, 0.1f), 0.1f, 10, 0.9f);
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