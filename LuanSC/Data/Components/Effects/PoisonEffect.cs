using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components.Effects;

public class PoisonEffect : IEffect
{
    public string Name => "Poison";
    public string Description => $"Takes {Damage} magic damage at the start of each turn.";
    public EffectTag Tags => EffectTag.DoT | EffectTag.Debuff;
    public int Duration { get; set; }
    public int Damage { get; set; }

    public GameObject Owner { get; private set; }

    public void SetOwner(GameObject owner)
    {
        Owner = owner;
    }
    public PoisonEffect(int duration, int damage)
    {
        Duration = duration;
        Damage = damage;
    }

    public void OnApply(ICombatContext context)
    {
        // do nothing
    }

    public void OnIncomingDamage()
    {
        // do nothing
    }

    public void OnRemove(ICombatContext context)
    {
        // do nothing
    }

    public void OnTurnEnd(ICombatContext context)
    {
        // do nothing
    }

    public void OnTurnStart(ICombatContext context)
    {
        // produce a new damage record for the poison damage and apply it to the owner
        DamageRecord damage = new()
        {
            Attacker = null, // no attacker for poison damage
            Target = Owner,
            Amount = Damage,
            Type = DamageType.MAGIC,
            Source = Name
        };

        int taken = Owner.GetComponent<HPComponent>().TakeDamage(damage, context);
        GameEvents.Publish(new CombatEvent.DamageDealt(null, Owner, taken, damage.Type, damage.Element)); // what got through RES and barriers, not the raw poison
        GameEvents.Publish(new CombatEvent.GenericMessage($"{Duration} turns remaining."));
    }
}
