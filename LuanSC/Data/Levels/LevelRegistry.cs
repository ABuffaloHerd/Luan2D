using LuanSC.Data.Components;
using LuanSC.Data.Definitions;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Levels;

/// <summary>
/// Level factories. Each returns plain settings, CombatScene builds the units from them.
/// Use the [Battle] attribute to make them show up in the battle selection scene.
/// </summary>
public static class LevelRegistry
{
    [Battle("Enigmatic Exercise: Minako", BattleCategory.PARADOX, Order = 4)]
    public static CombatSettings MinakoP() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Minako",
                UnitType = UnitType.HUMAN,
                Glyph = 'M',
                Colour = Color.Gray,
                Position = new(1, 1),
                Hp = 150,
                Speed = 90,
                Weapon = "Crossbow",
                Resources =
                [
                    new(ResourceType.MP) { Max = 50 },
                    new(ResourceType.SP) { Max = 75 },
                    new(ResourceType.AMMO) { Max = 1 }, // 1 bolt
                ],
                Spells = ["Reload", "Railgun", "Teleport"],
            },
            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Target Dummy",
                UnitType = UnitType.MECHANICAL, // a construct, not alive
                Glyph = 'T',
                Colour = Color.White,
                Position = new(5, 5),
                Hp = 100,
                Speed = 50,
            }
        ],
        Music = "min32_vorbis",
        Width = 45,
        Height = 45,
        Description = "Minako excels at single target damage but struggles when it gets close and personal. Practice using her tools to get out of these situations."
        // TODO: teleport spell, barrier spell
    };

    [Battle("Spawner Test", BattleCategory.TEST, Order = 3)]
    public static CombatSettings SpawnerTest() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Hirina",
                UnitType = UnitType.HUMAN,
                Glyph = 'H',
                Colour = Color.Red,
                Position = new(5, 5),
                Hp = 250,
                Speed = 100,
                Weapon = "Katana",
            },
            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Spawner",
                UnitType = UnitType.MAGICAL,
                Glyph = (char)0x08,
                Colour = Color.Purple,
                Position = new(15, 15),
                Hp = 100,
                Speed = 50,
                Ai = new("Spawner") { Spawns = ["Skeleton", "Zombie"], Interval = 1, Count = 4 },
                ActionLimits = { [ActionType.SPELL] = 4 }, 
            },
        ],

        Width = 45,
        Height = 45,
        Description = "A monster spawner is a type of spawner found in a variety of structures. It constantly summons instances of mobs.",
    };

    [Battle("Penguin Test", BattleCategory.TEST, Order = 4)]
    public static CombatSettings PenguinTest()
    {
        static UnitDefinition Penguin(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Penguin",
            UnitType = UnitType.BEAST,
            Glyph = 'p',
            Colour = Color.LightBlue,
            Position = new(x, y),
            Hp = 10,
            Speed = 60,
            Ai = new("Zombie"),
            Effects = [new("Volatile1", Duration: -1)],
        };

        static UnitDefinition Penguin2(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Penguin",
            UnitType = UnitType.BEAST,
            Glyph = 'p',
            Colour = Color.LightBlue,
            Position = new(x, y),
            Hp = 10,
            Speed = 60,
            Ai = new("Zombie"),
            Effects = [new("Volatile2", Duration: -1)],
        };

        static UnitDefinition Penguin3(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Penguin",
            UnitType = UnitType.BEAST,
            Glyph = 'p',
            Colour = Color.LightBlue,
            Position = new(x, y),
            Hp = 10,
            Speed = 60,
            Ai = new("Zombie"),
            Effects = [new("Volatile3", Duration: -1)],
        };

        return new()
        {
            Units =
            [
                new UnitDefinition
                {
                    Kind = UnitKind.PLAYER,
                    Name = "Hirina",
                    UnitType = UnitType.HUMAN,
                    Glyph = 'H',
                    Colour = Color.Red,
                    Position = new(5, 5),
                    Hp = 25,
                    Speed = 100,
                    Weapon = "Katana",
                },

                // close enough to chain
                Penguin(10, 10),
                Penguin2(12, 10),
                Penguin3(14, 10),

                // on its own, blows up with nothing around it
                Penguin(25, 25),
            ],

            Width = 45,
            Height = 45,
            Description = "These seemingly pleasant birds have adapted perfectly to the hostile environment. But explorers beware! Few are prepared for the consequences when penguins TURN!",
        };
    }

    [Battle("Explosion Test", BattleCategory.TEST, Order = 5)]
    public static CombatSettings ExplosionTest()
    {
        static UnitDefinition Dummy(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Target Dummy",
            UnitType = UnitType.MECHANICAL,
            Glyph = 'T',
            Colour = Color.White,
            Position = new(x, y),
            Hp = 100,
            Speed = 50,
        };

        static UnitDefinition Penguin(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Penguin",
            UnitType = UnitType.BEAST,
            Glyph = 'p',
            Colour = Color.LightBlue,
            Position = new(x, y),
            Hp = 10,
            Speed = 60,
            Effects = [new("Volatile1", Duration: -1)], // no AI, so they stay in a group
        };

        return new()
        {
            Units =
            [
                new UnitDefinition
                {
                    Kind = UnitKind.PLAYER,
                    Name = "Minako",
                    UnitType = UnitType.HUMAN,
                    Glyph = 'M',
                    Colour = Color.Gray,
                    Position = new(5, 10), // faces right, so the first shot lands on the dummy at (10, 10)
                    Hp = 200,
                    Speed = 90,
                    Weapon = "RocketLauncher",
                    Resources = [new(ResourceType.AMMO) { Max = 3 }],
                    Spells = ["Reload"],
                    ActionLimits = {[ActionType.MOVE] = 40}
                },

                // falloff: the centre, then distance 1 and distance 2
                Dummy(10, 10),
                Dummy(11, 10),
                Dummy(10, 11),
                Dummy(12, 10),
                Dummy(10, 8),

                // blocking: shoot the bait. The dummy behind the wall takes nothing, the table takes a hit but shields the dummy behind it
                Dummy(15, 20),
                new UnitDefinition { Kind = UnitKind.WALL, Position = new(15, 21) },
                Dummy(15, 22),
                new UnitDefinition
                {
                    Kind = UnitKind.FURNITURE,
                    Name = "Table",
                    UnitType = UnitType.FURNITURE,
                    Glyph = (char)210,
                    Colour = Color.Brown,
                    Position = new(16, 20),
                    Hp = 50,
                },
                Dummy(17, 20),

                // chain reaction with the new explosion, 2 apart takes 10 from 40 at the edge
                Penguin(25, 10),
                Penguin(27, 10),
                Penguin(29, 10),
            ],

            Width = 45,
            Height = 45,
            Description = "Taliban surplus.",
        };
    }

    [Battle("Item Test", BattleCategory.TEST, Order = 6)]
    public static CombatSettings ItemTest()
    {
        static UnitDefinition Dummy(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Target Dummy",
            UnitType = UnitType.MECHANICAL,
            Glyph = 'T',
            Colour = Color.White,
            Position = new(x, y),
            Hp = 100,
            Speed = 50,
        };

        return new()
        {
            Units =
            [
                new UnitDefinition
                {
                    Kind = UnitKind.PLAYER,
                    Name = "Mariah",
                    UnitType = UnitType.HUMAN,
                    Glyph = 'M',
                    Colour = Color.LightBlue,
                    Position = new(5, 10),
                    Hp = 200,
                    Speed = 90,
                    Items = [new("Potion", 2), new("Grenade", 3), new("Flare", 2)],
                    ActionLimits = { [ActionType.MOVE] = 40 }
                },

                // grenade practice. Stand close to get hurt, then the potion has something to heal
                Dummy(10, 10),
                Dummy(11, 10),
                Dummy(10, 11),

                // a flare can't land on this
                new UnitDefinition { Kind = UnitKind.WALL, Position = new(5, 7) },
            ],

            // walk over them. Two charms, two armour effects
            Items =
            [
                new("Potion") { Position = new(5, 13) },
                new("ArmourCharm") { Position = new(7, 13) },
                new("ArmourCharm") { Position = new(9, 13) },
                new("LitFlare") { Position = new(11, 13) }, // can't be picked up
                new("Grenade") { Position = new(13, 13) },
                new("LuckyCharm") { Position = new(15, 13) }, // +20% crit chance, +100% crit damage
            ],

            Width = 45,
            Height = 45,
            Description = "Mariah found some undelivered mail. See what's inside!",
        };
    }

    [Battle("Toaster Test", BattleCategory.TEST, Order = 7)]
    public static CombatSettings ToasterTest() => new()
    {
        Units =
        [
            // water on it, by a hit or an effect, and it blows up: 40 electric magic damage, radius 2, itself included
            new UnitDefinition
            {
                Kind = UnitKind.FURNITURE,
                Name = "Toaster",
                UnitType = UnitType.FURNITURE | UnitType.MECHANICAL,
                Glyph = (char)254, // small square
                Colour = Color.Silver,
                Position = new(10, 10),
                Hp = 20,
                Effects = [new("Toaster", Duration: -1, Value: 40)],
            },

            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Saki",
                UnitType = UnitType.HUMAN,
                Glyph = 'S',
                Colour = Color.Beige,
                Position = new(5, 5),
                Hp = 250,
                Speed = 100,
                Weapon = "WaterStaff",
                ActionLimits = {[ActionType.SPELL] = 2},
                Resources = [new(ResourceType.MP) { Max = 250 }],
                Spells = ["MagicCircle"],
                Items = [new("WaterBottle", 3)],
            },

            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Target Dummy",
                UnitType = UnitType.MECHANICAL,
                Glyph = 'T',
                Colour = Color.White,
                Position = new(15, 15),
                Hp = 100,
                Speed = 50,
            }
        ],

        Width = 45,
        Height = 45,
        Description = "Not suitable for children under 5. Do not expose to water.",
    };

    [Battle("Boss Test", BattleCategory.TEST, Order = 8)]
    public static CombatSettings BossTest() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Hirina",
                UnitType = UnitType.HUMAN,
                Glyph = 'H',
                Colour = Color.Red,
                Position = new(5, 5),
                Hp = 250,
                Speed = 100,
                Def = 20,
                Res = 10,
                Weapon = "ChiXiao",
            },
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Mariah",
                UnitType = UnitType.HUMAN,
                Glyph = 'M',
                Colour = Color.Cyan,
                Position = new(5, 6),
                Hp = 200,
                Speed = 80,
                Def = 15,
                Res = 25,
                Weapon = "YingXiao",
            },
            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "The Juggerknight",
                UnitType = UnitType.UNDEAD,
                Glyph = (char)0x02,
                Colour = Color.DarkRed,
                Position = new(10, 5),
                Hp = 1000,
                Speed = 50,
                Ai = new("Zombie"),
                Weapon = "GreatAxe",
                Def = 40,
                Res = 50,
                Boss = new(Bars: 10),
            },
        ],

        Width = 45,
        Height = 45,
        Description = "Reclaim what was taken from you.",
        Music = "throne"
    };

    [Battle("Condition Test", BattleCategory.TEST, Order = 1)]
    public static CombatSettings ConditionTest() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Hirina",
                UnitType = UnitType.HUMAN,
                Glyph = 'H',
                Colour = Color.Red,
                Position = new(1, 1),
                Hp = 250,
                Speed = 100,
                Resources =
                [
                    new(ResourceType.MP) { Max = 100 },
                    new(ResourceType.OD) { Current = 100 }, // starts full so Unsheath can be used straight away
                    new(ResourceType.GB) { Current = 50 },  // Unsheath takes the 50 GB first, then 50 OD
                ],
                ActionLimits = { [ActionType.SPECIAL] = 1 },
                Weapon = "Throngler",
                Spells = ["Unsheath", "Fireball"],
            },
            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Target Dummy",
                UnitType = UnitType.MECHANICAL, // a construct, not alive
                Glyph = 'T',
                Colour = Color.White,
                Position = new(5, 5),
                Hp = 100,
                Speed = 50,
            },
            
            new UnitDefinition
            {
                Kind = UnitKind.FURNITURE,
                Name = "Table",
                UnitType = UnitType.FURNITURE,
                Glyph = (char)210,
                Colour = Color.Brown,
                Position = new(3, 3),
                Hp = 10,
            },

            new UnitDefinition
            {
                Kind = UnitKind.FURNITURE,
                Name = "Steel Chair",
                Position = new(4, 4),
                Glyph = 'h',
                Colour = Color.SlateGray,
                Hp = 10,
            }
        ],
        Width = 45,
        Height = 45,
    };

    [Battle("Firing Range", BattleCategory.TEST, Order = 0)]
    public static CombatSettings FiringRange() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Hirina",
                UnitType = UnitType.HUMAN,
                Glyph = 'H',
                Colour = Color.Red,
                Position = new(5, 5),
                Hp = 250,
                Speed = 100,
                Weapon = "Throngler",
            },
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Minako",
                UnitType = UnitType.HUMAN,
                Glyph = 'M',
                Colour = Color.Gray,
                Position = new(5, 6),
                Hp = 100,
                Speed = 90,
                Weapon = "Gun",
                ActionLimits = { [ActionType.ATTACK] = 1 }, // one burst per turn
            },
            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Target Dummy",
                UnitType = UnitType.MECHANICAL, // a construct, not alive
                Glyph = 'T',
                Colour = Color.White,
                Position = new(10, 5),
                Hp = 10000,
                Speed = 50,
            }
        ],
        Width = 45,
        Height = 45,
        Description = "Target practice",
    };

    // the only level so far that uses the player's own party, see PartySpawns
    [Battle("Party Test", BattleCategory.TEST, Order = 9)]
    public static CombatSettings PartyTest()
    {
        static UnitDefinition Zombie(int x, int y) => new()
        {
            Kind = UnitKind.ENEMY,
            Name = "Zombie",
            UnitType = UnitType.UNDEAD,
            Glyph = 'Z',
            Colour = Color.Green,
            Position = new(x, y),
            Hp = 80,
            Speed = 50,
            Weapon = "Katana", // enough physical damage to see what DEF does
            Ai = new("Zombie"),
        };

        return new()
        {
            PartySpawns = [new(5, 8), new(5, 10), new(5, 12), new(3, 8), new(3, 10), new(3, 12)],

            Units =
            [
                Zombie(20, 8),
                Zombie(20, 12),

                // magic damage, for RES
                new UnitDefinition
                {
                    Kind = UnitKind.ENEMY,
                    Name = "Ghoul",
                    UnitType = UnitType.UNDEAD,
                    Glyph = 'G',
                    Colour = Color.Purple,
                    Position = new(22, 10),
                    Hp = 80,
                    Speed = 50,
                    Weapon = "WaterStaff",
                    Ai = new("Zombie"),
                },

                // stands still, to try weapons on
                new UnitDefinition
                {
                    Kind = UnitKind.ENEMY,
                    Name = "Target Dummy",
                    UnitType = UnitType.MECHANICAL,
                    Glyph = 'T',
                    Colour = Color.White,
                    Position = new(10, 4),
                    Hp = 300,
                    Speed = 50,
                },
            ],

            // something to pick up and bring home
            Items =
            [
                new("Potion", 2) { Position = new(8, 9) },
                new("Grenade") { Position = new(8, 11) },
                new("LuckyCharm") { Position = new(8, 13) },
            ],

            Width = 45,
            Height = 45,
            Description = "Fight with your own equipment for once.",
        };
    }

    [Battle("Test Arena", BattleCategory.TEST, Order = 2)]
    public static CombatSettings Test() => new()
    {
        Units =
        [
            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Hirina",
                UnitType = UnitType.HUMAN,
                Glyph = 'H',
                Colour = Color.Red,
                Position = new(1, 1),
                Hp = 250,
                Speed = 100,
                Resources =
                [
                    new(ResourceType.MP) { Max = 100 },
                    new(ResourceType.OD) { Current = 100 }, // starts full so Unsheath can be used straight away
                    new(ResourceType.GB) { Current = 50 },  // Unsheath takes the 50 GB first, then 50 OD
                ],
                ActionLimits = { [ActionType.SPECIAL] = 1 },
                Weapon = "Throngler",
                Spells = ["Unsheath", "Fireball"],

                // damage modifier test. Outgoing: +50% then -20%. Incoming, after RES: +25% then -5.
                // Effects run in the order they're applied, so Vulnerable scales before Armour takes its 5 off.
                Effects =
                [
                    new("Poison", Duration: 10, Value: 10),
                    new("Empower", Duration: 5, Value: 50),
                    new("Weaken", Duration: 5, Value: 20),
                    new("Vulnerable", Duration: 5, Value: 25),
                    new("Armour", Duration: 5, Value: 5),
                ],
            },

            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Target Dummy",
                UnitType = UnitType.MECHANICAL, // a construct, not alive
                Glyph = 'T',
                Colour = Color.White,
                Position = new(5, 5),
                Hp = 100,
                Speed = 50,
            },

            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Minako",
                UnitType = UnitType.HUMAN,
                Glyph = 'M',
                Colour = Color.Gray,
                Position = new(2, 2),
                Hp = 100,
                Speed = 90,
                Weapon = "Crossbow",
                Resources =
                [
                    new(ResourceType.MP) { Max = 50 },
                    new(ResourceType.SP) { Max = 75 },
                    new(ResourceType.AMMO) { Max = 2 }, // 2 bolts, one more than the crossbow normally holds
                ],
                Spells = ["Reload"],
                Effects = [new("Barrier", Duration: 1)],
            },

            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Mariah",
                UnitType = UnitType.HUMAN,
                Glyph = 'M',
                Colour = Color.Blue,
                Position = new(3, 3),
                Hp = 150,
                Speed = 80,
                Resources = [new(ResourceType.MP) { Max = 200, Current = 75 }],
                ActionLimits = { [ActionType.SPELL] = 1 }, // one spell per turn
                Weapon = "Stick",
                Spells = ["SummonFamiliar", "MagicCircle", "Fireball"],
            },

            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Luna",
                UnitType = UnitType.HUMAN,
                Glyph = 'L',
                Colour = Color.Purple,
                Position = new(5, 4),
                Hp = 150,
                Speed = 75,
                Resources =
                [
                    new(ResourceType.MP) { Max = 50 },
                    new(ResourceType.METAL), // 100 of 200, +25 a turn. sentries cost 100
                    new(ResourceType.OD) { Current = 100 }, // both full so the mech can be tested straight away
                    new(ResourceType.GB) { Current = 100 },
                ],
                ActionLimits = { [ActionType.SKILL] = 1, [ActionType.SPECIAL] = 1 }, // one sentry and one special per turn
                Weapon = "Stick",
                Spells = ["SentryGun", "Dispenser", "TitanAplu"],
            },

            new UnitDefinition
            {
                Kind = UnitKind.PLAYER,
                Name = "Yin Ling",
                UnitType = UnitType.HUMAN,
                Glyph = 'Y',
                Colour = Color.Cyan,
                Position = new(3, 5),
                Hp = 200,
                Speed = 70,
                Resources =
                [
                    new(ResourceType.MP) { Max = 300 },
                    new(ResourceType.SP) { Max = 100 },
                    new(ResourceType.OD), // starts full so Unsheath can be used straight away
                    new(ResourceType.GB),  // Unsheath takes the 50 GB first, then 50 OD
                ],
                ActionLimits = { [ActionType.SPECIAL] = 1 , [ActionType.SPELL] = 2 },
                Weapon = "ManaLens",
                Spells = ["Heal"],
            },

            new UnitDefinition { Kind = UnitKind.WALL, Position = new(4, 4) },

            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Zombie",
                UnitType = UnitType.UNDEAD,
                Glyph = 'z',
                Colour = Color.Green,
                Position = new(10, 5),
                Hp = 50,
                Speed = 50,
                Ai = new("Zombie"),
                ElementModifiers = { [Element.Fire] = 50 }, // weak to fire
            },

            new UnitDefinition
            {
                Kind = UnitKind.ENEMY,
                Name = "Necromancer",
                UnitType = UnitType.HUMAN,
                Glyph = 'N',
                Colour = Color.Purple,
                Position = new(15, 10),
                Hp = 60,
                Speed = 60,
                ActionLimits = { [ActionType.SPELL] = 1 },
                Ai = new("Summoner", Minion: "Skeleton"),
            },
        ],

        Width = 45,
        Height = 45,
        Description = "The original test arena.",
        Music = "06_3_vorbis"
        //FontScale = 1.9f,
    };
}
