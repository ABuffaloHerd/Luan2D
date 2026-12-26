using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components.Effects;

public interface IEffect : IComponent
{
    int Duration { get; set; } // duration in turns. -1 = permanant, 0 = expired

    bool IsExpired => Duration == 0;

    // one line for the Status tab of the inspect window, 60 characters or so. What it does, with its current numbers.
    string Description => string.Empty;

    // what kind of effect this is, for EffectComponent.HasTag. Untagged effects can still be found by type with Has<T>.
    EffectTag Tags => EffectTag.None;

    // what the effect is made of, e.g. Fire for a burn. For EffectComponent.HasElement and IEffectAppliedListener.
    // Not what it changes: a Fire Resistance is None, see ElementalModifierEffect.Affects.
    Element Element => Element.None;

    // True: every Apply adds another one, e.g. two Poisons, or one Armour per charm held.
    // False: a copy landing on an owner that already has an active one with the same type and Name refreshes it instead,
    // see Refresh. Wet, Toaster, Volatile and elemental traits don't stack.
    bool Stackable => true;

    // Called on the effect already there when a copy of it lands and Stackable is false. The copy is thrown away,
    // it never gets SetOwner or OnApply. The default keeps the longer duration. Override to merge values too.
    void Refresh(IEffect incoming, ICombatContext context) => KeepLonger(this, incoming);

    /// <summary>
    /// The default refresh: permanent wins, otherwise the longer duration. Never shortens an effect.
    /// </summary>
    static void KeepLonger(IEffect existing, IEffect incoming)
    {
        if (existing.Duration < 0 || incoming.Duration < 0) existing.Duration = -1;
        else existing.Duration = Math.Max(existing.Duration, incoming.Duration);
    }

    // The context in these hooks is the fight the owner is in. Never null: effects are only applied once the arena exists.

    // if implemented, this will be called when the effect is applied to the owner. This allows the effect to hurt the owner, heal the owner, or do anything else it wants when applied.
    void OnApply(ICombatContext context);

    // if implemented, this will be called when the effect is removed from the owner. This allows the effect to hurt the owner really bad once more or heal the owner really good once more.
    void OnRemove(ICombatContext context);

    // if implemented, this will be called at the start of the owner's turn. To regenerate, hurt or whatever.
    void OnTurnStart(ICombatContext context);

    // what if the effect was delayed so you had to think in game? Hopefully this adds """depth""" to the game.
    void OnTurnEnd(ICombatContext context);

    // The modifier hooks below only change the record and have no context. Do side effects (explosions, spawns) in a listener,
    // e.g. IDamageListener.OnDamageTaken, which sees the final amount.

    // if implemented, this will be called when the owner deals damage, before the target's DEF/RES. This allows the effect to boost or weaken it.
    // Runs for every source of damage (attacks, spells) because HPComponent.TakeDamage calls it, so attacks don't need to.
    DamageRecord OnOutgoingDamage(DamageRecord damage) => damage;

    // if implemented, this will be called before damage is applied to the owner, after DEF/RES. This allows the effect to modify or negate the damage.
    // if not implemented, the damage will be applied as normal.
    DamageRecord OnIncomingDamage(DamageRecord damage) => damage;

    // if implemented, this will be called when the owner heals someone (themselves included), before the target's effects.
    // Runs for every source of healing because HPComponent.Heal calls it, so spells don't need to.
    HealingRecord OnOutgoingHealing(HealingRecord healing) => healing;

    // if implemented, this will be called before healing is applied to the owner, after the healer's effects.
    // This allows the effect to boost, reduce or block the healing, e.g. anti-heal.
    HealingRecord OnIncomingHealing(HealingRecord healthy) => healthy;
}
