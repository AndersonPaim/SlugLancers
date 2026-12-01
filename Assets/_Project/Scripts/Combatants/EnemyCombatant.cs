using System.Collections.Generic;
using DG.Tweening;
using TMPro;
using UnityEngine;

public enum EnemyCycleState { Idle, Windup, Action }

public class EnemyCombatant : Combatant
{
    [SerializeField] private TextMeshProUGUI _statusText;
    [SerializeField] private TextMeshProUGUI _hpText;

    private int _tickOffset;

    public EnemyProperties EnemyProperties { get; private set; }
    public EnemyCycleState State { get; private set; }
    public int TicksLeft => _ticksLeft;
    public int TickOffset => _tickOffset;
    public ActionCyclesProperties CurrentCycle => _cycles.Count > 0 ? _cycles[_cycleIndex] : null;

    private readonly List<ActionCyclesProperties> _cycles = new();
    private int _cycleIndex;
    private int _ticksLeft;

    public void Initialize(EnemyProperties enemy, int index, int tickOffset)
    {
        base.Initialize(enemy, index);
        EnemyProperties = enemy;
        _tickOffset = tickOffset;

        _cycles.Clear();
        AddCycle(enemy.cycle1Id);
        AddCycle(enemy.cycle2Id);
        AddCycle(enemy.cycle3Id);

        _cycleIndex = 0;

        SetState(EnemyCycleState.Idle, _cycles[0].idleTicks + _tickOffset);

        UpdateUI();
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
                PerformAction(cycle);
                break;

            case EnemyCycleState.Action:
                _cycleIndex = (_cycleIndex + 1) % _cycles.Count; //restart cycle
                SetState(EnemyCycleState.Idle, _cycles[_cycleIndex].idleTicks + _tickOffset);
                break;
        }
    }

    private void SetState(EnemyCycleState state, int ticks)
    {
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

        List<Combatant> targets = new(); //TODO PRIORITY SYSTEM TO PICK TARGETS
        targets.Add(CombatManager.Instance.Heroes[UnityEngine.Random.Range(0, CombatManager.Instance.Heroes.Count)]);

        if (CombatManager.Instance.TryExecuteAction(cycle.actionId, this, targets))
        {
            transform.DOPunchScale(Vector3.one * 0.2f, 0.2f);
            Debug.Log("ENEMY ACTION");
            TryChangeOffset();
        }
    }

    private void TryChangeOffset()
    {
        float chance = _tickOffset == 0 ? 10f : _tickOffset / 2f * 10f; //change offset in % | offset 0 = 10% chance
        if (Random.value * 100f >= chance) return;

        if (CombatManager.Instance.TryGetFreeOffset(out int newOffset))
            _tickOffset = newOffset;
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
        _hpText.text = CurrentHp.ToString();
    }
}