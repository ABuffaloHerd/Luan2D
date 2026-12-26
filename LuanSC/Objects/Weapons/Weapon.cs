using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Components.Attacks;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Objects.Weapons
{
    /// <summary>
    /// Glorified IAbility container
    /// Damage attribute is used at the weapon factory and is passed into attacks so the attacks decide how to use that number.
    /// </summary>
    public class Weapon
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string Manufacturer { get; set; } = "Found lying by the side of the road";
        public int Damage { get; set; }

        /// <summary>
        /// The classes that can use it, e.g. UnitClass.RANGER | UnitClass.ENGINEER. NONE is everyone. See UnitClassRules.
        /// </summary>
        public UnitClass UsableBy { get; set; } = UnitClass.NONE;

        /// <summary>
        /// Multiplies the global crit chance (DamageDice.BaseCritChance) for this weapon's abilities. 1 is no change.
        /// </summary>
        public float CritChanceModifier { get; set; } = 1f;

        /// <summary>
        /// Percent the damage of this weapon's abilities can move up or down. Null uses DamageDice.DefaultSpread.
        /// </summary>
        public int? Spread { get; set; }

        public Pattern Range { get; private set; } = new Pattern(); // Default: single target

        public List<IAbility> Abilities{ get; } = new();

        /// <summary>
        /// Paid once per attack, e.g. one ammo. Nothing fires if any of them can't be paid.
        /// </summary>
        public List<ResourceCost> Costs { get; } = new();
        public Weapon(string name, int damage)
        {
            Name = name;
            Damage = damage;

            // default 1 range pattern
            Range.Mark(0, -1);
        }

        public Weapon (string name, int damage, Pattern range) : this(name, damage)
        {
            Range = range;
        }

        public T GetAbility<T>() where T : IAbility => Abilities.OfType<T>().FirstOrDefault();
    }
}
