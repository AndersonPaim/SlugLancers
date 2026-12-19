using System;
using System.Collections.Generic;

public abstract class SkillInput : IDisposable
{
    public event Action<IReadOnlyList<Combatant>> Completed;

    protected HeroCombatant Hero { get; private set; }
    protected int HeroIndex { get; private set; }

    public abstract string Label { get; }

    public static SkillInput Create(ActionProperties action, HeroCombatant hero, int heroIndex)
    {
        SkillInput input = CreateForTags(action, hero, heroIndex);
        if (input != null) return input;

        if (action.damageTypes.Count == 0) return null;

        input = action.damageTypes[0] switch
        {
            DamageTypes.Slashing => new SlashingSkillInput(),
            DamageTypes.Piercing => new PiercingSkillInput(),
            _ => null
        };

        return input != null ? Setup(input, hero, heroIndex) : null;
    }

    public static SkillInput CreateForTags(ActionProperties action, HeroCombatant hero, int heroIndex)
    {
        foreach (CombatTag tag in action.combatTags)
        {
            if (tag is Defensive) return Setup(new ShieldSkillInput(), hero, heroIndex);
        }

        return null;
    }

    private static SkillInput Setup(SkillInput input, HeroCombatant hero, int heroIndex)
    {
        input.Hero = hero;
        input.HeroIndex = heroIndex;
        input.OnCreated();
        return input;
    }

    protected virtual void OnCreated() { }

    public virtual void Update(float deltaTime) { }

    public virtual void Reset() { }

    public virtual void Dispose() { }

    protected void Complete(IReadOnlyList<Combatant> targets = null)
    {
        Reset();
        Completed?.Invoke(targets);
    }
}