using System.Collections.Generic;
using UnityEngine;

public abstract class CombatTag : ScriptableObject
{
    public virtual List<Combatant> ResolveTargets(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        return targets;
    }

    public abstract void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets);
}