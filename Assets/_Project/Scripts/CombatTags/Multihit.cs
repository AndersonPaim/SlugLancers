using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Multihit")]
public class Multihit : CombatTag
{
    public override List<Combatant> ResolveTargets(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        IReadOnlyList<Combatant> side = source is HeroCombatant ? CombatManager.Instance.Enemies : CombatManager.Instance.Heroes;

        foreach (Combatant combatant in side)
        {
            if (!targets.Contains(combatant)) targets.Add(combatant);
        }

        return targets;
    }

    public override void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        //
    }
}