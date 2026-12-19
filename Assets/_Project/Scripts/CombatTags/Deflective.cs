using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Deflective")]
public class Deflective : CombatTag
{
    [SerializeField] private int _parryWindow;
    [SerializeField] private int _perfectParryWindow;
    [SerializeField] private float _hastenedEffect = 2f;
    [SerializeField] private int _hastenedDuration = 20;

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
                Debug.Log("TRY PARRY: " + enemyCombatant.TicksLeft);
                if (enemyCombatant.State == EnemyCycleState.Action)
                {
                    if (enemyCombatant.TicksLeft <= _perfectParryWindow)
                    {
                        enemyCombatant.Parry();
                    }

                    if (enemyCombatant.TicksLeft <= _perfectParryWindow)
                    {
                        source.AddEffect(EffectType.Hastened, _hastenedDuration, _hastenedEffect);
                    }
                }
            }
        }
    }
}