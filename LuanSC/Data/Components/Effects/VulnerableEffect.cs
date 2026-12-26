using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;
using LuanSC.Data.Combat;

namespace LuanSC.Data.Components.Effects;

/// <summary>
/// The owner takes Percent% more damage, true damage included.
/// </summary>
public class VulnerableEffect(int duration, int percent) : DamageModifierEffect(duration)
{
    public override string Name => "Vulnerable";
    public override string Description => $"Takes {Percent}% more damage.";
    public override EffectTag Tags => EffectTag.Defensive | EffectTag.Debuff;
    public int Percent { get; set; } = percent;

    public override DamageRecord OnIncomingDamage(DamageRecord damage) => Modify(damage, Scale(damage.Amount, Percent));
}
