using LuanSC.Data.Components;
using LuanSC.Data.Components.Attacks;
using LuanSC.Objects.Weapons;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Combat;

/// <summary>
/// The dice module. HPComponent.TakeDamage rolls every hit that has an attacker here, after the attacker's
/// OnOutgoingDamage effects and before DEF/RES:
///   1. spread: the amount moves up or down by up to Spread percent, any whole percent equally likely
///   2. crit: chance is BaseCritChance x the record's CritChanceModifier, plus the attacker's ICritModifier effects.
///      A crit multiplies the amount by BaseCritDamage plus the effects' CritDamage.
/// Hits without an attacker (poison and other damage over time) never come here, they stay fixed.
/// </summary>
public static class DamageDice
{
    /// <summary>
    /// Percent spread for hits that don't say otherwise. 10 turns a 10 damage hit into 9 to 11.
    /// </summary>
    public const int DefaultSpread = 10;

    /// <summary>
    /// Crit chance from 0 to 1 (0.05 is 5%), before the weapon's modifier and effect bonuses.
    /// </summary>
    public const float BaseCritChance = 0.05f;

    /// <summary>
    /// What a crit multiplies the damage by, before effect bonuses.
    /// </summary>
    public const float BaseCritDamage = 3f;

    /// <summary>
    /// Where the rolls come from. Set a seeded Random to get the same rolls every time.
    /// </summary>
    public static Random Rng { get; set; } = Random.Shared;

    /// <summary>
    /// Rolls spread and crit for damage. Hits without an attacker come back unchanged.
    /// Publishes CombatEvent.CriticalHit on a crit.
    /// </summary>
    public static DamageRecord Roll(DamageRecord damage)
    {
        if (damage.Attacker is null) return damage;

        int amount = Spread(damage.Amount, damage.Spread);

        EffectComponent effects = damage.Attacker.GetComponent<EffectComponent>();
        float chance = CritChance(damage, effects);
        bool critical = Rng.NextDouble() < chance;

        if (critical)
        {
            float multiplier = CritDamage(effects);
            amount = (int)Math.Round(amount * multiplier, MidpointRounding.AwayFromZero);
            GameEvents.Publish(new CombatEvent.CriticalHit(damage.Attacker, damage.Target, multiplier));
        }

        return damage with { Amount = amount, Critical = critical };
    }

    /// <summary>
    /// The chance, from 0 to 1, that this hit crits: BaseCritChance x CritChanceModifier, plus the attacker's effects.
    /// 1 or more always crits, 0 or less never does.
    /// </summary>
    public static float CritChance(DamageRecord damage, EffectComponent attackerEffects)
        => BaseCritChance * damage.CritChanceModifier + (attackerEffects?.BonusCritChance ?? 0);

    /// <summary>
    /// What a crit multiplies by: BaseCritDamage plus the attacker's effects. Never below 1, a crit can't do less than a normal hit.
    /// </summary>
    public static float CritDamage(EffectComponent attackerEffects)
        => Math.Max(1f, BaseCritDamage + (attackerEffects?.BonusCritDamage ?? 0));

    /// <summary>
    /// amount moved up or down by a whole percent from -spread to +spread, rounded. Never below 0.
    /// </summary>
    public static int Spread(int amount, int spread)
    {
        if (spread <= 0 || amount <= 0) return amount;

        int percent = Rng.Next(-spread, spread + 1);
        return Math.Max(0, (int)Math.Round(amount * (100 + percent) / 100.0, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Fills in Spread and CritChanceModifier from the weapon that ability belongs to.
    /// Only if the attacker holds that weapon, so an explosion from an item or effect keeps the defaults.
    /// Abilities call this on the record they build, e.g. new DamageRecord { ... }.WithWeapon(this).
    /// The ability can still change CritChanceModifier after this, e.g. more crit against a Wet target.
    /// </summary>
    public static DamageRecord WithWeapon(this DamageRecord damage, IAbility ability)
    {
        Weapon weapon = damage.Attacker?.GetComponent<WeaponComponent>()?.Weapon;
        if (weapon is null || !weapon.Abilities.Contains(ability)) return damage;

        return damage with
        {
            Spread = weapon.Spread ?? damage.Spread,
            CritChanceModifier = weapon.CritChanceModifier
        };
    }
}
