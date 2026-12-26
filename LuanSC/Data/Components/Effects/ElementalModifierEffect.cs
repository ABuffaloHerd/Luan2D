using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;
using LuanSC.Data.Components.AI;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// The owner takes Percent% more (weakness) or less (resistance, negative Percent) damage from hits with Affects.
/// Runs with the other incoming effects, so after DEF/RES and the owner's own HPComponent.ElementModifiers.
/// True damage only takes weaknesses, see ElementRules.Applies. Duration -1 for a permanent trait.
/// IEffect.Element stays None: this effect is about an element, it isn't made of one. A Water Resistance must not count as water.
/// </summary>
public class ElementalModifierEffect(int duration, Element element, int percent) : DamageModifierEffect(duration)
{
    public override string Name => Percent >= 0 ? $"{element} Weakness" : $"{element} Resistance";
    public override string Description => $"Takes {Math.Abs(Percent)}% {(Percent >= 0 ? "more" : "less")} {Affects.ToString().ToLower().Replace(", ", "/")} damage.";
    public override EffectTag Tags => EffectTag.Defensive | (Percent >= 0 ? EffectTag.Debuff : EffectTag.Buff);
    public Element Affects { get; } = element;
    public int Percent { get; set; } = percent;

    // the same trait twice doesn't add up. Same Name means same element and same sign, so keep the stronger one
    public override bool Stackable => false;

    public override void Refresh(IEffect incoming, ICombatContext context)
    {
        base.Refresh(incoming, context);
        if (incoming is ElementalModifierEffect other)
            Percent = Percent >= 0 ? Math.Max(Percent, other.Percent) : Math.Min(Percent, other.Percent);
    }

    public override DamageRecord OnIncomingDamage(DamageRecord damage)
    {
        if (!ElementRules.Applies(damage, Affects, Percent)) return damage;
        return Modify(damage, Scale(damage.Amount, Percent));
    }
}
