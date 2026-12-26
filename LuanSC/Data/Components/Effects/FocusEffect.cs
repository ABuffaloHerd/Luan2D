using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// The owner crits more often (Chance added, 0.1 is +10%) and harder (Damage added to the multiplier).
/// </summary>
public class FocusEffect(int duration, float chance, float damage = 0) : DamageModifierEffect(duration), ICritModifier
{
    public override string Name => "Focus";
    public override string Description => Damage == 0
        ? $"{Chance * 100:+0.#;-0.#;0}% crit chance."
        : $"{Chance * 100:+0.#;-0.#;0}% crit chance, {Damage * 100:+0.#;-0.#;0}% crit damage.";
    public override EffectTag Tags => EffectTag.Offensive | EffectTag.Buff;
    public float Chance { get; set; } = chance;
    public float Damage { get; set; } = damage;

    float ICritModifier.CritChance => Chance;
    float ICritModifier.CritDamage => Damage;
}
