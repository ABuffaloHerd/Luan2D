using LuanSC.Data.Components;
using System;
using System.Collections.Generic;
using System.Text;

namespace LuanSC.Data.Definitions;

public enum UnitKind
{
    PLAYER, // friends
    ENEMY, // kill
    WALL,  // wall man
    FURNITURE // wall man but you can break it
}

/// <summary>
/// Describes one unit. CombatSettings.BuildObjects turns it into a GameObject, a fresh one every fight.
/// Weapons, spells, AI and effects are named by their ID in IdDictionary so a level file can refer to them later.
/// Anything left null keeps the default from PlayerGameObject or EnemyGameObject.
/// Some fields need a component the Kind may not have. See CombatSettings.BuildObjects for which ones add it and which are skipped.
/// </summary>
public sealed record UnitDefinition
{
    public UnitKind Kind { get; init; } = UnitKind.ENEMY;

    /// <summary>
    /// Human, undead and so on. Flags, e.g. UnitType.HUMAN | UnitType.UNDEAD.
    /// </summary>
    public UnitType UnitType { get; init; } = UnitType.UNKNOWN;

    /// <summary>
    /// Guard, mage and so on. Flags too. A weapon or spell the class can't use is an error when the fight starts.
    /// NONE can use everything.
    /// </summary>
    public UnitClass UnitClass { get; init; } = UnitClass.NONE;
    public string Name { get; init; }
    public char Glyph { get; init; } = '?'; // walls ignore this
    public Color Colour { get; init; } = Color.White;
    public Point Position { get; init; }

    /// <summary>
    /// Max HP. Units start at full health. Skipped without an HPComponent (walls).
    /// </summary>
    public int? Hp { get; init; }

    /// <summary>
    /// Base DEF, taken off every physical hit. Effects like Armour add to it. Skipped without an HPComponent (walls).
    /// </summary>
    public int? Def { get; init; }

    /// <summary>
    /// Base RES, the percent taken off every magic hit, e.g. 20 is 20% less. Effects like Magic Armour add to it.
    /// Skipped without an HPComponent (walls).
    /// </summary>
    public int? Res { get; init; }

    /// <summary>
    /// Shows the unit in the boss bar over the arena, e.g. new(Bars: 3). Null for everyone else. Needs HP to show up.
    /// Only one boss shows at a time, the first in the level. The next one takes over when they die.
    /// </summary>
    public BossDefinition Boss { get; init; }

    /// <summary>
    /// Skipped without a SpeedComponent (walls, furniture), it does not make the unit take turns.
    /// </summary>
    public int? Speed { get; init; }

    /// <summary>
    /// Changes existing resources (MP, SP, OD) or adds missing ones (Metal).
    /// </summary>
    public List<ResourceDefinition> Resources { get; init; } = new();

    /// <summary>
    /// Per-turn limits on top of the defaults, e.g. SPELL = 1. Skipped without an ActionComponent.
    /// </summary>
    public Dictionary<ActionType, int> ActionLimits { get; init; } = new();

    /// <summary>
    /// Built-in elemental traits in percent: positive is a weakness, negative a resistance, e.g. [Element.Fire] = -50.
    /// </summary>
    public Dictionary<Element, int> ElementModifiers { get; init; } = new();

    /// <summary>
    /// Weapon ID. Skipped without a WeaponComponent, e.g. on furniture.
    /// </summary>
    public string Weapon { get; init; }

    /// <summary>
    /// Gear IDs, e.g. ["KevlarVest", "LuckyRing"]. Slot limits are the Character's business, a level can hand out any number.
    /// Skipped without an EffectComponent.
    /// </summary>
    public List<string> Gear { get; init; } = new();

    /// <summary>
    /// Spell IDs for the spellbook. Empty means no spellbook. Not empty adds a SpellbookComponent.
    /// </summary>
    public List<string> Spells { get; init; } = new();

    /// <summary>
    /// What the unit carries at the start, e.g. [new("Potion", 3), new("ArmourCharm")]. Position is ignored here.
    /// Adds an InventoryComponent if the unit has none.
    /// </summary>
    public List<ItemDefinition> Items { get; init; } = new();

    /// <summary>
    /// Enemies only. Null means no AI, so the unit never takes a turn (target dummies). "Idle" takes turns and does nothing.
    /// </summary>
    public AiDefinition Ai { get; init; }

    /// <summary>
    /// Applied in order at the start of combat, so Vulnerable before Armour is not the same as Armour before Vulnerable.
    /// Adds an EffectComponent if the unit has none, e.g. furniture that's a toaster.
    /// </summary>
    public List<EffectDefinition> Effects { get; init; } = new();
}

/// <summary>
/// How a boss shows in the boss bar. Bars splits the unit's Hp into that many stacked bars, it doesn't add any:
/// Hp = 300 with 3 bars is 100 HP per bar. Title replaces the unit's name over the bar.
/// ShowValue = false hides the HP numbers, on the bar and in the inspect window. The bar and its count still show.
/// </summary>
public sealed record BossDefinition(int Bars = 1, string Title = null, bool ShowValue = true);

/// <summary>
/// A resource on one unit. Changes the unit's existing one of that type, or adds it if they don't have it.
/// Everything is optional so a unit can just bump its MP, or carry a fully customised pool.
/// Null keeps the default: the unit's own component, the IdDictionary factory, or failing both a plain white pool of 100.
/// </summary>
public sealed record ResourceDefinition(ResourceType Type)
{
    public int? Max { get; init; }

    /// <summary>
    /// Null starts full if Max was given, otherwise keeps the default (OD starts empty, Metal at 100 of 200).
    /// </summary>
    public int? Current { get; init; }

    /// <summary>
    /// Added every turn. Negative drains.
    /// </summary>
    public int? Regen { get; init; }

    public string DisplayName { get; init; } // fight feed, e.g. "Metal"
    public string Label { get; init; }       // HUD, 3 characters max, e.g. "MT"
    public Color? Colour { get; init; }      // bar and label
    public Color? TextColour { get; init; }  // the numbers drawn over the bar
    public int? HudOrder { get; init; }
}

/// <summary>
/// Value is whatever number the effect takes: damage for Poison, percent for Empower, Weaken and Vulnerable, amount for Armour,
/// percent for Elemental (positive weakness, negative resistance).
/// Volatile1, Volatile2 and Volatile3 are presets and ignore Value: 40 dmg radius 2, 80 dmg radius 4, 160 dmg radius 8.
/// </summary>
public sealed record EffectDefinition(string Id, int Duration, int Value = 0)
{
    /// <summary>
    /// Only used by Elemental for now, e.g. new("Elemental", -1, 50) { Element = Element.Electric }.
    /// </summary>
    public Element Element { get; init; }
}

/// <summary>
/// Count of one item, by its ID in IdDictionary. On a unit it's what they carry.
/// In CombatSettings.Items it's a pile on the arena floor, and Position says where:
///   new("Potion", 2) { Position = new(5, 13) }
/// </summary>
public sealed record ItemDefinition(string Id, int Count = 1)
{
    public Point Position { get; init; }
}

/// <summary>
/// Minion is a summon ID, only used by Summoner.
/// Spawner, three random units every 3 turns. Spawns run off SPELL actions, one per unit, so give it enough:
///   Ai = new("Spawner") { Spawns = ["Skeleton", "Zombie"], Interval = 3, Count = 3 },
///   ActionLimits = { [ActionType.SPELL] = 3 },
/// </summary>
public sealed record AiDefinition(string Behavior, string Minion = null)
{
    /// <summary>
    /// Spawner only. Summon IDs to pick from at random, list one twice to make it twice as likely.
    /// </summary>
    public List<string> Spawns { get; init; } = new();

    /// <summary>
    /// Spawner only. Its own turns between spawns, 3 spawns on turns 1, 4, 7.
    /// </summary>
    public int Interval { get; init; } = 1;

    /// <summary>
    /// Spawner only. Its own turns to wait before the first spawn, 0 spawns on its first turn.
    /// </summary>
    public int InitialDelay { get; init; }

    /// <summary>
    /// Spawner only. Units per spawn, each picked at random, at most 4 (one per adjacent cell).
    /// Every unit costs one SPELL action and units only get one by default, so raise the limit to match,
    /// e.g. Count = 3 with ActionLimits = { [ActionType.SPELL] = 3 }. Otherwise it spawns as many as its SPELL actions allow.
    /// </summary>
    public int Count { get; init; } = 1;
}
