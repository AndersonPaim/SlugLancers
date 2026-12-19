using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Breaching")]
public class Breaching : CombatTag
{
    [SerializeField] private int _breachWindow = 1;
    [SerializeField] private int _perfectBreachWindow = 1;

    public override List<Combatant> ResolveTargets(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        return targets;
    }

    public override void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        
    }

    public bool IsBreaching(Combatant target)
    {
        return IsWithinWindow(target, Mathf.Max(_breachWindow, _perfectBreachWindow));
    }

    public bool IsPerfectBreach(Combatant target)
    {
        return IsWithinWindow(target, _perfectBreachWindow);
    }

    private static bool IsWithinWindow(Combatant target, int window)
    {
        if (target is not EnemyCombatant enemy) return false;
        if (enemy.State != EnemyCycleState.Windup) return false;

        return enemy.TicksLeft <= window;
    }
}