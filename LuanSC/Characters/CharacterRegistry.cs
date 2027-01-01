using LuanSC.Data;
using LuanSC.Data.Components;
using LuanSC.Data.Definitions;
using LuanSC.Data.Spells;
using LuanSC.Objects.Weapons;

namespace LuanSC.Characters;

/// <summary>
/// Premade character factories. Tag each with [Register] so they can be recruited by ID.
/// Their Loadout here is what they bring along when they're recruited, it doesn't come out of the stash.
/// TODO: Data driven via YAML or JSON
/// </summary>
public static class CharacterRegistry
{
    [Register]
    public static Character Hirina() => new()
    {
        Name = "Hirina",
        Class = UnitClass.GUARD,
        Glyph = 'H',
        Colour = Color.Red,
        BaseHp = 250,
        Def = 20,
        Res = 10,
        Speed = 100,
        Learned = [nameof(SpellRegistry.Unsheath), nameof(SpellRegistry.Fireball)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.Katana) },
        Stats = new CharacterStats()
        {
            Aura = 80,
            BallKnowledge = 80,
            Cortisol = 20,
            Courage = 90,
            Crashout = 89,
            Rizz = 5,
            Stupidity = 10
        }
    };

    [Register]
    public static Character Minako() => new()
    {
        Name = "Minako",
        Class = UnitClass.RANGER,
        Glyph = 'M',
        Colour = Color.Gray,
        BaseHp = 150,
        BaseMp = 50,
        BaseSp = 75,
        Speed = 90,
        Learned = [nameof(SpellRegistry.Railgun), nameof(SpellRegistry.Teleport)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.Crossbow) },
        Stats = new CharacterStats()
        {
            Aura = 67,
            BallKnowledge = 70,
            Cortisol = 15,
            Courage = 65,
            Crashout = 21,
            Rizz = 44,
            Stupidity = 19
        }
    };

    [Register]
    public static Character Luna() => new()
    {
        Name = "Luna",
        Class = UnitClass.ENGINEER,
        Glyph = 'L',
        Colour = Color.Purple,
        BaseHp = 150,
        BaseMp = 50,
        Speed = 75,
        Resources = [new(ResourceType.METAL)], // 100 of 200, +25 a turn
        Learned = [nameof(SpellRegistry.SentryGun), nameof(SpellRegistry.Dispenser), nameof(SpellRegistry.TitanAplu)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.Stick) },
        Stats = new CharacterStats()
        {
            Aura = 39,
            BallKnowledge = 92,
            Cortisol = 100,
            Courage = 55,
            Crashout = 22,
            Rizz = 21,
            Stupidity = 201
        }
    };

    [Register]
    public static Character YinLing() => new()
    {
        Name = "Yin Ling",
        Class = UnitClass.CLERIC,
        Glyph = 'Y',
        Colour = Color.Cyan,
        BaseHp = 200,
        BaseMp = 300,
        BaseSp = 100,
        Speed = 70,
        ActionLimits = { [ActionType.SPELL] = 2 },
        Learned = [nameof(SpellRegistry.Heal)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.ManaLens) },
        Stats = new CharacterStats()
        {
            Aura = 65,
            BallKnowledge = 46,
            Cortisol = 11,
            Courage = 80,
            Crashout = 10,
            Rizz = 32,
            Stupidity = 10
        }
    };

    [Register]
    public static Character Mariah() => new()
    {
        Name = "Mariah",
        Class = UnitClass.GUARD,
        Glyph = 'M',
        Colour = Color.LightBlue,
        BaseHp = 200,
        BaseMp = 200,
        Def = 15,
        Res = 25,
        Speed = 80,
        Learned = [nameof(SpellRegistry.SummonFamiliar), nameof(SpellRegistry.MagicCircle), nameof(SpellRegistry.Fireball)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.Stick) },
        Stats = new CharacterStats()
        {
            Aura = 82,
            BallKnowledge = 46,
            Cortisol = 65,
            Courage = 80,
            Crashout = 82,
            Rizz = 22,
            Stupidity = 16
        }
    };

    [Register]
    public static Character Lianna() => new()
    {
        Name = "Lianna",
        Class = UnitClass.SUMMONER,
        Glyph = 'L',
        Colour = Color.PeachPuff,
        BaseHp = 150,
        BaseMp = 50,
        BaseSp = 100,
        Speed = 90,
        Learned = [nameof(SpellRegistry.SummonFamiliar)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.ManaLens) },
        Stats = new CharacterStats()
        {
            Aura = 32,
            BallKnowledge = 12,
            Cortisol = 11,
            Courage = 28,
            Crashout = 10,
            Rizz = 59,
            Stupidity = 55
        }
    };

    [Register]
    public static Character Saki() => new()
    {
        Name = "Saki",
        Class = UnitClass.MAGE,
        Glyph = 'S',
        Colour = Color.AnsiYellowBright,
        BaseHp = 150,
        BaseMp = 250,
        BaseSp = 100,
        Speed = 90,
        Learned = [nameof(SpellRegistry.Fireball), nameof(SpellRegistry.MagicCircle)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.WaterStaff) },
        Stats = new CharacterStats()
        {
            Aura = 45,
            BallKnowledge = 95,
            Cortisol = 25,
            Courage = 33,
            Crashout = 12,
            Rizz = 11,
            Stupidity = 16
        }
    };

    [Register]
    public static Character Elaine() => new()
    {
        Name = "Elaine",
        Class = UnitClass.MAGE,
        Glyph = 'E',
        Colour = Color.LightPink,
        BaseHp = 150,
        BaseMp = 250,
        BaseSp = 100,
        Speed = 90,
        Learned = [nameof(SpellRegistry.Fireball), nameof(SpellRegistry.Teleport)],
        Loadout = new() { Weapon = nameof(WeaponRegistry.AstralArray) },
        Stats = new CharacterStats()
        {
            Aura = 93,
            BallKnowledge = 82,
            Cortisol = 34,
            Courage = 101,
            Crashout = 36,
            Rizz = 88,
            Stupidity = 7
        }
    };
}
