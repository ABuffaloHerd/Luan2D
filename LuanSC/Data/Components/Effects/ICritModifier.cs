using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// An effect that changes the owner's critical hits while it's active, e.g. Focus.
/// EffectComponent sums these into BonusCritChance and BonusCritDamage, and DamageDice adds them on top of the
/// global base and the weapon's modifier. Only implement what you change, the rest default to 0. Negative values work for debuffs.
/// </summary>
public interface ICritModifier
{
    /// <summary>
    /// Added to the crit chance, from 0 to 1, e.g. 0.1 turns 0.05 (5%) into 0.15 (15%).
    /// </summary>
    float CritChance => 0;

    /// <summary>
    /// Added to the crit multiplier, e.g. 0.5 (+50% crit damage) turns x3 (300%) into x3.5 (350%).
    /// </summary>
    float CritDamage => 0;
}
