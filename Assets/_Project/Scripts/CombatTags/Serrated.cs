using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Serrated")]
public class Serrated : CombatTag
{
    [SerializeField] private int _bleedingDuration;
    [SerializeField] private int _bleedingStrength;

    public override List<Combatant> ResolveTargets(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        return targets;
    }

    public override void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        foreach (Combatant target in targets)
        {
            EnemyCombatant enemyCombatant = target.GetComponent<EnemyCombatant>();

            if (enemyCombatant != null)
            {
                enemyCombatant.AddEffect(EffectType.Bleeding, _bleedingDuration, _bleedingStrength);
            }
        }
    }
}