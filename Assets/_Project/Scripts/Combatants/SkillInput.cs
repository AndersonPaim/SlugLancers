using System;
using System.Collections.Generic;

public abstract class SkillInput : IDisposable
{
    public event Action<IReadOnlyList<Combatant>> Completed;

    protected HeroCombatant Hero { get; private set; }
    protected int HeroIndex { get; private set; }

    public abstract string Label { get; }

    public static SkillInput Create(DamageTypes type, HeroCombatant hero, int heroIndex)
    {
        SkillInput input = type switch
        {
            DamageTypes.Slashing => new SlashingSkillInput(),
            DamageTypes.Piercing => new PiercingSkillInput(),
        };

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