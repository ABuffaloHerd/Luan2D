using LuanSC.Objects;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Combat
{
    public sealed record DamageRecord
    {
        public required GameObject Attacker { get; init; }
        public required GameObject Target { get; init; }
        public int Amount { get; init; }
        public DamageType Type { get; init; }

        /// <summary>
        /// Fire, Electric and so on, on top of Type. None for plain hits.
        /// </summary>
        public Element Element { get; init; }

        /// <summary>
        /// What did the damage, e.g. "Fireball" or "Poison". Null if nobody said.
        /// </summary>
        public string Source { get; init; }

        /// <summary>
        /// Percent the dice can move the amount up or down. 0 for a fixed hit. See DamageDice.
        /// </summary>
        public int Spread { get; init; } = DamageDice.DefaultSpread;

        /// <summary>
        /// Multiplies DamageDice.BaseCritChance, e.g. 2 doubles the chance and 0 means it can't crit
        /// (effects with ICritModifier still add on top). Set from the weapon by DamageDice.WithWeapon.
        /// </summary>
        public float CritChanceModifier { get; init; } = 1f;

        /// <summary>
        /// Set by the dice when this hit crit. Listeners and HPComponent.LastHit can see it.
        /// </summary>
        public bool Critical { get; init; }
    }
}
