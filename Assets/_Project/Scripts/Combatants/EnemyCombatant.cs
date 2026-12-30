using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum EnemyCycleState { Idle, Windup, Action }

public class EnemyCombatant : Combatant
{
    [SerializeField] private TextMeshProUGUI _statusText;
    [SerializeField] private TextMeshProUGUI _nameText;
    [SerializeField] private Image _backgroundImage;
    [SerializeField] private Animator _animator;
    [SerializeField] private ParticleSystem _attackVfx;
    [SerializeField] private Transform _attackPos;
    
    private int _tickOffset;

    public EnemyProperties EnemyProperties { get; private set; }
    public EnemyCycleState State { get; private set; }
    public int TicksLeft => _ticksLeft;
    public int TickOffset => _tickOffset;
    public RectTransform HitArea => _backgroundImage.rectTransform;
    public ActionCyclesProperties CurrentCycle => _cycles.Count > 0 ? _cycles[_cycleIndex] : null;

    private readonly List<ActionCyclesProperties> _cycles = new();
    private int _cycleIndex;
    private int _ticksLeft;
    private float _previousHp;
    private Tween _hpFlashTween;

    private Animator animator;
    public void Initialize(EnemyProperties enemy, int index, int tickOffset)
    {
        base.Initialize(enemy, index);
        EnemyProperties = enemy;
        _tickOffset = tickOffset;
        _nameText.text = enemy.displayName;

        animator = GetComponent<Animator>();

        _cycles.Clear();
        AddCycle(enemy.cycle1Id);
        AddCycle(enemy.cycle2Id);
        AddCycle(enemy.cycle3Id);

        _cycleIndex = 0;

        SetState(EnemyCycleState.Idle, _cycles[0].idleTicks + _tickOffset);
        
        UpdateUI();
    }
    
    public override void Parry()
    {
        Debug.Log("PARRY");
        _cycleIndex = (_cycleIndex + 1) % _cycles.Count;
        SetState(EnemyCycleState.Idle, _cycles[_cycleIndex].idleTicks + _tickOffset);
        CombatManager.Instance.SpawnFloatingText(this, "PARRIED", Color.purple);
    }

    private void AddCycle(ActionCyclesProperties cycle)
    {
        if (cycle != null) _cycles.Add(cycle);
    }

    protected override void HandleTick()
    {
        _statusText.text = State.ToString() + " : " + _ticksLeft.ToString();

        if (!IsAlive || _cycles.Count == 0) return;

        _ticksLeft--;

        if (_ticksLeft <= 0)
        {
            Advance();
        }
    }

    private void Advance()
    {
        ActionCyclesProperties cycle = _cycles[_cycleIndex];

        switch (State)
        {
            case EnemyCycleState.Idle:
                SetState(EnemyCycleState.Windup, cycle.windupTicks);
                break;

            case EnemyCycleState.Windup:
                SetState(EnemyCycleState.Action, GetActionTicks(cycle));
                break;

            case EnemyCycleState.Action:
                PerformAction(cycle);
                _cycleIndex = (_cycleIndex + 1) % _cycles.Count; //restart cycle
                SetState(EnemyCycleState.Idle, _cycles[_cycleIndex].idleTicks + _tickOffset);
                break;
        }
    }

    private void SetState(EnemyCycleState state, int ticks)
    {
        //Switch to appropriate animation State in cases below
        if (state == EnemyCycleState.Action)
        {
            //Enter action VFX here
            AudioManager.PlayAudio(SoundEffect.INQ_ATTACK);
            //animator.CrossFade("idle_idle", 0.2f);
            _backgroundImage.color = Color.red;
        }
        else if (state == EnemyCycleState.Idle)
        {
            animator.Play("idle_idle");
            _backgroundImage.color = Color.green;
        }
        else if (state == EnemyCycleState.Windup)
        {
            AudioManager.PlayAudio(SoundEffect.INQ_WINDUP);
            animator.Play("to_windup");
            _backgroundImage.color = Color.yellow;
        }

        State = state;
        _ticksLeft = ticks;
    }

    private static int GetActionTicks(ActionCyclesProperties cycle)
    {
        return cycle.actionId != null ? cycle.actionId.actionTicks : 0;
    }

    private void PerformAction(ActionCyclesProperties cycle)
    {
        if (cycle.actionId == null) return;

        List<Combatant> targets = new();
        
        targets.Add(GetTarget());

        foreach (CombatTag tag in cycle.actionId.combatTags)
        {
            targets = tag.ResolveTargets(cycle.actionId, this, targets);
        }

        if (CombatManager.Instance.TryExecuteAction(cycle.actionId, this, targets))
        {
            transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
            Instantiate(_attackVfx, _attackPos);
            TryChangeOffset();
        }
    }

    public Combatant GetTarget()
    {
        IReadOnlyList<int> priority = CombatManager.Instance.EnemiesAtkPriority;
        List<Combatant> candidates = new();
        int totalWeight = 0;

        foreach (Combatant hero in CombatManager.Instance.Heroes)
        {
            if (candidates.Count >= priority.Count) break;
            if (!hero.IsAlive) continue;

            totalWeight += priority[candidates.Count];
            candidates.Add(hero);
        }

        if (candidates.Count == 0) return null;

        if (totalWeight <= 0) return candidates[Random.Range(0, candidates.Count)];

        int roll = Random.Range(0, totalWeight);

        for (int i = 0; i < candidates.Count; i++)
        {
            if (roll < priority[i]) return candidates[i];
            roll -= priority[i];
        }

        return candidates[^1];
    }

    private void TryChangeOffset()
    {
        float chance = _tickOffset == 0 ? 10f : _tickOffset / 2f * 10f; //change offset in % | offset 0 = 10% chance
        if (Random.value * 100f >= chance) return;

        if (CombatManager.Instance.TryGetFreeOffset(out int newOffset))
            _tickOffset = newOffset;
    }

    public override void TakeDamage(float amount, List<DamageTypes> damageTypes,  bool critical = false, bool ignoreDefense = false)
    {
        //feedbacks de damage aqui
        //QUANDO TIVEREM MAIS INIMIGOS, VAMOS PRECISAR ACESSAR O TIPO DO INIMIGO E O SEU SFX DE DANO ESPECIFICO
        AudioManager.PlayAudio(SoundEffect.INQ_DAMAGED);
        //PRECISA PROCESSAR QUAL TIPO DE DANO É E APLICAR O SFX CORRETO (SLASH, PIERCE)
        AudioManager.PlayAudio(SoundEffect.ATTACK_SLASH);
        base.TakeDamage(amount, damageTypes, critical);
        UpdateUI();
    }

    public override void Die()
    {
        base.Die();
        _nameText.color = Color.gray5;
        
        AudioManager.PlayAudio(SoundEffect.INQ_DEATH);
        
        foreach (SpriteRenderer sr in GetComponentsInChildren<SpriteRenderer>(true))
        {
            Color c = sr.color;
            sr.DOColor(Color.gray2, 0.1f);
        }
        
        _statusText.gameObject.SetActive(false);
        _backgroundImage.enabled = false;
        _animator.speed = 0f;
    }

    public override void Heal(float amount)
    {
        base.Heal(amount);
        UpdateUI();
    }
}