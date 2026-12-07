using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Poisonous")]
public class Poisonous : CombatTag
{
    public override List<Combatant> ResolveTargets(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        return targets;
    }

    public override void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        //
    }
}