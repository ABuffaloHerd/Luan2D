using LuanSC.Data.Components.Effects;
using LuanSC.Data.Definitions;
using LuanSC.Data;

namespace LuanSC.Objects.Equipment;

/// <summary>
/// Gear factories. Tag each with [Register] so characters and levels can equip them by ID.
/// </summary>
public static class GearRegistry
{
    [Register]
    public static Gear BombSuit(int def = 100)
    {
        return new Gear("Bomb Suit", $"Ridiculously impractical. +{def} DEF.", GearSlot.ARMOUR)
        {
            Manufacturer = "Boom! Supplies.Inc H&S Compliance Team",
            Effects = [() => new ArmourEffect(-1, def)],
            UsableBy = UnitClass.ENGINEER | UnitClass.TANK,
            Glyph = (char)0x02
        };
    }
    [Register]
    public static Gear KevlarVest(int def = 10)
    {
        return new Gear("Kevlar Vest", $"+{def} DEF.", GearSlot.ARMOUR)
        {
            Manufacturer = "Safety Gear Ltd, a subsidiary of Boom! Supplies.Inc",
            Effects = [() => new ArmourEffect(-1, def)],
            UsableBy = UnitClass.ALL & ~(UnitClass.CLERIC | UnitClass.MAGE), // NOT these
            Glyph = (char)0x1F
        };
    }

    [Register]
    public static Gear WardedCloak(int res = 15)
    {
        return new Gear("Warded Cloak", $"+{res} RES.", GearSlot.ARMOUR)
        {
            Manufacturer = "Mystic Textiles Co.",
            Effects = [() => new MagicArmourEffect(-1, res)]
        };
    }

    [Register]
    public static Gear LuckyRing(float chance = 0.1f)
    {
        return new Gear("Lucky Ring", $"+{chance * 100:0.##}% crit chance.", GearSlot.ACCESSORY)
        {
            Effects = [() => new FocusEffect(-1, chance)]
        };
    }
}
