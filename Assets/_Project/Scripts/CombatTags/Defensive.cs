using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "ScriptableObjects/CombatTags/Defensive")]
public class Defensive : CombatTag
{
    [SerializeField] private int _blockWindow = 3;
    [SerializeField] private int _perfectBlockWindow = 1;
    [SerializeField, Range(0f, 1f)] private float _blockDamageReduction = 0.5f;
    [SerializeField, Range(0f, 1f)] private float _perfectBlockDamageReduction = 1f;

    public override void OnExecute(ActionProperties action, Combatant source, List<Combatant> targets)
    {
        int duration = Mathf.Max(_blockWindow, _perfectBlockWindow);

        foreach (Combatant target in targets)
        {
            if (target == null || !target.IsAlive || target == source) continue;

            target.AddEffect(EffectType.Shielded, duration, _blockDamageReduction, _perfectBlockWindow, _perfectBlockDamageReduction);
        }
    }
}