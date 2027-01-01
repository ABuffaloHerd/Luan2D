using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data;

/// <summary>
/// What a unit does in a fight. On a unit it's the class they are, on weapons and spells it's who can use them (UsableBy).
/// Flags, so either side can have several. NONE means no restriction on both. See UnitClassRules.
/// </summary>
[Flags]
public enum UnitClass
{
    NONE = 0,
    GUARD = 1 << 0,
    RANGER = 1 << 1,
    MAGE = 1 << 2,
    CLERIC = 1 << 3,
    ENGINEER = 1 << 4,
    SUMMONER = 1 << 5,
    TANK = 1 << 6,
    VANGUARD = 1 << 7,

    // every class, add new ones here too. For "everyone except": ALL & ~(CLERIC | MAGE)
    ALL = GUARD | RANGER | MAGE | CLERIC | ENGINEER | SUMMONER | TANK | VANGUARD,
}

/// <summary>
/// The one check for class restrictions, so weapons and spells follow the same rules.
/// </summary>
public static class UnitClassRules
{
    /// <summary>
    /// Whether a unit of this class can use something meant for usableBy. One class in common is enough.
    /// A unit without a class can use everything, and everyone can use something without a restriction.
    /// </summary>
    public static bool CanUse(this UnitClass unit, UnitClass usableBy)
        => unit == UnitClass.NONE || usableBy == UnitClass.NONE || (unit & usableBy) != 0;

    /// <summary>
    /// A UsableBy for the screen: "RANGER/ENGINEER", or "Any" without a restriction.
    /// </summary>
    public static string UsableByText(this UnitClass usableBy)
        => usableBy == UnitClass.NONE ? "Any" : usableBy.ToString().Replace(", ", "/");
}
